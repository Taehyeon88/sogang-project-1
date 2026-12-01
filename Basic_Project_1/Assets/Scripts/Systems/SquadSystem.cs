using System.Collections.Generic;
using UnityEngine;

//부대 시스템. 레이아웃이 바뀔 때마다 무기별 시너지 결과와 살아 있는 유닛을 맞춘다(유지·스탯 갱신·생성·제거). 바뀐 유닛은 발광시킨다.
public class SquadSystem : Singleton<SquadSystem>
{
    public IReadOnlyList<UnitView> Units => units;
    public float GroundY => groundY;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private Transform viewRoot;

    [Header("월드 배치")]
    [SerializeField] private float groundY = -4.6f;
    [SerializeField] private float unitStartX = -6f;
    [SerializeField] private float unitSpacing = 0.5f;

    private readonly List<UnitView> units = new();
    private InventorySystem subscribed;

    private void OnEnable()
    {
        subscribed = inventory;
        if (subscribed == null) return;

        subscribed.OnLayoutChanged += Apply;
        if (subscribed.Current != null) Apply(subscribed.Current);
    }

    private void OnDisable()
    {
        if (subscribed != null) subscribed.OnLayoutChanged -= Apply;
        subscribed = null;
    }

    //Publics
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
            DestroyObject(view.gameObject);
        }
    }

    private void UpdateUnits(IReadOnlyList<SquadUpdate> updates, Dictionary<CombatActor, UnitView> viewByActor)
    {
        foreach (SquadUpdate update in updates)
        {
            if (!update.StatsChanged) continue;

            UnitView view = viewByActor[update.Member.Actor];
            view.Actor.UpdateStats(update.Synergy.FinalStats, update.Synergy.DamageMultiplier);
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
                    stats.AttackRange, stats.MoveSpeed, spawn.Synergy.DamageMultiplier, x);

                UnitView view = CreateView();
                view.Initialize(actor, weapon.UnitClass, groundY, spawn.Synergy.Weapon.InstanceId);
                units.Add(view);
                view.PlayChangeGlow();
            }
        }
    }

    private UnitView CreateView()
    {
        GameObject viewObject = new("Unit");
        if (viewRoot != null) viewObject.transform.SetParent(viewRoot, false);
        return viewObject.AddComponent<UnitView>();
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
