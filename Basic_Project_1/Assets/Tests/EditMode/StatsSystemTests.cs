using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F13 StatsSystem 검증. 웨이브 클리어마다 기록, 클리어 이후 배치 변경의 별표 표시(초기 배치는 제외), 보관 개수 제한, F2 토글 이벤트, 구독 해제를 확인한다.
public class StatsSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private BattleSystem battle;
    private StatsSystem stats;
    private int recordEvents;

    [SetUp]
    public void SetUp()
    {
        recordEvents = 0;
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();

        GameObject inventoryObject = new("InventoryForStats");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = balance;
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0), (relic, new Vector2Int(6, 6), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject squadObject = new("SquadForStats");
        created.Add(squadObject);
        SquadSystem squad = squadObject.AddComponent<SquadSystem>();
        UnitCreator creator = TestCreators.Unit(created);
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = creator;
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        inventory.OnLayoutChanged += squad.Apply; //EditMode에서는 OnEnable이 호출되지 않으므로 직접 구독
        squad.Apply(inventory.Current);

        EnemyDataSO enemy = TestSoFactory.EnemyData(maxHP: 20f, defense: 8f);
        WaveDataSO wave = TestSoFactory.WaveData(1.2f, enemy, enemy, enemy);

        GameObject battleObject = new("BattleForStats");
        created.Add(battleObject);
        battle = battleObject.AddComponent<BattleSystem>();
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("squad").objectReferenceValue = squad;
        battleSo.FindProperty("balance").objectReferenceValue = balance;
        battleSo.FindProperty("wave").objectReferenceValue = wave;
        battleSo.FindProperty("unitCreator").objectReferenceValue = creator;
        battleSo.FindProperty("damageTextCreator").objectReferenceValue = TestCreators.DamageText(created);
        battleSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject statsObject = new("StatsSystemTest");
        created.Add(statsObject);
        stats = statsObject.AddComponent<StatsSystem>();
        SerializedObject statsSo = new(stats);
        statsSo.FindProperty("battle").objectReferenceValue = battle;
        statsSo.FindProperty("inventory").objectReferenceValue = inventory;
        statsSo.FindProperty("balance").objectReferenceValue = balance;
        statsSo.ApplyModifiedPropertiesWithoutUndo();

        TestLifecycle.Enable(stats);
        stats.OnRecordsChanged += () => recordEvents++;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    //기록이 targetCount개가 될 때까지 전투를 진행한다(웨이브 사이 대기 후 다음 웨이브도 자동 시작)
    private bool RunUntilRecords(int targetCount, float dt = 0.1f, int maxTicks = 50000)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            if (stats.Records.Count >= targetCount) return true;
            battle.Tick(dt);
        }
        return stats.Records.Count >= targetCount;
    }

    [Test]
    public void 웨이브가_클리어될_때마다_기록이_추가된다()
    {
        battle.StartWave();

        Assert.IsTrue(RunUntilRecords(2));

        Assert.AreEqual(2, stats.Records.Count);
        Assert.AreEqual(1, stats.Records[0].Result.WaveIndex);
        Assert.AreEqual(2, stats.Records[1].Result.WaveIndex);
        Assert.IsTrue(stats.Records[1].HasPrevious);
        Assert.AreEqual(2, recordEvents);
    }

    [Test]
    public void 첫_웨이브_전의_초기_배치는_배치_변경으로_치지_않는다()
    {
        inventory.Initialize();
        battle.StartWave();

        RunUntilRecords(1);

        Assert.IsFalse(stats.Records[0].LayoutChanged);
    }

    [Test]
    public void 변경이_없으면_두_번째_기록에도_별표가_없다()
    {
        battle.StartWave();

        RunUntilRecords(2);

        Assert.IsFalse(stats.Records[0].LayoutChanged);
        Assert.IsFalse(stats.Records[1].LayoutChanged);
    }

    [Test]
    public void 클리어_이후_배치를_바꾸면_다음_기록에_별표가_붙고_처치_시간이_줄어든다()
    {
        battle.StartWave();
        RunUntilRecords(1);

        inventory.TryMove(2, new Vector2Int(2, 3), 0);
        RunUntilRecords(2);

        Assert.IsFalse(stats.Records[0].LayoutChanged);
        Assert.IsTrue(stats.Records[1].LayoutChanged);
        Assert.Less(stats.Records[1].ClearTimeDelta, 0f);
        Assert.Greater(stats.Records[1].Result.UnitCount, stats.Records[0].Result.UnitCount);
    }

    [Test]
    public void 변경_표시는_한_기록에만_붙고_다음_기록에서는_초기화된다()
    {
        battle.StartWave();
        RunUntilRecords(1);
        inventory.TryMove(2, new Vector2Int(2, 3), 0);
        RunUntilRecords(2);

        RunUntilRecords(3);

        Assert.IsTrue(stats.Records[1].LayoutChanged);
        Assert.IsFalse(stats.Records[2].LayoutChanged);
    }

    [Test]
    public void 보관_개수를_넘으면_오래된_기록부터_버린다()
    {
        battle.StartWave();

        //기록 수는 5개로 제한되므로 웨이브 번호 7이 클리어될 때까지 진행한다
        for (int i = 0; i < 50000 && !(battle.WaveIndex == 7 && battle.State == WaveStateType.NEXT); i++) battle.Tick(0.1f);

        Assert.AreEqual(5, stats.Records.Count);
        Assert.AreEqual(3, stats.Records[0].Result.WaveIndex);
        Assert.AreEqual(7, stats.Records[4].Result.WaveIndex);
    }

    [Test]
    public void 오버레이는_기본으로_보이고_토글하면_이벤트가_발행된다()
    {
        List<bool> events = new();
        stats.OnVisibilityChanged += events.Add;
        Assert.IsTrue(stats.OverlayVisible);

        stats.ToggleOverlay();
        Assert.IsFalse(stats.OverlayVisible);

        stats.ToggleOverlay();
        Assert.IsTrue(stats.OverlayVisible);
        CollectionAssert.AreEqual(new[] { false, true }, events);
    }

    [Test]
    public void 비활성화하면_기록하지_않는다()
    {
        TestLifecycle.Disable(stats);
        battle.StartWave();

        for (int i = 0; i < 2000 && battle.State == WaveStateType.ENGAGE; i++) battle.Tick(0.1f);

        Assert.AreEqual(0, stats.Records.Count);
        Assert.AreEqual(0, recordEvents);
    }
}
