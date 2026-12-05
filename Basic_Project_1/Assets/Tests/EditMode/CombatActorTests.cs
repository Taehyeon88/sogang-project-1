using System.Collections.Generic;
using NUnit.Framework;

//F07 CombatActor·TargetSelector 검증. 접근·정지, 첫 공격, 공격 주기, 공속/이속 0, 사망 처리, 타깃 선택을 확인한다.
public class CombatActorTests
{
    private const float delta = 0.0001f;
    private const int minDamage = 5;

    //(maxHP, attack, defense, attackSpeed, range, moveSpeed, multiplier, x)
    private static CombatActor Attacker(float x = 0f, float range = 2f, float moveSpeed = 2f, float attackSpeed = 1f, float attack = 20f)
    {
        return new CombatActor(100f, attack, 0f, attackSpeed, range, moveSpeed, 1f, x);
    }

    private static CombatActor Dummy(float x, float hp = 100f, float defense = 0f)
    {
        return new CombatActor(hp, 0f, defense, 0f, 0f, 0f, 1f, x);
    }

    //접근
    [Test]
    public void 사거리_밖이면_이동_속도만큼_접근한다()
    {
        CombatActor unit = Attacker(x: 0f, range: 2f, moveSpeed: 2f);
        CombatActor target = Dummy(10f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.AreEqual(2f, unit.X, delta);
        Assert.IsFalse(result.Attacked);
    }

    [Test]
    public void 사거리에_닿으면_멈추고_목표를_넘지_않는다()
    {
        CombatActor unit = Attacker(x: 0f, range: 2f, moveSpeed: 100f);
        CombatActor target = Dummy(10f);

        unit.Tick(1f, target, minDamage);

        Assert.AreEqual(8f, unit.X, delta);
    }

    [Test]
    public void 목표가_왼쪽이면_왼쪽으로_접근한다()
    {
        CombatActor unit = Attacker(x: 0f, range: 2f, moveSpeed: 2f);
        CombatActor target = Dummy(-10f);

        unit.Tick(1f, target, minDamage);

        Assert.AreEqual(-2f, unit.X, delta);
    }

    [Test]
    public void 이동_속도가_0이면_움직이지_않는다()
    {
        CombatActor unit = Attacker(x: 0f, range: 2f, moveSpeed: 0f);

        unit.Tick(1f, Dummy(10f), minDamage);

        Assert.AreEqual(0f, unit.X, delta);
    }

    //공격
    [Test]
    public void 사거리_안이면_첫_틱에_즉시_공격한다()
    {
        CombatActor unit = Attacker(x: 0f, range: 5f, attack: 20f);
        CombatActor target = Dummy(3f, defense: 8f);

        CombatTickResult result = unit.Tick(0.1f, target, minDamage);

        Assert.IsTrue(result.Attacked);
        Assert.AreEqual(12f, result.Damage, delta);
        Assert.AreEqual(12f, result.AppliedDamage, delta);
        Assert.AreEqual(88f, target.HP, delta);
    }

    [Test]
    public void 접근해서_사거리에_닿은_틱에_바로_공격한다()
    {
        CombatActor unit = Attacker(x: 0f, range: 2f, moveSpeed: 100f);
        CombatActor target = Dummy(10f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.IsTrue(result.Attacked);
    }

    [Test]
    public void 공격_속도_2이면_0점5초마다_공격한다()
    {
        CombatActor unit = Attacker(range: 5f, attackSpeed: 2f);
        CombatActor target = Dummy(3f, hp: 1000f);
        List<bool> attacks = new();

        for (int i = 0; i < 4; i++) attacks.Add(unit.Tick(0.25f, target, minDamage).Attacked);

        CollectionAssert.AreEqual(new[] { true, false, true, false }, attacks);
    }

    [Test]
    public void 공격_속도가_0이면_공격하지_않는다()
    {
        CombatActor unit = Attacker(range: 5f, attackSpeed: 0f);
        CombatActor target = Dummy(3f);

        Assert.IsFalse(unit.Tick(1f, target, minDamage).Attacked);
        Assert.AreEqual(100f, target.HP, delta);
    }

    [Test]
    public void 타깃이_죽었거나_없으면_아무것도_하지_않는다()
    {
        CombatActor unit = Attacker(range: 5f);
        CombatActor dead = Dummy(3f, hp: 10f);
        dead.TakeDamage(10f);

        Assert.IsFalse(unit.Tick(1f, dead, minDamage).Attacked);
        Assert.IsFalse(unit.Tick(1f, null, minDamage).Attacked);
    }

    [Test]
    public void 쓰러진_개체는_행동하지_않는다()
    {
        CombatActor unit = Attacker(range: 5f);
        unit.TakeDamage(1000f);

        Assert.IsFalse(unit.Tick(1f, Dummy(3f), minDamage).Attacked);
    }

    [Test]
    public void 처치하면_TargetKilled가_참이고_실제_깎인_체력만_계산된다()
    {
        CombatActor unit = Attacker(range: 5f, attack: 50f);
        CombatActor target = Dummy(3f, hp: 10f);

        CombatTickResult result = unit.Tick(0.1f, target, minDamage);

        Assert.IsTrue(result.TargetKilled);
        Assert.AreEqual(50f, result.Damage, delta);
        Assert.AreEqual(10f, result.AppliedDamage, delta);
        Assert.IsFalse(target.IsAlive);
    }

    //체력·초기화
    [Test]
    public void TakeDamage는_체력을_0_아래로_내리지_않고_실제_깎인_양을_돌려준다()
    {
        CombatActor actor = Dummy(0f, hp: 30f);

        Assert.AreEqual(20f, actor.TakeDamage(20f), delta);
        Assert.AreEqual(10f, actor.TakeDamage(50f), delta);
        Assert.AreEqual(0f, actor.HP, delta);
        Assert.IsFalse(actor.IsAlive);
        Assert.AreEqual(0f, actor.TakeDamage(5f), delta);
    }

    [Test]
    public void ResetState는_체력_위치_쿨다운을_초기화한다()
    {
        CombatActor unit = Attacker(range: 5f, attackSpeed: 1f);
        CombatActor target = Dummy(3f, hp: 1000f);
        unit.Tick(0.1f, target, minDamage);
        unit.TakeDamage(40f);

        unit.ResetState(1f);

        Assert.AreEqual(1f, unit.X, delta);
        Assert.AreEqual(unit.MaxHP, unit.HP, delta);
        Assert.IsTrue(unit.Tick(0.1f, target, minDamage).Attacked);
    }

    //타깃 선택
    [Test]
    public void 가장_가까운_적을_고른다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor far = Dummy(9f);
        CombatActor near = Dummy(4f);

        Assert.AreSame(near, TargetSelector.FindNearest(unit, new List<CombatActor> { far, near }));
    }

    [Test]
    public void 죽은_적은_타깃에서_제외된다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor dead = Dummy(1f, hp: 5f);
        dead.TakeDamage(5f);
        CombatActor alive = Dummy(8f);

        Assert.AreSame(alive, TargetSelector.FindNearest(unit, new List<CombatActor> { dead, alive }));
    }

