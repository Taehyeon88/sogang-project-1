using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F11·F16 LootSystem 검증. 웨이브 클리어 드랍 굴림(아이콘·회수 연출 후 Acquire·완료 알림), 드랍이 없을 때 바로 완료, 연속 미드랍 확률 상승과 초기화, 드랍 세대, 천장·직전 아이템 유지, 정리(Clear)와 아이콘 재사용을 확인한다.
public class LootSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private LootSystem loot;
    private int finishedCount;

    [SetUp]
    public void SetUp()
    {
        finishedCount = 0;
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");

        GameObject inventoryObject = new("InventoryForLoot");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout(new Vector2Int[0], (bow, new Vector2Int(3, 3), 0)));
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

        loot.Tick(0.3f);
        Assert.IsTrue(loot.IsCollecting);
        loot.Tick(0.3f);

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

        loot.Tick(1f);
        loot.DropWave(table, null, Vector3.zero);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(1, loot.MissCount);
    }

    [Test]
    public void 드랍된_무기에는_요청한_세대가_붙는다()
    {
        GenerationSO generation = Generation();
        loot.DropWave(Table(1f), generation, Vector3.zero);

        loot.Tick(1f);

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
        loot.Tick(1f);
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
    public void 정리된_드랍_아이콘은_다음_굴림에서_재사용되고_회수_상태가_새로_시작된다()
    {
        loot.DropWave(Table(1f), null, Vector3.zero);
        DropView first = loot.DropViews[0];
        loot.Clear();

        loot.DropWave(Table(1f), null, Vector3.zero);

        Assert.AreSame(first, loot.DropViews[0]);
        Assert.IsTrue(loot.DropViews[0].gameObject.activeSelf);
        Assert.IsTrue(loot.DropViews[0].IsCollecting);
    }
}
