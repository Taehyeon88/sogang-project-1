using System;
using System.Collections.Generic;
using UnityEngine;

//전투 시스템. 요청받은 웨이브(WaveSpec)로 적을 만들고, 부대(SquadSystem)의 유닛이 매 틱 타깃팅·이동·공격을 진행한다(공격 방식의 대상 수만큼 가까운 적부터 함께 때린다). 공격을 시작하면 유닛 연출의 타격 시점까지 기다렸다가(타격 예약) 그때 가까운 적을 다시 골라 피해를 준다. 한 공격에 타격이 여러 번이면(쌍도끼 번갈아 던지기) 첫 타격 때 고른 대상들을 앞에서부터 한 타격에 하나씩 나눠 때리고(대상이 타격 수보다 적으면 처음부터 다시 — 적이 1명이면 모든 타격이 그 적), 맡은 대상이 그 사이 쓰러졌으면 지금 가장 가까운 적을 때린다. 투사체 공격은 그 시점에 대상마다 ProjectileSystem에 발사를 요청하고(공격 방식의 투사체 프리팹으로, 유닛의 그 타격 순서 발사 뼈 위치에서 — 쌍도끼는 던지는 손의 도끼) 닿을 때 피해를 준다. 전멸하면 총 피해량·처치 시간을 기록해 클리어를 알리고(NEXT), 제한 시간 안에 못 부수면 실패를 알린다(FAILED). 다음 웨이브 진행은 StageSystem이 정한다.
public class BattleSystem : Singleton<BattleSystem>
{
    public event Action<int> OnWaveStarted;
    public event Action<WaveResult> OnWaveCleared;
    public event Action<WaveResult> OnWaveFailed;
    public event Action<EnemyView> OnEnemyKilled;
    //적이 한 번 맞을 때마다 알린다(두 번째 값: 치명타 여부). 처치되는 타격도 포함
    public event Action<EnemyView, bool> OnEnemyHit;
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
    private readonly List<CombatActor> hitTargets = new();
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
    //HitIndex/HitCount: 한 공격의 몇 번째 타격인지. 여러 번이면 Group이 첫 타격 때 고른 대상을 나눠 갖는다
    private class PendingStrike
    {
        public UnitView Unit;
        public CombatActor Actor;
        public float Remaining;
        public bool IsCrit;
        public bool Buffed;
        public int HitIndex;
        public int HitCount;
        public StrikeGroup Group;
    }

    //여러 번 때리는 공격 한 번이 공유하는 대상 목록(첫 타격 때 정한다)
    private class StrikeGroup
    {
        public List<CombatActor> Targets;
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
    //적을 "/" 대각선으로 세운다: 오른쪽으로 SpawnSpacing씩, 위로 SpawnStepY씩(줄 가운데가 바닥선). 높이는 표시·그리기 순서에만 쓰이고 거리 판정은 x만 본다
    private void BuildEnemies()
    {
        for (int i = 0; i < wave.Count; i++)
        {
            EnemyDataSO data = wave.Enemy;
            float x = enemyStartX + i * Balance.SpawnSpacing;
            CombatActor actor = new(wave.MaxHP, 0f, wave.Defense, 0f, 0f, 0f, 1f, x);
            actor.SetFormation(new Vector2(0f, (i - (wave.Count - 1) * 0.5f) * Balance.SpawnStepY), 0f);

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
        IReadOnlyList<float> delays = unit.PlayAttack();
        bool buffed = unit.IsAttackBuffed;
        int hitCount = delays.Count;
        StrikeGroup group = hitCount > 1 ? new StrikeGroup() : null;
        for (int i = 0; i < hitCount; i++)
        {
            PendingStrike strike = new() { Unit = unit, Actor = actor, Remaining = delays[i], IsCrit = isCrit, Buffed = buffed,
                HitIndex = i, HitCount = hitCount, Group = group };
            if (strike.Remaining <= 0f) ResolveStrike(strike);
            else pendingStrikes.Add(strike);
        }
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
            ResolveStrike(strike);
        }
    }

