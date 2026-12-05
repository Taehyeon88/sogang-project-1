using System;
using System.Collections.Generic;
using UnityEngine;

//전투 시스템. 요청받은 웨이브(WaveSpec)로 적을 만들고, 부대(SquadSystem)의 유닛이 매 틱 타깃팅·이동·공격을 진행한다(공격 방식의 대상 수만큼 가까운 적부터 함께 때린다). 전멸하면 총 피해량·처치 시간을 기록해 클리어를 알리고(NEXT), 제한 시간 안에 못 부수면 실패를 알린다(FAILED). 다음 웨이브 진행은 StageSystem이 정한다.
public class BattleSystem : Singleton<BattleSystem>
{
    public event Action<int> OnWaveStarted;
    public event Action<WaveResult> OnWaveCleared;
    public event Action<int> OnWaveFailed;
    public event Action<EnemyView> OnEnemyKilled;
    public event Action<float> OnUnitDamaged;
    public WaveStateType State { get; private set; }
    public int WaveIndex { get; private set; }
    public float WaveElapsed => elapsed;
    public float WaveDamage => waveDamage;
    public float TimeLimit => Balance != null ? Balance.WaveTimeLimit : 0f;
    public Vector3 LastKillPosition { get; private set; }
    public IReadOnlyList<UnitView> Units => squad != null ? squad.Units : Array.Empty<UnitView>();
    public IReadOnlyList<EnemyView> Enemies => enemies;

    [Header("참조")]
    [SerializeField] private SquadSystem squad;
    [SerializeField] private UnitCreator unitCreator;
    [SerializeField] private DamageTextCreator damageTextCreator;

    [Header("월드 배치")]
    [SerializeField] private float enemyStartX = 4.5f;

    private readonly List<EnemyView> enemies = new();
    private readonly List<CombatActor> enemyActors = new();
    private readonly Dictionary<CombatActor, EnemyView> enemyByActor = new();
    private readonly List<CombatActor> targets = new();
    private float elapsed;
    private float waveDamage;
    private WaveSpec wave;

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //웨이브를 새로 시작한다. 남아 있던 적은 정리하고 유닛 체력을 되돌린다. WaveIndex는 시작한 웨이브의 누적 번호
    public void StartWave(WaveSpec spec)
    {
        if (squad == null || Balance == null || spec == null || spec.Enemy == null || unitCreator == null || damageTextCreator == null)
        {
            Debug.LogError("[BattleSystem] 참조가 비어 있음(squad / balance / wave / unitCreator / damageTextCreator)");
            return;
        }

        wave = spec;
        WaveIndex++;
        ClearEnemies();
        BuildEnemies();
        squad.ResetUnits();
        elapsed = 0f;
        waveDamage = 0f;
        State = WaveStateType.ENGAGE;
        OnWaveStarted?.Invoke(WaveIndex);
    }

    //전투를 멈춘다(적은 그대로 둔다). 다음 StartWave 전까지 진행하지 않는다
    public void Stop()
    {
        State = WaveStateType.NEXT;
    }

    //유닛이 없는 동안은 시간도 흐르지 않는다(배치 중 실패 방지). 제한 시간을 넘기면 실패
    public void Tick(float dt)
    {
        IReadOnlyList<UnitView> units = squad != null ? squad.Units : null;
        if (State != WaveStateType.ENGAGE || units == null || units.Count == 0 || enemies.Count == 0) return;

        elapsed += dt;
        foreach (UnitView unit in units)
        {
            StepUnit(unit, dt);
        }
        RefreshViews(units);

        if (AllEnemiesDead()) ClearWave(units.Count);
        else if (elapsed >= TimeLimit) FailWave();
    }

    //Privates
    private void BuildEnemies()
    {
        for (int i = 0; i < wave.Count; i++)
        {
            EnemyDataSO data = wave.Enemy;
            float x = enemyStartX + i * Balance.SpawnSpacing;
            CombatActor actor = new(wave.MaxHP, 0f, wave.Defense, 0f, 0f, 0f, 1f, x);

            EnemyView view = unitCreator.GetEnemy();
            view.Initialize(actor, data, squad.GroundY);

            enemies.Add(view);
            enemyActors.Add(actor);
            enemyByActor[actor] = view;
        }
    }

    private void StepUnit(UnitView unit, float dt)
    {
        CombatActor actor = unit.Actor;
        TargetSelector.FindNearest(actor, enemyActors, actor.TargetCount, targets);
        if (targets.Count == 0) return;

        CombatTickResult result = actor.Tick(dt, targets[0], Balance.MinDamage);
        if (!result.Attacked) return;

        ApplyHit(unit, targets[0], result);
        for (int i = 1; i < targets.Count; i++)
        {
            ApplyHit(unit, targets[i], actor.HitExtra(targets[i], Balance.MinDamage, result.IsCrit));
        }
    }

    //공격 한 대상의 결과를 통계·연출·처치 이벤트에 반영한다
    private void ApplyHit(UnitView unit, CombatActor target, CombatTickResult result)
    {
        if (!result.Attacked) return;

        waveDamage += result.AppliedDamage;
        OnUnitDamaged?.Invoke(result.AppliedDamage);

        EnemyView enemyView = enemyByActor[target];
        enemyView.PlayHitFlash();
        damageTextCreator.Show(enemyView.DamageTextPosition, Mathf.RoundToInt(result.Damage),
            CombatantView.GetDamageColor(unit.IsAttackBuffed));
        if (!result.TargetKilled) return;

        LastKillPosition = enemyView.transform.position;
        OnEnemyKilled?.Invoke(enemyView);
    }

    private bool AllEnemiesDead()
    {
        foreach (CombatActor actor in enemyActors)
        {
            if (actor.IsAlive) return false;
        }
        return true;
    }

    private void ClearWave(int unitCount)
    {
        State = WaveStateType.NEXT;

        WaveResult result = new(WaveIndex, waveDamage, elapsed, unitCount);
        Debug.Log($"[Battle] 웨이브 {result.WaveIndex} 클리어 — 총 피해량 {result.TotalDamage:F1}, 처치 시간 {result.ClearTime:F2}초, 유닛 {result.UnitCount}명");
        OnWaveCleared?.Invoke(result);
    }

    private void FailWave()
    {
        State = WaveStateType.FAILED;
        Debug.Log($"[Battle] 웨이브 {WaveIndex} 실패 — 제한 시간 {TimeLimit:F0}초 초과");
        OnWaveFailed?.Invoke(WaveIndex);
    }

    private void RefreshViews(IReadOnlyList<UnitView> units)
    {
        foreach (UnitView unit in units) unit.Refresh();
        foreach (EnemyView enemy in enemies) enemy.Refresh();
    }

    private void ClearEnemies()
    {
        foreach (EnemyView enemy in enemies) unitCreator.ReleaseEnemy(enemy);
        enemies.Clear();
        enemyActors.Clear();
        enemyByActor.Clear();
    }
}
