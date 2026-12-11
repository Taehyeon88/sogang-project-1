using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//강화·판매 시스템 검증. 강화 성공·실패 모두 골드·재료를 소모하고 성공 때만 단계가 오르는지, 골드 부족이면 아무것도 바뀌지 않는지, 격자 재료 소모 시 재계산, 판매(골드 지급·확인 팝업),
//유물 판매(등급 판매가)·세대 없는 무기 판매 거부, 유물 분해(조각 지급·확인 팝업)·무기 분해 거부, 대상·재료가 다른 경로로 사라지면 칸 비움, 창 닫힘, GoldSystem.TrySpend, InventorySystem.Remove를 확인한다.
public class EnhanceSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly int[] costs = { 10, 20, 35, 50, 70, 95, 120, 150, 185 };
    private static readonly int[] commonPrices = { 15, 20, 25, 35, 50, 70, 100, 135, 180, 235 };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private GoldSystem gold;
    private FragmentSystem fragments;
    private EnhanceSystem enhance;
    private GenerationSO gen1;
    private GenerationSO gen2;
    private WeaponItemSO bow;
    private RelicItemSO relic;

    [SetUp]
    public void SetUp()
    {
        gen1 = TestSoFactory.WithEnhance(TestSoFactory.Generation(1, 1, 10, 100f, 2.11f, 1f), costs, 3.3f, commonPrices);
        gen2 = TestSoFactory.WithEnhance(TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f), costs, 3.3f, commonPrices);
        bow = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");
        relic = TestSoFactory.Relic(cell1);

        TestDataSystem.Make(created, rarityTable: TestSoFactory.RarityTable(),
            enhanceRule: TestSoFactory.EnhanceRule(9, 100f, 95f, 90f, 80f, 70f, 55f, 40f, 30f, 20f));

        inventory = Add<InventorySystem>("InventoryForEnhance");
        TestDataSystem.Start(inventory);
        gold = Add<GoldSystem>("GoldForEnhance");
        fragments = Add<FragmentSystem>("FragmentForEnhance");
        enhance = Add<EnhanceSystem>("EnhanceSystemTest");
        SerializedObject so = new(enhance);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("gold").objectReferenceValue = gold;
        so.FindProperty("fragments").objectReferenceValue = fragments;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(enhance);
    }

    [TearDown]
    public void TearDown()
    {
        TestLifecycle.Disable(enhance);
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        TestDataSystem.Clear();
    }

    private T Add<T>(string objectName) where T : Component
    {
        GameObject go = new(objectName);
        created.Add(go);
        return go.AddComponent<T>();
    }

    //획득해서(자동 배치) 방금 받은 개체를 돌려준다
    private ItemInstance Give(ItemDataSO data, GenerationSO generation = null, RarityType rarity = RarityType.COMMON)
    {
        inventory.Acquire(new List<ItemSpec> { new(data, generation, rarity) });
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

    private ConfirmPopupUI MakePopup()
    {
        ConfirmPopupUI popup = Add<ConfirmPopupUI>("ConfirmForEnhance");
        GameObject textObject = new("Message", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        created.Add(textObject);
        SerializedObject popupSo = new(popup);
        popupSo.FindProperty("messageText").objectReferenceValue = textObject.GetComponent<UnityEngine.UI.Text>();
        popupSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject so = new(enhance);
        so.FindProperty("popup").objectReferenceValue = popup;
        so.ApplyModifiedPropertiesWithoutUndo();
        return popup;
    }

    //골드·인벤토리
    [Test]
    public void 골드가_모자라면_쓰지_않고_있으면_쓰고_알린다()
    {
        int notified = -1;
        gold.OnGoldChanged += amount => notified = amount;
        gold.Add(30);

        Assert.IsFalse(gold.TrySpend(31));
        Assert.AreEqual(30, gold.Gold);
        Assert.IsTrue(gold.TrySpend(20));
        Assert.AreEqual(10, gold.Gold);
        Assert.AreEqual(10, notified);
    }

    [Test]
    public void 인벤토리에서_격자와_대기_개체를_뺄_수_있다()
    {
        ItemInstance onGrid = Give(bow, gen1);
        ItemInstance inTray = Give(bow, gen1);
        inventory.MoveToTray(inTray.Id);

        Assert.IsTrue(inventory.Remove(onGrid));
        Assert.IsTrue(inventory.Remove(inTray));

        Assert.IsFalse(inventory.Contains(onGrid));
        Assert.IsFalse(inventory.Contains(inTray));
        Assert.IsFalse(inventory.Remove(onGrid));
    }

    //강화
    [Test]
    public void 강화에_성공하면_단계가_오르고_골드와_재료가_소모된다()
    {
        ItemInstance target = Give(bow, gen1);
        ItemInstance material = Give(bow, gen1);
        gold.Add(100);
        bool? result = null;
        enhance.OnEnhanced += (_, success) => result = success;
        enhance.Open(target);
        enhance.SetMaterial(material);

        Assert.IsTrue(enhance.TryEnhance());

        Assert.AreEqual(1, target.EnhanceLevel);
        Assert.AreEqual(90, gold.Gold);
        Assert.IsFalse(inventory.Contains(material));
        Assert.IsNull(enhance.Material);
        Assert.AreSame(target, enhance.Target);
        Assert.AreEqual(true, result);
    }

    [Test]
    public void 강화에_실패해도_골드와_재료는_소모되고_단계는_그대로다()
    {
        ItemInstance target = Give(bow, gen1);
        target.SetEnhanceLevel(6);
        ItemInstance material = Give(bow, gen1);
        gold.Add(200);
        enhance.SetRandom(() => 0.99f);
        bool? result = null;
        enhance.OnEnhanced += (_, success) => result = success;
        enhance.Open(target);
        enhance.SetMaterial(material);

        Assert.IsTrue(enhance.TryEnhance());

        Assert.AreEqual(6, target.EnhanceLevel);
        Assert.AreEqual(80, gold.Gold);
        Assert.IsFalse(inventory.Contains(material));
        Assert.AreEqual(false, result);
    }

    [Test]
    public void 골드가_모자라면_강화하지_않고_아무것도_바뀌지_않는다()
    {
        ItemInstance target = Give(bow, gen1);
        ItemInstance material = Give(bow, gen1);
        gold.Add(9);
        enhance.Open(target);
        enhance.SetMaterial(material);

        Assert.AreEqual(EnhanceCheckType.NOT_ENOUGH_GOLD, enhance.Check);
        Assert.IsFalse(enhance.TryEnhance());

        Assert.AreEqual(0, target.EnhanceLevel);
        Assert.AreEqual(9, gold.Gold);
        Assert.IsTrue(inventory.Contains(material));
    }

    [Test]
    public void 다른_세대_재료로는_강화할_수_없다()
    {
        ItemInstance target = Give(bow, gen1);
        gold.Add(100);
        enhance.Open(target);
        enhance.SetMaterial(Give(bow, gen2));

        Assert.AreEqual(EnhanceCheckType.MATERIAL_MISMATCH, enhance.Check);
        Assert.IsFalse(enhance.TryEnhance());
    }

    [Test]
    public void 격자_재료를_소모하면_레이아웃을_다시_계산하고_성공하면_공격력에_반영된다()
    {
        ItemInstance target = Give(bow, gen1);
        ItemInstance material = Give(bow, gen1);
        gold.Add(100);
        int recalculated = 0;
        inventory.OnLayoutChanged += _ => recalculated++;
        enhance.Open(target);
        enhance.SetMaterial(material);

        enhance.TryEnhance();

        Assert.GreaterOrEqual(recalculated, 2);
        foreach (PlacedItem placed in inventory.Current.Grid.Items) Assert.AreNotSame(material, placed.Item);
        Assert.AreEqual(100f * 1.033f, ItemStatCalculator.GetWeaponAttack(target), 0.01f);
    }

    [Test]
    public void 대기_슬롯의_대상이_강화되면_대기_표시_갱신을_알린다()
    {
        ItemInstance target = Give(bow, gen1);
        inventory.MoveToTray(target.Id);
        ItemInstance material = Give(bow, gen1);
        gold.Add(100);
        enhance.Open(target);
        enhance.SetMaterial(material);
        int trayChanged = 0;
        inventory.OnTrayChanged += _ => trayChanged++;

        enhance.TryEnhance();

        Assert.AreEqual(1, target.EnhanceLevel);
        Assert.Greater(trayChanged, 0);
    }

    //칸 상태
    [Test]
    public void 대상을_재료_칸에_올리면_대상_칸이_비워진다()
    {
        ItemInstance target = Give(bow, gen1);
        enhance.Open(target);

        enhance.SetMaterial(target);

        Assert.IsNull(enhance.Target);
        Assert.AreSame(target, enhance.Material);
    }

    [Test]
    public void 대상이나_재료가_다른_경로로_사라지면_칸을_비운다()
    {
        ItemInstance target = Give(bow, gen1);
        ItemInstance material = Give(bow, gen1);
        inventory.MoveToTray(material.Id);
        enhance.Open(target);
        enhance.SetMaterial(material);

        inventory.Remove(target);
        inventory.Remove(material);

        Assert.IsNull(enhance.Target);
        Assert.IsNull(enhance.Material);
        Assert.IsTrue(enhance.IsOpen);
    }

    [Test]
    public void 인벤토리_창이_닫히면_강화_창도_닫힌다()
    {
        WindowSystem window = Add<WindowSystem>("WindowForEnhance");
        TestLifecycle.Disable(enhance);
        SerializedObject so = new(enhance);
        so.FindProperty("window").objectReferenceValue = window;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(enhance);
        window.OpenInventory();
        enhance.Open(Give(bow, gen1));

        window.CloseInventory();

        Assert.IsFalse(enhance.IsOpen);
        Assert.IsNull(enhance.Target);
    }

    //판매
    [Test]
    public void 판매하면_골드를_받고_아이템이_빠진다()
    {
        ItemInstance item = Give(bow, gen1);
        item.SetEnhanceLevel(2);
        int soldPrice = 0;
        enhance.OnSold += (_, price) => soldPrice = price;

        Assert.IsTrue(enhance.RequestSell(item));

        Assert.AreEqual(25, gold.Gold);
        Assert.AreEqual(25, soldPrice);
        Assert.IsFalse(inventory.Contains(item));
    }

    [Test]
    public void 확인_팝업이_있으면_확인해야_팔린다()
    {
        ConfirmPopupUI popup = MakePopup();
        ItemInstance item = Give(bow, gen1);

        enhance.RequestSell(item);
        Assert.IsTrue(popup.IsOpen);
        StringAssert.Contains("15G", popup.Message);
        Assert.AreEqual(0, gold.Gold);

        popup.Confirm();
        Assert.AreEqual(15, gold.Gold);
        Assert.IsFalse(inventory.Contains(item));
    }

    [Test]
    public void 유물은_등급_판매가로_팔리고_세대_없는_무기는_팔_수_없다()
    {
        ItemInstance relicItem = Give(relic);
        ItemInstance plainBow = Give(bow);

        Assert.IsFalse(enhance.RequestSell(plainBow));
        Assert.AreEqual(0, gold.Gold);

        Assert.IsTrue(enhance.RequestSell(relicItem));
        Assert.IsFalse(inventory.Contains(relicItem));
        Assert.AreEqual(30, gold.Gold);
    }

    [Test]
    public void 판매한_아이템이_강화_대상이면_대상_칸이_비워진다()
    {
        ItemInstance item = Give(bow, gen1);
        enhance.Open(item);

        enhance.RequestSell(item);

        Assert.IsNull(enhance.Target);
    }

    //분해
    [Test]
    public void 유물을_분해하면_조각을_받고_아이템이_빠지며_골드는_그대로다()
    {
        ItemInstance relicItem = Give(relic);
        int dismantled = 0;
        enhance.OnDismantled += (_, amount) => dismantled = amount;

        Assert.IsTrue(enhance.RequestDismantle(relicItem));

        Assert.AreEqual(10, fragments.Fragments);
        Assert.AreEqual(10, dismantled);
        Assert.AreEqual(0, gold.Gold);
        Assert.IsFalse(inventory.Contains(relicItem));
    }

    [Test]
    public void 무기는_분해할_수_없다()
    {
        ItemInstance item = Give(bow, gen1);

        Assert.IsFalse(enhance.RequestDismantle(item));

        Assert.AreEqual(0, fragments.Fragments);
        Assert.IsTrue(inventory.Contains(item));
    }

    [Test]
    public void 분해도_확인_팝업이_있으면_확인해야_분해된다()
    {
        ConfirmPopupUI popup = MakePopup();
        ItemInstance relicItem = Give(relic);

        enhance.RequestDismantle(relicItem);
        Assert.IsTrue(popup.IsOpen);
        StringAssert.Contains("10개", popup.Message);
        Assert.AreEqual(0, fragments.Fragments);

        popup.Confirm();
        Assert.AreEqual(10, fragments.Fragments);
        Assert.IsFalse(inventory.Contains(relicItem));
    }
}
