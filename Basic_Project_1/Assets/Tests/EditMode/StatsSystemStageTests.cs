using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F13 StatsSystem + StageSystem 연동 검증. 클리어·실패 기록의 스테이지-웨이브 번호, 실패 처리 중 StageSystem이 새 웨이브를 먼저 시작해도(구독 순서 무관) 실패한 웨이브의 번호가 기록되는지, 진행 중 번호 프로퍼티를 확인한다.
public class StatsSystemStageTests
{
    private readonly List<GameObject> created = new();
    private TestStage rig;
    private StatsSystem stats;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        TestDataSystem.Clear();
    }

    private static WaveSpec Easy()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 20f, 8f);
    }

    private static WaveSpec Tough()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 100000f, 8f);
    }

    //statsFirst가 true면 StatsSystem이 StageSystem보다 먼저 이벤트를 받는다(false면 StageSystem이 먼저 새 웨이브를 시작한다)
    private void Setup(bool statsFirst, params StageSO[] stages)
    {
        rig = TestStage.Make(created, stages);
        GameObject statsObject = new("StatsForStage");
        created.Add(statsObject);
        stats = statsObject.AddComponent<StatsSystem>();
        SerializedObject so = new(stats);
        so.FindProperty("battle").objectReferenceValue = rig.Battle;
        so.FindProperty("inventory").objectReferenceValue = rig.Inventory;
        so.FindProperty("stage").objectReferenceValue = rig.Stage;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (statsFirst)
        {
            TestLifecycle.Disable(rig.Stage);
            TestLifecycle.Enable(stats);
            TestLifecycle.Enable(rig.Stage);
        }
        else
        {
            TestLifecycle.Enable(stats);
        }
    }

    private static StageSO Stage(int number, params WaveSpec[] waves)
    {
        WeaponItemSO drop = TestSoFactory.Weapon(new[] { new Vector2Int(0, 0) }, TestSoFactory.UnitClass(), displayName: "드랍무기");
        DropTableSO table = TestSoFactory.DropTable(0f, 1, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f }, drop);
        return TestSoFactory.Stage(number, 10, 5, table, null, waves);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void 클리어와_실패_기록에_스테이지_웨이브_번호가_붙고_실패_처리_중_새_웨이브가_시작돼도_실패한_웨이브의_번호다(bool statsFirst)
    {
        Setup(statsFirst, Stage(2, Easy(), Tough()));
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => stats.Records.Count >= 2, dt: 0.5f));

        Assert.IsFalse(stats.Records[0].Failed);
        Assert.AreEqual(2, stats.Records[0].StageNumber);
        Assert.AreEqual(1, stats.Records[0].StageWave);
        Assert.IsTrue(stats.Records[1].Failed);
        Assert.AreEqual(2, stats.Records[1].StageNumber);
        Assert.AreEqual(2, stats.Records[1].StageWave);
        Assert.AreEqual(2, stats.Records[1].Result.WaveIndex);
        Assert.IsFalse(stats.Records[1].HasPrevious);
        Assert.Greater(stats.Records[1].Result.TotalDamage, 0f);
        Assert.GreaterOrEqual(stats.Records[1].Result.ClearTime, rig.Battle.TimeLimit);
    }

    [Test]
    public void 진행_중_번호는_가장_최근에_시작한_웨이브의_번호다()
    {
        Setup(false, Stage(3, Easy(), Easy()));

        rig.Stage.StartStage(0);
        Assert.AreEqual(3, stats.CurrentStageNumber);
        Assert.AreEqual(1, stats.CurrentStageWave);

        rig.RunUntil(() => rig.Stage.WaveNumber == 2);
        Assert.AreEqual(3, stats.CurrentStageNumber);
        Assert.AreEqual(2, stats.CurrentStageWave);
    }
}
