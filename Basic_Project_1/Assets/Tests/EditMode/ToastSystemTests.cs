using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F10a ToastSystem 검증. 획득 이벤트가 문구로 바뀌어 ToastUI에 전달되는지, 비활성화 후에는 전달되지 않는지 확인한다.
public class ToastSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private ToastUI toast;
    private ToastSystem system;

    [SetUp]
    public void SetUp()
    {
        GameObject inventoryObject = new("InventoryForToast");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject toastObject = new("ToastUIForTest", typeof(RectTransform));
        created.Add(toastObject);
        toast = toastObject.AddComponent<ToastUI>();

        GameObject systemObject = new("ToastSystemTest");
        created.Add(systemObject);
        system = systemObject.AddComponent<ToastSystem>();
        SerializedObject systemSo = new(system);
        systemSo.FindProperty("inventory").objectReferenceValue = inventory;
        systemSo.FindProperty("toastUI").objectReferenceValue = toast;
        systemSo.ApplyModifiedPropertiesWithoutUndo();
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

    private static ItemDataSO[] Bow()
    {
        return new ItemDataSO[] { TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활") };
    }

    [Test]
    public void 획득_이벤트가_토스트_문구로_전달된다()
    {
        TestLifecycle.Enable(system);

        inventory.Acquire(TestSoFactory.Specs(Bow()));

        Assert.AreEqual(1, toast.Count);
        Assert.AreEqual("+ 활 획득 (자동 배치)", toast.GetMessage(0));
    }

    [Test]
    public void 비활성화하면_더_이상_전달되지_않는다()
    {
        TestLifecycle.Enable(system);
        TestLifecycle.Disable(system);

        inventory.Acquire(TestSoFactory.Specs(Bow()));
        inventory.DiscardFromGrid(1);

        Assert.AreEqual(0, toast.Count);
    }

    [Test]
    public void 버림_이벤트가_토스트_문구로_전달된다()
    {
        TestLifecycle.Enable(system);
        inventory.Acquire(TestSoFactory.Specs(Bow()));
        toast.Tick(10f);

        inventory.DiscardFromGrid(1);

        Assert.AreEqual(1, toast.Count);
        Assert.AreEqual("활을 버렸습니다", toast.GetMessage(0));
    }
}