    //타격 하나를 처리한다. 그 사이 유닛이 부대에서 빠졌거나(풀 반납) 쓰러졌으면 버린다.
    //타격이 한 번이면 지금 가장 가까운 적부터 대상 수만큼, 여러 번이면 첫 타격 때 고른 대상 중 이 타격 순서의 대상 하나(마지막 타격은 남은 대상까지)를 때리고,
    //맡은 대상이 모두 쓰러졌으면 지금 가장 가까운 적 하나를 때린다(던질 도끼가 헛나가지 않게). 투사체를 하나라도 쐈을 때만 애니메이션 속 무기를 숨긴다
    private void ResolveStrike(PendingStrike strike)
    {
        UnitView unit = strike.Unit;
        CombatActor actor = strike.Actor;
        if (unit.Actor != actor || !actor.IsAlive) return;

        hitTargets.Clear();
        if (strike.Group == null)
        {
            TargetSelector.FindNearest(actor, enemyActors, actor.TargetCount, hitTargets);
        }
        else
        {
            if (strike.Group.Targets == null)
            {
                strike.Group.Targets = new List<CombatActor>();
                TargetSelector.FindNearest(actor, enemyActors, actor.TargetCount, strike.Group.Targets);
            }
            PickGroupTargets(strike.Group.Targets, strike.HitIndex, strike.HitCount, hitTargets);
            hitTargets.RemoveAll(target => !target.IsAlive);
            if (hitTargets.Count == 0) TargetSelector.FindNearest(actor, enemyActors, 1, hitTargets);
        }
        if (hitTargets.Count == 0) return;

        bool useProjectile = projectileSystem != null && unit.UsesProjectile;
        bool launched = false;
        foreach (CombatActor target in hitTargets)
        {
            if (!target.IsAlive) continue;

            if (useProjectile)
            {
                LaunchProjectile(unit, strike.HitIndex, target, strike.IsCrit, strike.Buffed);
                launched = true;
            }
            else ApplyHit(strike.Buffed, target, actor.HitExtra(target, Balance.MinDamage, strike.IsCrit));
        }
        if (launched) unit.HideProjectileSlot(strike.HitIndex);
    }

    //여러 번 때리는 공격에서 hitIndex번째 타격이 맡는 대상: 같은 순서의 대상 하나(대상이 타격 수보다 적으면 처음부터 다시 — 1명이면 모든 타격이 그 대상),
    //마지막 타격은 타격 수를 넘는 나머지 대상까지
    public static void PickGroupTargets(IReadOnlyList<CombatActor> groupTargets, int hitIndex, int hitCount, List<CombatActor> results)
    {
        results.Clear();
        if (groupTargets.Count == 0) return;

        results.Add(groupTargets[hitIndex % groupTargets.Count]);
        if (hitIndex != hitCount - 1) return;

        for (int i = hitCount; i < groupTargets.Count; i++) results.Add(groupTargets[i]);
    }

    //대상 하나에 hitIndex번째 타격의 투사체를 쏜다. 피해는 닿을 때 그 시점 스탯으로 계산하며, 그 전에 대상이 쓰러졌으면 피해가 없다
    private void LaunchProjectile(UnitView unit, int hitIndex, CombatActor target, bool isCrit, bool buffed)
    {
        CombatActor actor = unit.Actor;
        projectileSystem.Launch(unit.GetProjectileOrigin(hitIndex), enemyByActor[target].BodyCenter, () =>
        {
            if (State != WaveStateType.ENGAGE) return;

            ApplyHit(buffed, target, actor.HitExtra(target, Balance.MinDamage, isCrit));
        }, unit.ProjectilePrefab);
    }

    //공격 한 대상의 결과를 통계·연출·처치 이벤트에 반영한다(buffed: 공격한 유닛이 공격력 버프를 받았는지)
    private void ApplyHit(bool buffed, CombatActor target, CombatTickResult result)
    {
        if (!result.Attacked) return;

        waveDamage += result.AppliedDamage;
        OnUnitDamaged?.Invoke(result.AppliedDamage);

        EnemyView enemyView = enemyByActor[target];
        damageTextCreator.Show(enemyView.DamageTextPosition, Mathf.RoundToInt(result.Damage),
            CombatantView.GetDamageColor(buffed, result.IsCrit), result.IsCrit);
        OnEnemyHit?.Invoke(enemyView, result.IsCrit);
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
