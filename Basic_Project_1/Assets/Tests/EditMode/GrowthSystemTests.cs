using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//GrowthSystem 경험치 지급 검증. 부대원이 있는 격자 무기에만 경험치를 주고 다시 계산을 요청하는지, 대기 슬롯 무기는 제외하는지, 레벨 상한에서 남은 경험치를 버리는지 확인한다.
public class GrowthSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private GrowthSystem growth;

    [SetUp]
    public void SetUp()
    {
        GameObject inventoryObject = new("InventoryForGrowth");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created);
        TestDataSystem.Start(inventory);

        GameObject growthObject = new("GrowthSystemTest");
        created.Add(growthObject);
        growth = growthObject.AddComponent<GrowthSystem>();
        SerializedObject growthSo = new(growth);
        growthSo.FindProperty("inventory").objectReferenceValue = inventory;
        growthSo.ApplyModifiedPropertiesWithoutUndo();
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

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
    }

    private static WeaponItemSO Cell()
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
    }

    private static GenerationSO Gen(int cap = 10)
    {
        return TestSoFactory.Generation(1, 1, cap, 100f, 2.11f, 1f, 10, 13, 15, 18, 20, 23, 25, 28, 30);
    }

    [Test]
    public void GrantExp는_격자의_부대원_있는_무기에_경험치를_주고_레이아웃_이벤트를_낸다()
    {
        inventory.Acquire(new List<ItemSpec> { new(Bow(), Gen()) });
        ItemInstance item = System.Linq.Enumerable.First(inventory.Current.Grid.Items).Item;
        int layoutRaised = 0;
        inventory.OnLayoutChanged += _ => layoutRaised++;

        growth.GrantExp(15);

        Assert.AreEqual(2, item.Level);
        Assert.AreEqual(5, item.Exp);
        Assert.AreEqual(1, layoutRaised);
    }

    [Test]
    public void GrantExp는_대기_슬롯의_무기에는_주지_않는다()
    {
        List<ItemDataSO> fillers = new();
        for (int i = 0; i < 64; i++) fillers.Add(Cell());
        inventory.Acquire(TestSoFactory.Specs(fillers));
        inventory.Acquire(new List<ItemSpec> { new(Cell(), Gen()) });
        ItemInstance trayItem = inventory.TrayItems[0];

        growth.GrantExp(100);

        Assert.AreEqual(1, trayItem.Level);
        Assert.AreEqual(0, trayItem.Exp);
    }

    [Test]
    public void GrantExp는_레벨_상한에서_남은_경험치를_버린다()
    {
        inventory.Acquire(new List<ItemSpec> { new(Bow(), Gen(3)) });
        ItemInstance item = System.Linq.Enumerable.First(inventory.Current.Grid.Items).Item;

        growth.GrantExp(1000);

        Assert.AreEqual(3, item.Level);
        Assert.AreEqual(0, item.Exp);
    }

    [Test]
    public void 바뀐_무기가_없으면_레이아웃_이벤트를_내지_않는다()
    {
        inventory.Acquire(new List<ItemSpec> { new(Bow()) });
        int layoutRaised = 0;
        inventory.OnLayoutChanged += _ => layoutRaised++;

        growth.GrantExp(15);

        Assert.AreEqual(0, layoutRaised);
    }
}
