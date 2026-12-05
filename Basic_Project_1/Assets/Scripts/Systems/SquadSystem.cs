using System;
using System.Collections.Generic;
using UnityEngine;

//부대 시스템. 레이아웃이 바뀔 때마다 무기별 시너지 결과와 살아 있는 유닛을 맞춘다(유지·스탯 갱신·생성·제거). 새 유닛은 사거리 지점 중심 원 안의 자리(같은 직업끼리 최소 거리)를 받는다. 바뀐 유닛은 발광시키고, 호버 강조·빙고 완성 버프 효과를 유닛에 전달하며, 공격력 버프 여부와 투사체 사용 여부를 유닛에 기록한다.
public class SquadSystem : Singleton<SquadSystem>
{
    public IReadOnlyList<UnitView> Units => units;
    public float GroundY => groundY;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private HighlightSystem highlight;
    [SerializeField] private UnitCreator unitCreator;

    [Header("월드 배치")]
    [SerializeField] private float groundY = -4.6f;
    [SerializeField] private float unitStartX = -6f;
    [SerializeField] private float unitSpacing = 0.5f;

    private readonly List<UnitView> units = new();
    private InventorySystem subscribed;
    private HighlightSystem subscribedHighlight;
    private int highlightedWeaponId = -1;
    private Func<float> random = () => UnityEngine.Random.value;

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private void OnEnable()
    {
        subscribedHighlight = highlight;
        if (subscribedHighlight != null)
        {
            subscribedHighlight.OnHoverTargetChanged += OnHoverTargetChanged;
            subscribedHighlight.OnBingoCompleted += OnBingoCompleted;
        }

        subscribed = inventory;
        if (subscribed == null) return;

        subscribed.OnLayoutChanged += Apply;
        if (subscribed.Current != null) Apply(subscribed.Current);
    }

    private void OnDisable()
    {
        if (subscribedHighlight != null)
        {
            subscribedHighlight.OnHoverTargetChanged -= OnHoverTargetChanged;
            subscribedHighlight.OnBingoCompleted -= OnBingoCompleted;
        }
        subscribedHighlight = null;

        if (subscribed != null) subscribed.OnLayoutChanged -= Apply;
        subscribed = null;
    }

    //Publics
    //배치 원 자리 난수 공급원을 바꾼다(테스트용). 0 이상 1 이하를 돌려줘야 한다
    public void SetRandom(Func<float> source)
    {
        random = source ?? (() => UnityEngine.Random.value);
    }

    public void Apply(LayoutSnapshot snapshot)
    {
        Dictionary<CombatActor, UnitView> viewByActor = new();
        List<SquadMember> members = new();
        foreach (UnitView unit in units)
        {
            viewByActor[unit.Actor] = unit;
            members.Add(new SquadMember(unit.Actor, unit.SourceWeaponId));
        }

        SquadPlan plan = SquadReconciler.Reconcile(members, snapshot.Synergy);
        RemoveUnits(plan.Removals, viewByActor);
        UpdateUnits(plan.Updates, viewByActor);
        SpawnUnits(plan.Spawns);
    }

    //웨이브 시작 시 모든 유닛의 체력·위치·쿨다운을 초기화한다
    public void ResetUnits()
    {
        for (int i = 0; i < units.Count; i++)
        {
            units[i].Actor.ResetState(unitStartX - i * unitSpacing);
            units[i].Refresh();
        }
    }

    //Privates
    private void RemoveUnits(IReadOnlyList<SquadMember> removals, Dictionary<CombatActor, UnitView> viewByActor)
    {
        foreach (SquadMember member in removals)
        {
            UnitView view = viewByActor[member.Actor];
            units.Remove(view);
            unitCreator.ReleaseUnit(view);
        }
    }

