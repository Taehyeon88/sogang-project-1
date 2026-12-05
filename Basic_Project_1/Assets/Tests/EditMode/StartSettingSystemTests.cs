using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

//StartSettingSystem 검증. DataSystem의 시작 배치(아이템)가 InventorySystem에 적용되고, 잘못된 항목은 오류를 남기고 건너뛰는지 확인한다.
public class StartSettingSystemTests
{
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();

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

    private InventorySystem Make(StartingLayoutSO layout)
    {
        GameObject go = new("InventoryForStartSetting");
        created.Add(go);
        InventorySystem inventory = go.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, startingLayout: layout);
        return inventory;
    }

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
    }

    [Test]
    public void 시작_배치가_없으면_빈_격자로_초기화된다()
    {
        InventorySystem inventory = Make(null);

        TestDataSystem.Start(inventory);

        Assert.IsNotNull(inventory.Current);
        Assert.AreEqual(0, inventory.Current.Grid.Items.Count);
    }

    [Test]
    public void 시작_배치_아이템이_격자에_놓인다()
    {
        WeaponItemSO bow = Bow();
        InventorySystem inventory = Make(TestSoFactory.StartingLayout((bow, new Vector2Int(2, 2), 0)));

        TestDataSystem.Start(inventory);

        PlacedItem placed = inventory.Current.Grid.GetItemAt(new Vector2Int(3, 3));
        Assert.IsNotNull(placed);
        Assert.AreSame(bow, placed.Data);
        Assert.AreEqual(1, placed.InstanceId);
    }

    [Test]
    public void 잘못된_시작_배치는_건너뛰고_나머지는_정상_배치되며_ID는_이어진다()
    {
        WeaponItemSO bow = Bow();
        InventorySystem inventory = Make(TestSoFactory.StartingLayout(
            (bow, new Vector2Int(7, 7), 0),
            (bow, new Vector2Int(0, 0), 0)));

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("시작 배치 실패"));
        TestDataSystem.Start(inventory);

        Assert.AreEqual(1, inventory.Current.Grid.Items.Count);
        PlacedItem placed = inventory.Current.Grid.GetItemAt(new Vector2Int(0, 0));
        Assert.IsNotNull(placed);
        Assert.AreEqual(1, placed.InstanceId);
    }
}
