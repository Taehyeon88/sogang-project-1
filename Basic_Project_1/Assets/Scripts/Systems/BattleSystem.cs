using System;
using System.Collections.Generic;
using UnityEngine;

//전투 시스템. 요청받은 웨이브(WaveSpec)로 적을 만들고, 부대(SquadSystem)의 유닛이 매 틱 타깃팅·이동·공격을 진행한다(공격 방식의 대상 수만큼 가까운 적부터 함께 때린다). 공격을 시작하면 유닛 연출의 타격 시점까지 기다렸다가(타격 예약) 그때 가까운 적을 다시 골라 피해를 준다. 투사체 공격은 그 시점에 대상마다 ProjectileSystem에 발사를 요청하고(유닛의 화살 위치에서) 닿을 때 피해를 준다. 전멸하면 총 피해량·처치 시간을 기록해 클리어를 알리고(NEXT), 제한 시간 안에 못 부수면 실패를 알린다(FAILED). 다음 웨이브 진행은 StageSystem이 정한다.
public class BattleSystem : Singleton<BattleSystem>
{
    public event Action<int> OnWaveStarted;
    public event Action<WaveResult> OnWaveCleared;
    public event Action<WaveResult> OnWaveFailed;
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
    [SerializeField] private ProjectileSystem projectileSystem;

    [Header("월드 배치")]
    [SerializeField] private float enemyStartX = 4.5f;

    private readonly List<EnemyView> enemies = new();
    private readonly List<CombatActor> enemyActors = new();
    private readonly Dictionary<CombatActor, EnemyView> enemyByActor = new();
    private readonly List<CombatActor> targets = new();
    private readonly List<PendingStrike> pendingStrikes = new();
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
        ClearProjectiles();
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
        ClearProjectiles();
    }

    //공격 시작 뒤 연출의 타격 시점을 기다리는 타격 한 건. Actor로 유닛이 그 사이 풀에 반납돼 다른 유닛이 됐는지 확인한다
    private class PendingStrike
    {
        public UnitView Unit;
        public CombatActor Actor;
        public float Remaining;
        public bool IsCrit;
        public bool Buffed;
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
        TickPendingStrikes(dt);
        RefreshViews(units);

        if (AllEnemiesDead()) ClearWave(units.Count);
        else if (elapsed >= TimeLimit) FailWave(units.Count);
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

        if (!actor.TryBeginAttack(dt, targets[0], out bool isCrit)) return;
        float delay = unit.PlayAttack();
        bool buffed = unit.IsAttackBuffed;
        if (delay <= 0f)
        {
            Strike(unit, isCrit, buffed);
            return;
        }

        pendingStrikes.Add(new PendingStrike { Unit = unit, Actor = actor, Remaining = delay, IsCrit = isCrit, Buffed = buffed });
    }

    //타격 시점이 된 예약을 처리한다. 그 사이 유닛이 부대에서 빠졌거나(풀 반납) 쓰러졌으면 버린다
    private void TickPendingStrikes(float dt)
    {
        for (int i = 0; i < pendingStrikes.Count; i++)
        {
            PendingStrike strike = pendingStrikes[i];
            strike.Remaining -= dt;
            if (strike.Remaining > 0f) continue;

            pendingStrikes.RemoveAt(i);
            i--;
            if (strike.Unit.Actor != strike.Actor || !strike.Actor.IsAlive) continue;

            Strike(strike.Unit, strike.IsCrit, strike.Buffed);
        }
    }

    //지금 가장 가까운 적부터 대상 수만큼 피해를 준다(투사체 공격은 대상마다 유닛의 화살 위치에서 발사)
    private void Strike(UnitView unit, bool isCrit, bool buffed)
    {
        CombatActor actor = unit.Actor;
        TargetSelector.FindNearest(actor, enemyActors, actor.TargetCount, targets);
        if (targets.Count == 0) return;

        bool useProjectile = projectileSystem != null && unit.UsesProjectile;
        foreach (CombatActor target in targets)
        {
            if (useProjectile) LaunchProjectile(unit, target, isCrit, buffed);
            else ApplyHit(buffed, target, actor.HitExtra(target, Balance.MinDamage, isCrit));
        }
        if (useProjectile) unit.HideProjectileSlot();
    }

    //대상 하나에 투사체를 쏜다. 피해는 닿을 때 그 시점 스탯으로 계산하며, 그 전에 대상이 쓰러졌으면 피해가 없다
    private void LaunchProjectile(UnitView unit, CombatActor target, bool isCrit, bool buffed)
    {
        CombatActor actor = unit.Actor;
        projectileSystem.Launch(unit.GetProjectileOrigin(), enemyByActor[target].BodyCenter, () =>
        {
            if (State != WaveStateType.ENGAGE) return;

            ApplyHit(buffed, target, actor.HitExtra(target, Balance.MinDamage, isCrit));
        });
    }

    //공격 한 대상의 결과를 통계·연출·처치 이벤트에 반영한다(buffed: 공격한 유닛이 공격력 버프를 받았는지)
    private void ApplyHit(bool buffed, CombatActor target, CombatTickResult result)
    {
        if (!result.Attacked) return;

        waveDamage += result.AppliedDamage;
        OnUnitDamaged?.Invoke(result.AppliedDamage);

        EnemyView enemyView = enemyByActor[target];
        enemyView.PlayHitFlash();
        damageTextCreator.Show(enemyView.DamageTextPosition, Mathf.RoundToInt(result.Damage),
            CombatantView.GetDamageColor(buffed, result.IsCrit), result.IsCrit);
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
        ClearProjectiles();

        WaveResult result = new(WaveIndex, waveDamage, elapsed, unitCount);
        Debug.Log($"[Battle] 웨이브 {result.WaveIndex} 클리어 — 총 피해량 {result.TotalDamage:F1}, 처치 시간 {result.ClearTime:F2}초, 유닛 {result.UnitCount}명");
        OnWaveCleared?.Invoke(result);
    }

    private void FailWave(int unitCount)
    {
        State = WaveStateType.FAILED;
        ClearProjectiles();

        //구독자(StageSystem)가 곧바로 새 웨이브를 시작해 값이 초기화되므로 결과를 담아 보낸다
        WaveResult result = new(WaveIndex, waveDamage, elapsed, unitCount);
        Debug.Log($"[Battle] 웨이브 {WaveIndex} 실패 — 제한 시간 {TimeLimit:F0}초 초과");
        OnWaveFailed?.Invoke(result);
    }

    private void RefreshViews(IReadOnlyList<UnitView> units)
    {
        foreach (UnitView unit in units) unit.Refresh();
        foreach (EnemyView enemy in enemies) enemy.Refresh();
    }

    //날아가던 투사체와 아직 타격 시점이 안 된 예약을 모두 없앤다(피해 없음)
    private void ClearProjectiles()
    {
        pendingStrikes.Clear();
        if (projectileSystem != null) projectileSystem.Clear();
    }

    private void ClearEnemies()
    {
        foreach (EnemyView enemy in enemies) unitCreator.ReleaseEnemy(enemy);
        enemies.Clear();
        enemyActors.Clear();
        enemyByActor.Clear();
    }
}