    private void UpdateUnits(IReadOnlyList<SquadUpdate> updates, Dictionary<CombatActor, UnitView> viewByActor)
    {
        foreach (SquadUpdate update in updates)
        {
            UnitView view = viewByActor[update.Member.Actor];
            view.SetUsesProjectile(UsesProjectile(update.Synergy));
            if (!update.StatsChanged) continue;

            view.Actor.UpdateStats(update.Synergy.FinalStats, update.Synergy.DamageMultiplier, update.Synergy.TargetCount);
            view.SetAttackBuffed(IsAttackBuffed(update.Synergy));
            view.Refresh();
            view.PlayChangeGlow();
        }
    }

    private void SpawnUnits(IReadOnlyList<SquadSpawn> spawns)
    {
        foreach (SquadSpawn spawn in spawns)
        {
            WeaponItemSO weapon = spawn.Synergy.Weapon.Data as WeaponItemSO;
            if (weapon == null || weapon.UnitClass == null) continue;

            UnitStats stats = spawn.Synergy.FinalStats;
            for (int i = 0; i < spawn.Count; i++)
            {
                float x = unitStartX - units.Count * unitSpacing;
                CombatActor actor = new(stats.MaxHP, stats.Attack, stats.Defense, stats.AttackSpeed,
                    stats.AttackRange, stats.MoveSpeed, spawn.Synergy.DamageMultiplier, x, stats.CritChance, stats.CritDamage,
                    spawn.Synergy.TargetCount);

                PlaceInFormation(actor, weapon.UnitClass);

                UnitView view = unitCreator.GetUnit();
                view.Initialize(actor, weapon.UnitClass, groundY, spawn.Synergy.Weapon.InstanceId);
                view.SetAttackBuffed(IsAttackBuffed(spawn.Synergy));
                view.SetUsesProjectile(UsesProjectile(spawn.Synergy));
                view.SetHighlighted(highlightedWeaponId >= 0 && view.SourceWeaponId == highlightedWeaponId);
                units.Add(view);
                view.PlayChangeGlow();
            }
        }
    }

    private static bool UsesProjectile(WeaponSynergy synergy)
    {
        return synergy.AttackMode != null && synergy.AttackMode.UseProjectile;
    }

    //사거리 지점 중심 원 안에서 자리를 뽑는다. 같은 직업 유닛과는 최소 거리를 띄우고, 정지 거리가 최소 정지 거리 아래로 내려가지 않게 dx를 제한한다
    private void PlaceInFormation(CombatActor actor, UnitClassSO unitClass)
    {
        GameBalanceSO balance = Balance;
        if (balance == null) return;

        List<Vector2> sameClass = new();
        foreach (UnitView unit in units)
        {
            if (unit.UnitClass == unitClass) sameClass.Add(unit.Actor.Offset);
        }

        float maxDx = actor.AttackRange - balance.MinStopDistance;
        Vector2 offset = FormationPlanner.PickOffset(sameClass, balance.FormationDiameter * 0.5f, balance.FormationMinDistance, maxDx, random);
        actor.SetFormation(offset, balance.MinStopDistance);
    }

    //시너지로 공격력이 기본보다 오른 무기인지
    private static bool IsAttackBuffed(WeaponSynergy synergy)
    {
        return synergy.FinalStats.Attack > synergy.BaseStats.Attack + 0.0001f;
    }

    //호버 대상의 원본 무기에서 나온 유닛만 강조한다(대상이 없거나 대기 슬롯이면 모두 해제)
    private void OnHoverTargetChanged(HoverTarget target)
    {
        highlightedWeaponId = target.HighlightId;
        foreach (UnitView unit in units)
        {
            unit.SetHighlighted(highlightedWeaponId >= 0 && unit.SourceWeaponId == highlightedWeaponId);
        }
    }

    //빙고 줄이 새로 완성되면 모든 유닛에 버프 효과를 재생한다
    private void OnBingoCompleted(IReadOnlyList<BingoLine> lines)
    {
        foreach (UnitView unit in units) unit.PlayBuffEffect();
    }
}
