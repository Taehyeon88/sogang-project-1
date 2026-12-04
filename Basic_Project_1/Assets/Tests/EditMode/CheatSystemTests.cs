using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//치트 CheatSystem 검증. 첫 호출에 지급 대상 전부 획득, 재호출은 지급 없음, 일부 보유 시 나머지만, 대기 슬롯 보유도 보유로 침, 버려진 아이템 재지급, 참조 없음 안전, 레이아웃 이벤트 한 번을 확인한다.
public class CheatSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private CheatSystem cheat;
    private List<WeaponItemSO> wanted;
    private readonly List<AcquireResult> results = new();

    [SetUp]
    public void SetUp()
    {
        results.Clear();

        GameObject inventoryObject = new("InventoryForCheat");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();
        inventory.OnItemAcquired += results.Add;

        wanted = new List<WeaponItemSO>();
        for (int i = 0; i < 7; i++) wanted.Add(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "치트" + i));

        GameObject cheatObject = new("CheatSystemTest");
        created.Add(cheatObject);
        cheat = cheatObject.AddComponent<CheatSystem>();
        SetCheat(inventory, wanted.ToArray());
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

    private void SetCheat(InventorySystem inventoryRef, params ItemDataSO[] items)
    {
        SerializedObject so = new(cheat);
        so.FindProperty("inventory").objectReferenceValue = inventoryRef;
        SerializedProperty list = so.FindProperty("items");
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static List<ItemDataSO> Fillers(int count)
    {
        List<ItemDataSO> fillers = new();
        for (int i = 0; i < count; i++) fillers.Add(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "채움" + i));
        return fillers;
    }

    private int Count(AcquireOutcomeType outcome)
    {
        int count = 0;
        foreach (AcquireResult result in results)
        {
            if (result.Outcome == outcome) count++;
        }
        return count;
    }

    [Test]
    public void 처음_호출하면_지급_대상_일곱_개가_모두_획득된다()
    {
        cheat.GiveMissingItems();

        Assert.AreEqual(7, results.Count);
        Assert.AreEqual(7, Count(AcquireOutcomeType.PLACED) + Count(AcquireOutcomeType.TRAY) + Count(AcquireOutcomeType.DISCARDED));
        Assert.AreEqual(7, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 모두_가진_상태에서_다시_호출하면_지급하지_않는다()
    {
        cheat.GiveMissingItems();
        results.Clear();

        cheat.GiveMissingItems();

        Assert.AreEqual(0, results.Count);
        Assert.AreEqual(7, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 일부를_이미_가지고_있으면_나머지만_지급한다()
    {
        inventory.Acquire(TestSoFactory.Specs(new ItemDataSO[] { wanted[1], wanted[4] }));
        results.Clear();

        cheat.GiveMissingItems();

        Assert.AreEqual(5, results.Count);
        foreach (AcquireResult result in results)
        {
            Assert.AreNotSame(wanted[1], result.Item);
            Assert.AreNotSame(wanted[4], result.Item);
        }
    }

    [Test]
    public void 대기_슬롯에_있는_아이템도_가진_것으로_센다()
    {
        inventory.Acquire(TestSoFactory.Specs(Fillers(64)));
        inventory.Acquire(TestSoFactory.Specs(new ItemDataSO[] { wanted[0] }));
        Assert.AreEqual(1, inventory.TrayCount);
        results.Clear();

        cheat.GiveMissingItems();

        Assert.AreEqual(6, results.Count);
        foreach (AcquireResult result in results) Assert.AreNotSame(wanted[0], result.Item);
    }

    [Test]
    public void 버려진_아이템은_다음_호출에서_다시_지급된다()
    {
        inventory.Acquire(TestSoFactory.Specs(Fillers(64 + 7)));
        Assert.AreEqual(7, inventory.TrayCount);
        results.Clear();

        cheat.GiveMissingItems();
        Assert.AreEqual(7, Count(AcquireOutcomeType.DISCARDED));
        results.Clear();

        cheat.GiveMissingItems();

        Assert.AreEqual(7, results.Count);
    }

    [Test]
    public void 한_번_호출에_레이아웃_이벤트는_최대_한_번이다()
    {
        int layoutRaised = 0;
        inventory.OnLayoutChanged += _ => layoutRaised++;

        cheat.GiveMissingItems();

        Assert.AreEqual(1, layoutRaised);
    }

    [Test]
    public void 인벤토리_참조가_없거나_지급_목록이_비어_있어도_오류_없이_아무_일도_없다()
    {
        SetCheat(null, wanted.ToArray());
        Assert.DoesNotThrow(() => cheat.GiveMissingItems());

        SetCheat(inventory);
        Assert.DoesNotThrow(() => cheat.GiveMissingItems());

        Assert.AreEqual(0, results.Count);
    }
}
