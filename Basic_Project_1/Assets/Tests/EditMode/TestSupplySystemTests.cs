using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F10a TestSupplySystem(임시) 검증. 풀을 순환하며 지급하는지, 풀이 비었거나 개수가 0 이하일 때 아무 일도 없는지 확인한다.
public class TestSupplySystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private TestSupplySystem supply;

    [SetUp]
    public void SetUp()
    {
        GameObject inventoryObject = new("InventoryForSupply");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject supplyObject = new("TestSupplyForTest");
        created.Add(supplyObject);
        supply = supplyObject.AddComponent<TestSupplySystem>();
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

    private void SetUp(params ItemDataSO[] pool)
    {
        SerializedObject so = new(supply);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        SerializedProperty list = so.FindProperty("pool");
        list.arraySize = pool.Length;
        for (int i = 0; i < pool.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pool[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static WeaponItemSO Item()
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
    }

    [Test]
    public void 풀을_순환하며_지급한다()
    {
        WeaponItemSO a = Item();
        WeaponItemSO b = Item();
        SetUp(a, b);

        supply.Supply(3);

        Assert.AreSame(a, inventory.Current.Grid.GetItemAt(new Vector2Int(0, 0)).Data);
        Assert.AreSame(b, inventory.Current.Grid.GetItemAt(new Vector2Int(1, 0)).Data);
        Assert.AreSame(a, inventory.Current.Grid.GetItemAt(new Vector2Int(2, 0)).Data);
    }

    [Test]
    public void 풀이_비어_있으면_아무_일도_없다()
    {
        SetUp();

        Assert.DoesNotThrow(() => supply.Supply(3));
        Assert.AreEqual(0, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 개수가_0_이하면_무시한다()
    {
        SetUp(Item());

        supply.Supply(0);
        supply.Supply(-2);

        Assert.AreEqual(0, inventory.Current.Grid.Items.Count);
    }
}