    [Test]
    public void 후보가_없거나_모두_죽었으면_null이다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor dead = Dummy(1f, hp: 5f);
        dead.TakeDamage(5f);

        Assert.IsNull(TargetSelector.FindNearest(unit, new List<CombatActor>()));
        Assert.IsNull(TargetSelector.FindNearest(unit, new List<CombatActor> { dead }));
    }

    [Test]
    public void 거리가_같으면_목록에서_먼저_나온_적을_고른다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor left = Dummy(-3f);
        CombatActor right = Dummy(3f);

        Assert.AreSame(left, TargetSelector.FindNearest(unit, new List<CombatActor> { left, right }));
        Assert.AreSame(right, TargetSelector.FindNearest(unit, new List<CombatActor> { right, left }));
    }

    //스탯 갱신
    [Test]
    public void UpdateStats는_체력_비율을_유지하고_스탯을_바꾼다()
    {
        CombatActor unit = new(100f, 10f, 2f, 1f, 3f, 2f, 1f, 5f);
        unit.TakeDamage(50f);

        unit.UpdateStats(new UnitStats(20f, 200f, 6f, 2f, 8f, 4f), 1.5f);

        Assert.AreEqual(200f, unit.MaxHP, delta);
        Assert.AreEqual(100f, unit.HP, delta);
        Assert.AreEqual(20f, unit.Attack, delta);
        Assert.AreEqual(6f, unit.Defense, delta);
        Assert.AreEqual(2f, unit.AttackSpeed, delta);
        Assert.AreEqual(8f, unit.AttackRange, delta);
        Assert.AreEqual(4f, unit.MoveSpeed, delta);
        Assert.AreEqual(1.5f, unit.DamageMultiplier, delta);
        Assert.AreEqual(5f, unit.X, delta);
    }

    [Test]
    public void UpdateStats는_쓰러진_개체를_살리지_않는다()
    {
        CombatActor unit = new(100f, 10f, 2f, 1f, 3f, 2f, 1f, 0f);
        unit.TakeDamage(100f);

        unit.UpdateStats(new UnitStats(10f, 300f, 2f, 1f, 3f, 2f), 1f);

        Assert.IsFalse(unit.IsAlive);
        Assert.AreEqual(0f, unit.HP, delta);
    }

    [Test]
    public void HasStats는_모든_값이_같을_때만_참이다()
    {
        CombatActor unit = new(100f, 10f, 2f, 1f, 3f, 2f, 1f, 0f);
        UnitStats same = new(10f, 100f, 2f, 1f, 3f, 2f);

        Assert.IsTrue(unit.HasStats(same, 1f));
        Assert.IsFalse(unit.HasStats(same, 1.2f));
        Assert.IsFalse(unit.HasStats(new UnitStats(11f, 100f, 2f, 1f, 3f, 2f), 1f));
        Assert.IsFalse(unit.HasStats(new UnitStats(10f, 100f, 2f, 1f, 3f, 2.5f), 1f));
        Assert.IsTrue(unit.HasStats(new UnitStats(10.00001f, 100f, 2f, 1f, 3f, 2f), 1f));
    }

    //치명타
    [Test]
    public void 치명타가_터지면_치명타_피해만큼_배율이_붙고_IsCrit이다()
    {
        CombatActor unit = new(100f, 20f, 0f, 1f, 2f, 2f, 1f, 0f, 100f, 100f);
        unit.SetRandom(() => 0f);
        CombatActor target = Dummy(1f, 200f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.IsTrue(result.IsCrit);
        Assert.AreEqual(40f, result.Damage, delta);
    }

    [Test]
    public void 치명타_확률이_0이면_치명타가_없다()
    {
        CombatActor unit = new(100f, 20f, 0f, 1f, 2f, 2f, 1f, 0f, 0f, 100f);
        unit.SetRandom(() => 0f);
        CombatActor target = Dummy(1f, 200f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.IsFalse(result.IsCrit);
        Assert.AreEqual(20f, result.Damage, delta);
    }

    //여러 대상
    [Test]
    public void 가까운_순으로_정한_수만큼_살아_있는_대상을_고른다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor near = Dummy(3f);
        CombatActor dead = Dummy(4f);
        CombatActor mid = Dummy(5f);
        CombatActor far = Dummy(9f);
        dead.TakeDamage(1000f);
        List<CombatActor> results = new() { far };

        TargetSelector.FindNearest(unit, new List<CombatActor> { far, mid, dead, near }, 2, results);

        Assert.AreEqual(2, results.Count);
        Assert.AreSame(near, results[0]);
        Assert.AreSame(mid, results[1]);
        Assert.AreSame(near, TargetSelector.FindNearest(unit, new List<CombatActor> { far, mid, dead, near }));
    }

    [Test]
    public void 대상이_모자라면_있는_만큼만_고르고_동거리는_목록_순서다()
    {
        CombatActor unit = Attacker(x: 0f);
        CombatActor first = Dummy(3f);
        CombatActor second = Dummy(-3f);
        List<CombatActor> results = new();

        TargetSelector.FindNearest(unit, new List<CombatActor> { first, second }, 3, results);

        Assert.AreEqual(2, results.Count);
        Assert.AreSame(first, results[0]);
        Assert.AreSame(second, results[1]);
    }

    [Test]
    public void 추가_대상은_거리와_쿨다운과_무관하게_각자의_방어력으로_맞는다()
    {
        CombatActor unit = new(100f, 20f, 0f, 1f, 2f, 0f, 1f, 0f, targetCount: 2);
        CombatActor front = Dummy(1f);
        CombatActor back = Dummy(50f, defense: 8f);

        CombatTickResult first = unit.Tick(0.1f, front, minDamage);
        CombatTickResult extra = unit.HitExtra(back, minDamage, first.IsCrit);

        Assert.IsTrue(first.Attacked);
        Assert.IsTrue(extra.Attacked);
        Assert.AreEqual(20f, first.Damage, delta);
        Assert.AreEqual(12f, extra.Damage, delta);
        Assert.AreEqual(88f, back.HP, delta);
    }

    [Test]
    public void 추가_대상은_넘겨받은_치명타_여부를_그대로_쓴다()
    {
        CombatActor unit = new(100f, 20f, 0f, 1f, 2f, 0f, 1f, 0f, 0f, 50f, 2);
        CombatActor back = Dummy(50f);

        CombatTickResult extra = unit.HitExtra(back, minDamage, true);

        Assert.IsTrue(extra.IsCrit);
        Assert.AreEqual(30f, extra.Damage, delta);
    }

    [Test]
    public void 대상_수가_다르면_스탯이_다른_것으로_본다()
    {
        CombatActor unit = new(100f, 20f, 0f, 1f, 2f, 0f, 1f, 0f, targetCount: 2);
        UnitStats stats = new(20f, 100f, 0f, 1f, 2f, 0f);

        Assert.IsTrue(unit.HasStats(stats, 1f, 2));
        Assert.IsFalse(unit.HasStats(stats, 1f, 3));

        unit.UpdateStats(stats, 1f, 3);
        Assert.AreEqual(3, unit.TargetCount);
    }

    //투사체 공격: 공격 시작과 피해 적용을 나눠 쓴다
    [Test]
    public void TryBeginAttack은_피해_없이_공격_시작만_알리고_쿨다운을_건다()
    {
        CombatActor attacker = new(100f, 12f, 0f, 1f, 5f, 0f, 1f, 0f);
        CombatActor target = new(50f, 0f, 2f, 0f, 0f, 0f, 1f, 3f);

        Assert.IsTrue(attacker.TryBeginAttack(0.1f, target, out bool isCrit));
        Assert.IsFalse(isCrit);
        Assert.AreEqual(50f, target.HP, 0.001f);

        Assert.IsFalse(attacker.TryBeginAttack(0.5f, target, out _));

        CombatTickResult hit = attacker.HitExtra(target, 1, false);
        Assert.IsTrue(hit.Attacked);
        Assert.AreEqual(40f, target.HP, 0.001f);
    }
}
