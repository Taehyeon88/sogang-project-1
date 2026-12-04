using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//배치 원 검증. FormationPlanner가 원 안·dx 상한 안의 자리를 뽑고 같은 직업과 최소 거리를 띄우는지(못 띄우면 가장 먼 후보), CombatActor가 오프셋만큼 옮긴 정지 거리에서 멈춰 공격하고 항상 타깃보다 뒤에 서는지 확인한다.
public class FormationPlannerTests
{
    private const float delta = 0.0001f;
    private const int minDamage = 5;

    //주어진 값을 순서대로 돌려 쓰는 난수
    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[index++ % values.Length];
    }

    private static CombatActor Attacker(float range)
    {
        return new CombatActor(100f, 20f, 0f, 1f, range, 100f, 1f, 0f);
    }

    private static CombatActor Dummy(float x)
    {
        return new CombatActor(100f, 0f, 0f, 0f, 0f, 0f, 1f, x);
    }

    //FormationPlanner
    [Test]
    public void 뽑은_자리는_항상_원_안이고_dx_상한을_넘지_않는다()
    {
        System.Random seeded = new(7);
        Func<float> rng = () => (float)seeded.NextDouble();

        for (int i = 0; i < 300; i++)
        {
            Vector2 offset = FormationPlanner.PickOffset(null, 0.4f, 0.3f, 0.1f, rng);

            Assert.LessOrEqual(offset.magnitude, 0.4f + delta);
            Assert.LessOrEqual(offset.x, 0.1f + delta);
        }
    }

    [Test]
    public void 같은_난수면_같은_자리를_뽑는다()
    {
        Vector2 first = FormationPlanner.PickOffset(null, 0.4f, 0.3f, 1f, Sequence(0.3f, 0.8f));
        Vector2 second = FormationPlanner.PickOffset(null, 0.4f, 0.3f, 1f, Sequence(0.3f, 0.8f));

        Assert.AreEqual(first, second);
    }

    [Test]
    public void 같은_직업과_최소_거리보다_가까운_후보는_버리고_다시_뽑는다()
    {
        List<Vector2> taken = new() { Vector2.zero };

        //첫 후보 (0,0)은 거리 0이라 버리고, 둘째 후보 (0, 0.4)를 쓴다
        Vector2 offset = FormationPlanner.PickOffset(taken, 0.4f, 0.3f, 1f, Sequence(0f, 0f, 1f, 0.25f));

        Assert.AreEqual(0f, offset.x, delta);
        Assert.AreEqual(0.4f, offset.y, delta);
    }

    [Test]
    public void 최소_거리를_못_지키면_가장_멀리_떨어진_후보를_쓴다()
    {
        List<Vector2> taken = new() { Vector2.zero };

        //후보 (0,0) · (0.2,0) · (-0.4,0)이 반복되고 최소 거리 10은 지킬 수 없다
        Vector2 offset = FormationPlanner.PickOffset(taken, 0.4f, 10f, 1f, Sequence(0f, 0f, 0.25f, 0f, 1f, 0.5f));

        Assert.AreEqual(-0.4f, offset.x, delta);
        Assert.AreEqual(0f, offset.y, delta);
    }

    [Test]
    public void dx_상한을_넘는_후보는_상한으로_접는다()
    {
        Vector2 offset = FormationPlanner.PickOffset(null, 0.4f, 0.3f, 0.1f, Sequence(1f, 0f));

        Assert.AreEqual(0.1f, offset.x, delta);
    }

    //CombatActor 정지 거리
    [Test]
    public void 자리가_없으면_정지_거리는_사거리와_같다()
    {
        CombatActor unit = Attacker(2f);
        CombatActor target = Dummy(10f);

        unit.Tick(1f, target, minDamage);

        Assert.AreEqual(2f, unit.StopDistance, delta);
        Assert.AreEqual(8f, unit.X, delta);
    }

    [Test]
    public void dx가_양수면_사거리_지점보다_적_쪽으로_더_다가가_멈추고_공격한다()
    {
        CombatActor unit = Attacker(2f);
        unit.SetFormation(new Vector2(0.5f, 0.1f), 0.3f);
        CombatActor target = Dummy(10f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.AreEqual(8.5f, unit.X, delta);
        Assert.IsTrue(result.Attacked);
    }

    [Test]
    public void dx가_음수면_사거리_지점보다_뒤에_멈추고_그_자리에서_공격한다()
    {
        CombatActor unit = Attacker(2f);
        unit.SetFormation(new Vector2(-0.4f, 0f), 0.3f);
        CombatActor target = Dummy(10f);

        CombatTickResult result = unit.Tick(1f, target, minDamage);

        Assert.AreEqual(7.6f, unit.X, delta);
        Assert.IsTrue(result.Attacked);
    }

    [Test]
    public void dx가_커도_최소_정지_거리에서_멈춰_항상_타깃보다_뒤에_선다()
    {
        CombatActor unit = Attacker(1f);
        unit.SetFormation(new Vector2(5f, 0f), 0.3f);
        CombatActor target = Dummy(10f);

        unit.Tick(1f, target, minDamage);

        Assert.AreEqual(9.7f, unit.X, delta);
        Assert.Less(unit.X, target.X);
    }

    [Test]
    public void 스탯이_바뀌어도_자리는_유지되고_정지_거리는_새_사거리를_따른다()
    {
        CombatActor unit = Attacker(2f);
        unit.SetFormation(new Vector2(0.5f, -0.2f), 0.3f);

        unit.UpdateStats(new UnitStats(20f, 100f, 0f, 1f, 4f, 100f), 1f);

        Assert.AreEqual(new Vector2(0.5f, -0.2f), unit.Offset);
        Assert.AreEqual(3.5f, unit.StopDistance, delta);
    }
}
