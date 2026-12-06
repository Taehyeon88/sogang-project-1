using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F08 SquadReconciler 검증. 인원 그대로·증가·감소(체력 낮은 순)·무기 제거·새 무기·스탯 변경 감지·결정성을 확인한다.
public class SquadReconcilerTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static readonly UnitStats baseStats = new UnitStats(12f, 80f, 5f, 1.2f, 6f, 2.5f);

    private static WeaponSynergy Synergy(int weaponId, int headcount, UnitStats? stats = null)
    {
        PlacedItem weapon = new(weaponId, new ItemShape(cell1), new Vector2Int(weaponId, 0), 0);
        UnitStats final = stats ?? baseStats;
        return new WeaponSynergy(weapon, headcount, headcount, headcount, false, null, 1f, baseStats, final, new List<SynergyEffect>());
    }

    private static SynergyResult Target(params WeaponSynergy[] synergies)
    {
        return new SynergyResult(synergies);
    }

    private static SquadMember Member(int weaponId, float hp = 80f, UnitStats? stats = null)
    {
        UnitStats s = stats ?? baseStats;
        CombatActor actor = new(s.MaxHP, s.Attack, s.Defense, s.AttackSpeed, s.AttackRange, s.MoveSpeed, 1f, 0f);
        actor.TakeDamage(s.MaxHP - hp);
        return new SquadMember(actor, weaponId);
    }

    [Test]
    public void 인원이_그대로면_생성도_제거도_없고_모두_유지된다()
    {
        List<SquadMember> current = new() { Member(1), Member(1) };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 2)));

        Assert.AreEqual(0, plan.Removals.Count);
        Assert.AreEqual(0, plan.Spawns.Count);
        Assert.AreEqual(2, plan.Updates.Count);
    }

    [Test]
    public void 스탯이_같으면_StatsChanged가_거짓이고_다르면_참이다()
    {
        List<SquadMember> current = new() { Member(1) };
        UnitStats stronger = new(15f, 80f, 5f, 1.2f, 6f, 2.5f);

        SquadPlan same = SquadReconciler.Reconcile(current, Target(Synergy(1, 1)));
        SquadPlan changed = SquadReconciler.Reconcile(current, Target(Synergy(1, 1, stronger)));

        Assert.IsFalse(same.Updates[0].StatsChanged);
        Assert.IsTrue(changed.Updates[0].StatsChanged);
    }

    [Test]
    public void 인원이_늘면_차이만큼_생성한다()
    {
        List<SquadMember> current = new() { Member(1) };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 3)));

        Assert.AreEqual(0, plan.Removals.Count);
        Assert.AreEqual(1, plan.Updates.Count);
        Assert.AreEqual(1, plan.Spawns.Count);
        Assert.AreEqual(2, plan.Spawns[0].Count);
        Assert.AreEqual(1, plan.Spawns[0].Synergy.Weapon.InstanceId);
    }

    [Test]
    public void 인원이_줄면_체력이_낮은_유닛부터_제거한다()
    {
        SquadMember healthy = Member(1, hp: 80f);
        SquadMember weak = Member(1, hp: 10f);
        SquadMember middle = Member(1, hp: 40f);
        List<SquadMember> current = new() { healthy, weak, middle };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 1)));

        Assert.AreEqual(2, plan.Removals.Count);
        Assert.AreSame(weak.Actor, plan.Removals[0].Actor);
        Assert.AreSame(middle.Actor, plan.Removals[1].Actor);
        Assert.AreEqual(1, plan.Updates.Count);
        Assert.AreSame(healthy.Actor, plan.Updates[0].Member.Actor);
    }

    [Test]
    public void 체력이_같으면_나중에_만든_유닛부터_제거한다()
    {
        SquadMember first = Member(1);
        SquadMember second = Member(1);
        SquadMember third = Member(1);
        List<SquadMember> current = new() { first, second, third };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 1)));

        Assert.AreSame(third.Actor, plan.Removals[0].Actor);
        Assert.AreSame(second.Actor, plan.Removals[1].Actor);
        Assert.AreSame(first.Actor, plan.Updates[0].Member.Actor);
    }

    [Test]
    public void 무기가_격자에서_사라지면_그_무기의_유닛이_전부_제거된다()
    {
        List<SquadMember> current = new() { Member(1), Member(1), Member(2) };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(2, 1)));

        Assert.AreEqual(2, plan.Removals.Count);
        foreach (SquadMember removed in plan.Removals) Assert.AreEqual(1, removed.WeaponInstanceId);
        Assert.AreEqual(1, plan.Updates.Count);
        Assert.AreEqual(0, plan.Spawns.Count);
    }

    [Test]
    public void 인원이_0이_되면_그_무기의_유닛이_전부_제거된다()
    {
        List<SquadMember> current = new() { Member(1), Member(1) };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 0)));

        Assert.AreEqual(2, plan.Removals.Count);
        Assert.AreEqual(0, plan.Updates.Count);
        Assert.AreEqual(0, plan.Spawns.Count);
    }

    [Test]
    public void 새_무기는_인원만큼_생성한다()
    {
        SquadPlan plan = SquadReconciler.Reconcile(new List<SquadMember>(), Target(Synergy(5, 3)));

        Assert.AreEqual(1, plan.Spawns.Count);
        Assert.AreEqual(3, plan.Spawns[0].Count);
        Assert.AreEqual(0, plan.Removals.Count);
        Assert.AreEqual(0, plan.Updates.Count);
    }

    [Test]
    public void 인원이_0인_새_무기는_생성하지_않는다()
    {
        SquadPlan plan = SquadReconciler.Reconcile(new List<SquadMember>(), Target(Synergy(5, 0)));

        Assert.AreEqual(0, plan.Spawns.Count);
    }

    [Test]
    public void 여러_무기를_독립적으로_처리한다()
    {
        List<SquadMember> current = new() { Member(1), Member(1), Member(2) };

        SquadPlan plan = SquadReconciler.Reconcile(current, Target(Synergy(1, 1), Synergy(2, 3), Synergy(3, 2)));

        Assert.AreEqual(1, plan.Removals.Count);
        Assert.AreEqual(1, plan.Removals[0].WeaponInstanceId);
        Assert.AreEqual(2, plan.Updates.Count);
        Assert.AreEqual(2, plan.Spawns.Count);
        Assert.AreEqual(2, plan.Spawns[0].Synergy.Weapon.InstanceId);
        Assert.AreEqual(2, plan.Spawns[0].Count);
        Assert.AreEqual(3, plan.Spawns[1].Synergy.Weapon.InstanceId);
        Assert.AreEqual(2, plan.Spawns[1].Count);
    }

    [Test]
    public void 같은_입력이면_같은_계획이다()
    {
        List<SquadMember> current = new() { Member(1, 30f), Member(1, 60f), Member(2), Member(3) };
        SynergyResult target = Target(Synergy(1, 1), Synergy(2, 2));

        SquadPlan first = SquadReconciler.Reconcile(current, target);
        SquadPlan second = SquadReconciler.Reconcile(current, target);

        Assert.AreEqual(first.Removals.Count, second.Removals.Count);
        for (int i = 0; i < first.Removals.Count; i++) Assert.AreSame(first.Removals[i].Actor, second.Removals[i].Actor);
        Assert.AreEqual(first.Spawns.Count, second.Spawns.Count);
        Assert.AreEqual(first.Updates.Count, second.Updates.Count);
    }
}
