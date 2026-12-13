using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F11·F16 LootSystem 검증. 웨이브 클리어 드랍 굴림(표시 시간 동안 아이콘 → 획득·회수 시작 알림 → 회수 시간 후 완료 알림), 드랍이 없을 때 바로 완료, 연속 미드랍 확률 상승과 초기화, 드랍 세대, 천장·직전 아이템 유지, 정리(Clear)와 아이콘 재사용을 확인한다.
public class LootSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private LootSystem loot;
    private int finishedCount;
    private readonly List<IReadOnlyList<CollectFlight>> startedFlights = new();

    [SetUp]
    public void SetUp()
    {
        finishedCount = 0;
        startedFlights.Clear();
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");

        GameObject inventoryObject = new("InventoryForLoot");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout((bow, new Vector2Int(3, 3), 0)));
        TestDataSystem.Start(inventory);

        GameObject squadObject = new("SquadForLoot");
        created.Add(squadObject);
        SquadSystem squad = squadObject.AddComponent<SquadSystem>();
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = TestCreators.Unit(created);
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        squad.Apply(inventory.Current);

        GameObject lootObject = new("LootForTest");
        created.Add(lootObject);
        loot = lootObject.AddComponent<LootSystem>();
        SerializedObject lootSo = new(loot);
        lootSo.FindProperty("inventory").objectReferenceValue = inventory;
        lootSo.FindProperty("squad").objectReferenceValue = squad;
        lootSo.FindProperty("dropCreator").objectReferenceValue = TestCreators.Drop(created);
        lootSo.ApplyModifiedPropertiesWithoutUndo();
        loot.SetRandom(() => 0f);
        loot.OnCollectFinished += () => finishedCount++;
        loot.OnCollectStarted += flights => startedFlights.Add(flights);
    }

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

    //항상 무기(일반)만 나오는 드랍 테이블
    private static DropTableSO Table(float chance, float increase = 0f, int rolls = 1)
    {
        WeaponItemSO drop = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "드랍무기");
        return TestSoFactory.DropTable(chance, increase, rolls, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f }, drop);
    }

    private static GenerationSO Generation()
    {
        return ScriptableObject.CreateInstance<GenerationSO>();
    }

    private static float ShowDuration => DataSystem.Instance.Balance.DropShowDuration;
    private static float CollectDuration => DataSystem.Instance.Balance.CollectDuration;

    //표시 시간과 회수 시간을 모두 흘려 보낸다
    private void FinishAll()
    {
        loot.Tick(ShowDuration + 0.01f);
        loot.Tick(CollectDuration + 0.01f);
    }

    [Test]
    public void 드랍이_나오면_그_자리에_아이콘이_생기고_회수가_시작된다()
    {
        loot.DropWave(Table(1f), null, new Vector3(5f, 0f, 0f));

        Assert.AreEqual(1, loot.PendingCount);
        Assert.AreEqual(1, loot.DropViews.Count);
        Assert.IsNotNull(loot.DropViews[0].Item);
        Assert.IsTrue(loot.IsCollecting);
        Assert.AreEqual(0, finishedCount);
    }

    [Test]
    public void 회수가_끝나면_획득하고_완료를_한_번_알린다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f), null, Vector3.zero);

        loot.Tick(ShowDuration + 0.01f);
        Assert.IsTrue(loot.IsCollecting);
        loot.Tick(CollectDuration + 0.01f);

        Assert.IsFalse(loot.IsCollecting);
        Assert.AreEqual(1, finishedCount);
        Assert.AreEqual(before + 1, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.DropViews.Count);
    }

    [Test]
    public void 테이블_굴림이_2개면_2개를_드랍한다()
    {
        loot.DropWave(Table(1f, rolls: 2), null, Vector3.zero);

        Assert.AreEqual(2, loot.PendingCount);
    }

    [Test]
    public void 드랍이_안_나오면_바로_완료를_알린다()
    {
        loot.DropWave(Table(0f), null, Vector3.zero);

        Assert.AreEqual(0, loot.PendingCount);
        Assert.IsFalse(loot.IsCollecting);
        Assert.AreEqual(1, finishedCount);
    }

    [Test]
    public void 스테이지_확률_보너스를_넘기면_기본_확률이_0인_테이블에서도_드랍된다()
    {
        loot.DropWave(Table(0f), null, Vector3.zero, 1f);

        Assert.AreEqual(1, loot.PendingCount);
        Assert.IsTrue(loot.IsCollecting);
    }

    [Test]
    public void 드랍_테이블이_없으면_굴리지_않고_바로_완료를_알린다()
    {
        loot.DropWave(null, null, Vector3.zero);

        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.MissCount);
        Assert.AreEqual(1, finishedCount);
    }

    [Test]
    public void 드랍이_안_나올_때마다_확률이_오르고_드랍되면_기본_확률로_돌아간다()
    {
        DropTableSO table = Table(0.5f, 0.25f);
        loot.SetRandom(() => 0.6f);

        loot.DropWave(table, null, Vector3.zero);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(1, loot.MissCount);

        loot.DropWave(table, null, Vector3.zero);
        Assert.AreEqual(1, loot.PendingCount);
        Assert.AreEqual(0, loot.MissCount);

        FinishAll();
        loot.DropWave(table, null, Vector3.zero);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(1, loot.MissCount);
    }

    [Test]
    public void 드랍된_무기에는_요청한_세대가_붙는다()
    {
        GenerationSO generation = Generation();
        loot.DropWave(Table(1f), generation, Vector3.zero);

        FinishAll();

        PlacedItem dropped = null;
        foreach (PlacedItem item in inventory.Current.Grid.Items)
        {
            if (item.Data.DisplayName == "드랍무기") dropped = item;
        }
        Assert.IsNotNull(dropped);
        Assert.AreSame(generation, dropped.Item.Generation);
    }

    [Test]
    public void 천장_카운터와_직전_아이템은_다음_굴림으로_이어진다()
    {
        loot.DropWave(Table(1f), null, Vector3.zero);
        FinishAll();
        loot.DropWave(Table(1f), null, Vector3.zero);

        Assert.AreEqual(2, loot.PityCounter);
        Assert.IsNotNull(loot.PreviousItem);
    }

    [Test]
    public void 정리하면_획득_없이_사라지고_완료는_알리지_않는다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f), null, Vector3.zero);

        loot.Clear();
        loot.Tick(1f);

        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.DropViews.Count);
        Assert.IsFalse(loot.IsCollecting);
        Assert.AreEqual(0, finishedCount);
        Assert.AreEqual(before, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 정리된_드랍_아이콘은_다음_굴림에서_재사용되고_표시가_새로_시작된다()
    {
        loot.DropWave(Table(1f), null, Vector3.zero);
        DropView first = loot.DropViews[0];
        loot.Clear();

        loot.DropWave(Table(1f), null, Vector3.zero);

        Assert.AreSame(first, loot.DropViews[0]);
        Assert.IsTrue(loot.DropViews[0].gameObject.activeSelf);
        Assert.IsFalse(loot.DropViews[0].IsCollecting);
        Assert.IsTrue(loot.IsCollecting);
    }

    //표시 → 획득·회수 시작 → 완료
    [Test]
    public void 표시_시간이_끝나기_전에는_획득하지_않고_아이콘이_그_자리에_남는다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f), null, new Vector3(5f, 0f, 0f));

        loot.Tick(ShowDuration - 0.1f);

        Assert.AreEqual(before, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(1, loot.PendingCount);
        Assert.AreEqual(1, loot.DropViews.Count);
        Assert.AreEqual(new Vector3(5f, 0f, 0f), loot.DropViews[0].transform.position);
        Assert.AreEqual(0, startedFlights.Count);
        Assert.AreEqual(0, finishedCount);
    }

    [Test]
    public void 표시_시간이_끝나면_한_번_획득하고_아이템마다_회수_연출을_알린다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f, rolls: 2), null, new Vector3(5f, 0f, 0f));

        loot.Tick(ShowDuration + 0.01f);
        loot.Tick(0.01f);

        Assert.AreEqual(before + 2, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(1, startedFlights.Count);
        Assert.AreEqual(2, startedFlights[0].Count);
        foreach (CollectFlight flight in startedFlights[0])
        {
            Assert.AreEqual(AcquireOutcomeType.PLACED, flight.Result.Outcome);
            Assert.GreaterOrEqual(flight.WorldStart.x, 5f);
        }
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.DropViews.Count);
        Assert.IsTrue(loot.IsCollecting);
        Assert.AreEqual(0, finishedCount);
    }

    [Test]
    public void 회수_시간이_더_지나야_완료를_알린다()
    {
        loot.DropWave(Table(1f), null, Vector3.zero);
        loot.Tick(ShowDuration + 0.01f);

        loot.Tick(CollectDuration - 0.1f);
        Assert.AreEqual(0, finishedCount);
        Assert.IsTrue(loot.IsCollecting);

        loot.Tick(0.2f);
        Assert.AreEqual(1, finishedCount);
        Assert.IsFalse(loot.IsCollecting);
        Assert.AreEqual(1, startedFlights.Count);
    }

    [Test]
    public void 드랍이_없으면_회수_연출_없이_바로_완료를_알린다()
    {
        loot.DropWave(Table(0f), null, Vector3.zero);

        Assert.AreEqual(1, finishedCount);
        Assert.AreEqual(0, startedFlights.Count);
    }

    [Test]
    public void 표시_중에_정리하면_아무것도_획득하지_않고_회수_연출도_없다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f), null, Vector3.zero);
        loot.Tick(ShowDuration - 0.1f);

        loot.Clear();
        loot.Tick(100f);

        Assert.AreEqual(before, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(0, startedFlights.Count);
        Assert.AreEqual(0, finishedCount);
    }

    [Test]
    public void 회수_연출_중에_정리해도_이미_획득한_아이템은_남고_완료는_알리지_않는다()
    {
        int before = inventory.Current.Grid.Items.Count;
        loot.DropWave(Table(1f), null, Vector3.zero);
        loot.Tick(ShowDuration + 0.01f);

        loot.Clear();
        loot.Tick(100f);

        Assert.AreEqual(before + 1, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(0, finishedCount);
        Assert.IsFalse(loot.IsCollecting);
    }
}
