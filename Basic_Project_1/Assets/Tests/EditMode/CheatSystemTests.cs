using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//치트 CheatSystem 검증. 한 번 호출에 서로 다른 유물 4개 획득(유물은 자동 배치 없이 창고로), 보유 중이어도 다시 지급, 목록이 적으면 있는 만큼, 중복·null 제외, 참조 없음 안전, 창고 이벤트 한 번을 확인한다.
public class CheatSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private CheatSystem cheat;
    private List<RelicItemSO> pool;
    private readonly List<AcquireResult> results = new();

    [SetUp]
    public void SetUp()
    {
        results.Clear();

        GameObject inventoryObject = new("InventoryForCheat");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created);
        TestDataSystem.Start(inventory);
        inventory.OnItemAcquired += results.Add;

        pool = new List<RelicItemSO>();
        for (int i = 0; i < 15; i++) pool.Add(TestSoFactory.Relic(cell1));

        GameObject cheatObject = new("CheatSystemTest");
        created.Add(cheatObject);
        cheat = cheatObject.AddComponent<CheatSystem>();
        SetCheat(inventory, pool.ToArray());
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

    private void SetCheat(InventorySystem inventoryRef, params RelicItemSO[] relics)
    {
        SerializedObject so = new(cheat);
        so.FindProperty("inventory").objectReferenceValue = inventoryRef;
        SerializedProperty list = so.FindProperty("relics");
        list.arraySize = relics.Length;
        for (int i = 0; i < relics.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = relics[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private HashSet<ItemDataSO> AcquiredData()
    {
        HashSet<ItemDataSO> data = new();
        foreach (AcquireResult result in results) data.Add(result.Item.Data);
        return data;
    }

    [Test]
    public void 한_번_호출하면_목록에_있는_서로_다른_유물_네_개가_창고에_들어온다()
    {
        cheat.GiveRandomRelics();

        Assert.AreEqual(4, results.Count);
        HashSet<ItemDataSO> data = AcquiredData();
        Assert.AreEqual(4, data.Count);
        foreach (ItemDataSO item in data) Assert.IsTrue(pool.Contains(item as RelicItemSO));
        Assert.AreEqual(4, inventory.TrayCount);
        Assert.AreEqual(0, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 이미_가진_유물이_있어도_호출할_때마다_네_개씩_지급한다()
    {
        cheat.GiveRandomRelics();
        cheat.GiveRandomRelics();
        cheat.GiveRandomRelics();

        Assert.AreEqual(12, results.Count);
        Assert.AreEqual(12, inventory.TrayCount);
    }

    [Test]
    public void 목록이_네_개보다_적으면_있는_만큼만_지급한다()
    {
        SetCheat(inventory, pool[0], pool[1]);

        cheat.GiveRandomRelics();

        Assert.AreEqual(2, results.Count);
        Assert.AreEqual(2, AcquiredData().Count);
    }

    [Test]
    public void 목록의_중복과_빈_칸은_한_번만_센다()
    {
        SetCheat(inventory, pool[0], null, pool[0], pool[1], null, pool[1]);

        cheat.GiveRandomRelics();

        Assert.AreEqual(2, results.Count);
        Assert.AreEqual(2, AcquiredData().Count);
    }

    [Test]
    public void 한_번_호출에_창고_이벤트는_한_번이고_레이아웃_이벤트는_없다()
    {
        int layoutRaised = 0;
        int trayRaised = 0;
        inventory.OnLayoutChanged += _ => layoutRaised++;
        inventory.OnTrayChanged += _ => trayRaised++;

        cheat.GiveRandomRelics();

        Assert.AreEqual(1, trayRaised);
        Assert.AreEqual(0, layoutRaised);
    }

    [Test]
    public void 인벤토리_참조가_없거나_유물_목록이_비어_있어도_오류_없이_아무_일도_없다()
    {
        SetCheat(null, pool.ToArray());
        Assert.DoesNotThrow(() => cheat.GiveRandomRelics());

        SetCheat(inventory);
        Assert.DoesNotThrow(() => cheat.GiveRandomRelics());

        Assert.AreEqual(0, results.Count);
    }
}
