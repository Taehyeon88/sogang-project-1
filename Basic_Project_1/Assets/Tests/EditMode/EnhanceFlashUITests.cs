using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 EnhanceFlashUI 검증. 강화 성공은 금색·실패는 빨강으로 즉시 번쩍이고(도는 빛 없음), 정해진 시간 뒤 꺼지며, 구독 해제 뒤에는 반응하지 않는지 확인한다.
public class EnhanceFlashUITests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly int[] costs = { 10, 20, 35, 50, 70, 95, 120, 150, 185 };
    private static readonly int[] commonPrices = { 15, 20, 25, 35, 50, 70, 100, 135, 180, 235 };

    private readonly List<GameObject> created = new();
    private readonly List<Object> createdObjects = new();
    private InventorySystem inventory;
    private GoldSystem gold;
    private EnhanceSystem enhance;
    private EnhanceFlashUI flash;
    private BorderGlowUI glow;
    private GenerationSO gen1;
    private WeaponItemSO bow;

    [SetUp]
    public void SetUp()
    {
        gen1 = TestSoFactory.WithEnhance(TestSoFactory.Generation(1, 1, 10, 100f, 2.11f, 1f), costs, 3.3f, commonPrices);
        bow = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");

        TestDataSystem.Make(created, rarityTable: TestSoFactory.RarityTable(),
            enhanceRule: TestSoFactory.EnhanceRule(9, 100f, 95f, 90f, 80f, 70f, 55f, 40f, 30f, 20f));

        inventory = Add<InventorySystem>("InventoryForEnhanceFlash");
        TestDataSystem.Start(inventory);
        gold = Add<GoldSystem>("GoldForEnhanceFlash");
        FragmentSystem fragments = Add<FragmentSystem>("FragmentForEnhanceFlash");
        enhance = Add<EnhanceSystem>("EnhanceForFlash");
        SerializedObject so = new(enhance);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("gold").objectReferenceValue = gold;
        so.FindProperty("fragments").objectReferenceValue = fragments;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(enhance);

        glow = TestBorderGlow.Template(created, createdObjects);
        flash = Add<EnhanceFlashUI>("EnhanceFlashUITest");
        SerializedObject flashSo = new(flash);
        flashSo.FindProperty("enhance").objectReferenceValue = enhance;
        flashSo.FindProperty("targetGlow").objectReferenceValue = glow;
        flashSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(flash);
    }

    [TearDown]
    public void TearDown()
    {
        TestLifecycle.Disable(enhance);
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        foreach (Object obj in createdObjects)
        {
            if (obj != null) Object.DestroyImmediate(obj);
        }
        created.Clear();
        createdObjects.Clear();
        TestDataSystem.Clear();
    }

    private T Add<T>(string objectName) where T : Component
    {
        GameObject go = new(objectName);
        created.Add(go);
        return go.AddComponent<T>();
    }

    private ItemInstance Give()
    {
        inventory.Acquire(new List<ItemSpec> { new(bow, gen1, RarityType.COMMON) });
        ItemInstance newest = null;
        foreach (PlacedItem placed in inventory.Current.Grid.Items)
        {
            if (newest == null || placed.Item.Id > newest.Id) newest = placed.Item;
        }
        foreach (ItemInstance item in inventory.TrayItems)
        {
            if (item != null && (newest == null || item.Id > newest.Id)) newest = item;
        }
        return newest;
    }

    private void RunEnhance(int level, float random)
    {
        ItemInstance target = Give();
        target.SetEnhanceLevel(level);
        ItemInstance material = Give();
        gold.Add(500);
        enhance.SetRandom(() => random);
        enhance.Open(target);
        enhance.SetMaterial(material);
        Assert.IsTrue(enhance.TryEnhance());
    }

    private static Color Read(EnhanceFlashUI ui, string field)
    {
        return new SerializedObject(ui).FindProperty(field).colorValue;
    }

    [Test]
    public void 강화_성공이면_성공_색으로_즉시_번쩍이고_도는_빛은_없다()
    {
        RunEnhance(0, 0f);

        Assert.IsTrue(glow.gameObject.activeSelf);
        Assert.IsTrue(glow.IsFlashing);
        Assert.IsFalse(glow.IsTravelling);
        Assert.AreEqual(Read(flash, "successColor"), glow.GlowColor);
        Assert.Greater(glow.MaterialInstance.GetFloat("_Shimmer"), 0f);
    }

    [Test]
    public void 강화_실패이면_실패_색으로_번쩍인다()
    {
        RunEnhance(6, 0.99f);

        Assert.IsTrue(glow.IsFlashing);
        Assert.AreEqual(Read(flash, "failColor"), glow.GlowColor);
        Assert.AreEqual(0f, glow.MaterialInstance.GetFloat("_Shimmer"), 0.0001f);
    }

    [Test]
    public void 번쩍임은_정해진_시간이_지나면_꺼진다()
    {
        RunEnhance(6, 0.99f);

        glow.Tick(0.3f);
        Assert.IsTrue(glow.IsFlashing);

        glow.Tick(0.2f);
        Assert.IsFalse(glow.IsFlashing);
        Assert.IsFalse(glow.gameObject.activeSelf);
    }

    [Test]
    public void 비활성화하면_구독이_해제되어_번쩍이지_않는다()
    {
        TestLifecycle.Disable(flash);

        RunEnhance(0, 0f);

        Assert.IsFalse(glow.gameObject.activeSelf);
    }
}
