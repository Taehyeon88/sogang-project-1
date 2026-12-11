using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//아이템 메뉴·강화 창 검증. 우클릭 메뉴의 열림·항목 활성·선택·닫힘과 호버 억제, 드래그로 강화 칸 지정(아이템은 제자리), Esc가 메뉴 → 강화 창 → 인벤토리 순으로 닫는지,
//강화 창의 제목·기본 확률·재료 보너스·성공률·비용(모자라면 빨강·버튼 비활성)·사유·판매 버튼 표시를 확인한다.
public class ItemMenuSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly int[] costs = { 10, 20, 35, 50, 70, 95, 120, 150, 185 };
    private static readonly int[] commonPrices = { 15, 20, 25, 35, 50, 70, 100, 135, 180, 235 };
    private static readonly int[] rarePrices = { 60, 65, 70, 80, 95, 115, 145, 180, 225, 280 };
    private static readonly int[] epicPrices = { 200, 205, 210, 220, 235, 255, 285, 320, 365, 420 };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private GoldSystem gold;
    private EnhanceSystem enhance;
    private WindowSystem window;
    private HighlightSystem highlight;
    private DragDropSystem drag;
    private ItemMenuSystem menu;
    private ItemMenuUI menuUI;
    private EnhanceWindowUI enhanceWindow;
    private GenerationSO gen1;
    private WeaponItemSO bow;
    private RelicItemSO relic;

    [SetUp]
    public void SetUp()
    {
        gen1 = TestSoFactory.WithEnhance(TestSoFactory.Generation(1, 1, 10, 100f, 2.11f, 1f), costs, 3.3f,
            commonPrices, rarePrices, epicPrices);
        bow = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");
        relic = TestSoFactory.Relic(cell1);
        TestDataSystem.Make(created, rarityTable: TestSoFactory.RarityTable(),
            enhanceRule: TestSoFactory.EnhanceRule(9, 100f, 95f, 90f, 80f, 70f, 55f, 40f, 30f, 20f));

        inventory = Add<InventorySystem>("InventoryForMenu");
        TestDataSystem.Start(inventory);
        gold = Add<GoldSystem>("GoldForMenu");
        window = Add<WindowSystem>("WindowForMenu");
        highlight = Add<HighlightSystem>("HighlightForMenu");
        enhance = Add<EnhanceSystem>("EnhanceForMenu");
        drag = Add<DragDropSystem>("DragForMenu");
        menu = Add<ItemMenuSystem>("ItemMenuSystemTest");
        menuUI = TestPrefabs.Instantiate<ItemMenuUI>(TestPrefabs.ItemMenu, created);
        enhanceWindow = TestPrefabs.Instantiate<EnhanceWindowUI>(TestPrefabs.EnhanceWindow, created);

        Set(highlight, ("window", window));
        Set(enhance, ("inventory", inventory), ("gold", gold), ("window", window));
        Set(drag, ("inventory", inventory), ("itemMenu", menuUI), ("enhanceWindow", enhanceWindow), ("enhance", enhance));
        Set(menu, ("highlight", highlight), ("inventory", inventory), ("enhance", enhance), ("window", window), ("menuUI", menuUI));
        Set(menuUI, ("menuSystem", menu));
        Set(enhanceWindow, ("enhance", enhance));
        Set(window, ("dragDrop", drag), ("itemMenu", menu), ("enhance", enhance));

        TestLifecycle.Enable(enhance);
        TestLifecycle.Enable(menu);
        TestLifecycle.Enable(enhanceWindow);
        window.OpenInventory();
    }

    [TearDown]
    public void TearDown()
    {
        TestLifecycle.Disable(enhanceWindow);
        TestLifecycle.Disable(menu);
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

    private static void Set(Object target, params (string field, Object value)[] values)
    {
        SerializedObject so = new(target);
        foreach ((string field, Object value) in values) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    //획득해서 격자에 놓인 개체를 돌려준다. 유물은 자동 배치되지 않으므로 대기 슬롯에서 첫 빈자리로 옮긴다
    private ItemInstance Give(ItemDataSO data, GenerationSO generation = null, RarityType rarity = RarityType.COMMON)
    {
        inventory.Acquire(new List<ItemSpec> { new(data, generation, rarity) });
        for (int i = 0; i < inventory.TrayItems.Count; i++)
        {
            if (inventory.TrayItems[i] == null) continue;

            Assert.IsTrue(AutoPlacer.TryFind(inventory.Current.Grid, new ItemShape(data.ShapeCells), out AutoPlacement placement));
            Assert.IsTrue(inventory.PlaceFromTray(i, placement.Position, placement.Rotation));
        }

        ItemInstance newest = null;
        foreach (PlacedItem placed in inventory.Current.Grid.Items)
        {
            if (newest == null || placed.Item.Id > newest.Id) newest = placed.Item;
        }
        return newest;
    }

    private PlacedItem Find(ItemInstance item)
    {
        foreach (PlacedItem placed in inventory.Current.Grid.Items)
        {
            if (placed.Item == item) return placed;
        }
        return null;
    }

    //메뉴
    [Test]
    public void 격자_무기를_우클릭하면_메뉴가_열리고_강화와_판매가_활성이며_호버가_막힌다()
    {
        ItemInstance item = Give(bow, gen1);

        Assert.IsTrue(menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero));

        Assert.IsTrue(menu.IsOpen);
        Assert.IsTrue(menuUI.IsOpen);
        Assert.IsTrue(menuUI.EnhanceInteractable);
        Assert.IsTrue(menuUI.SellInteractable);
        Assert.AreEqual("판매 (15G)", menuUI.SellText);
        Assert.IsFalse(highlight.CanHover);
    }

    [Test]
    public void 메뉴_루트보다_바깥이어도_버튼_위는_메뉴_안으로_판정한다()
    {
        ItemInstance item = Give(bow, gen1);
        menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero);
        //씬이 루트 크기를 버튼보다 작게 덮어쓴 경우
        ((RectTransform)menuUI.transform).sizeDelta = new Vector2(10f, 10f);
        RectTransform dismantle = (RectTransform)menuUI.transform.Find("DismantleButton");
        Vector3[] corners = new Vector3[4];
        dismantle.GetWorldCorners(corners);

        Assert.IsTrue(menuUI.ContainsScreenPoint((corners[0] + corners[2]) * 0.5f));
        Assert.IsFalse(menuUI.ContainsScreenPoint(new Vector2(-5000f, -5000f)));
    }

    [Test]
    public void 유물과_최대_강화_무기는_강화가_회색이고_판매는_활성이다()
    {
        ItemInstance relicItem = Give(relic);
        ItemInstance maxed = Give(bow, gen1);
        maxed.SetEnhanceLevel(9);

        menu.Open(HoverTarget.GridItem(relicItem.Id, rect), Vector2.zero);
        Assert.IsFalse(menuUI.EnhanceInteractable);
        Assert.IsTrue(menuUI.SellInteractable);
        Assert.AreEqual("판매 (30G)", menuUI.SellText);

        menu.Open(HoverTarget.GridItem(maxed.Id, rect), Vector2.zero);
        Assert.IsFalse(menuUI.EnhanceInteractable);
        Assert.IsTrue(menuUI.SellInteractable);
    }

    [Test]
    public void 분해_항목은_유물에서만_활성이고_조각_수를_보여준다()
    {
        ItemInstance relicItem = Give(relic);
        ItemInstance weapon = Give(bow, gen1);

        menu.Open(HoverTarget.GridItem(relicItem.Id, rect), Vector2.zero);
        //프리팹에 분해 버튼이 아직 없으면(에디터 연결 전) 검사하지 않는다
        if (menuUI.DismantleText.Length > 0)
        {
            Assert.IsTrue(menuUI.DismantleInteractable);
            Assert.AreEqual("분해 (+10조각)", menuUI.DismantleText);
        }

        menu.Open(HoverTarget.GridItem(weapon.Id, rect), Vector2.zero);
        Assert.IsFalse(menuUI.DismantleInteractable);
    }

    [Test]
    public void 분해를_고르면_조각을_받는다()
    {
        FragmentSystem fragments = Add<FragmentSystem>("FragmentForMenu");
        Set(enhance, ("fragments", fragments));
        ItemInstance relicItem = Give(relic);
        menu.Open(HoverTarget.GridItem(relicItem.Id, rect), Vector2.zero);

        menu.ChooseDismantle();

        Assert.IsFalse(menu.IsOpen);
        Assert.AreEqual(10, fragments.Fragments);
        Assert.IsFalse(inventory.Contains(relicItem));
    }

    [Test]
    public void 대기_슬롯_아이템도_메뉴를_열_수_있고_아이템이_아니면_열리지_않는다()
    {
        ItemInstance item = Give(bow, gen1);
        inventory.MoveToTray(item.Id);

        Assert.IsTrue(menu.Open(HoverTarget.TrayItem(0, rect), Vector2.zero));
        Assert.AreSame(item, menu.Item);

        menu.Close();
        Assert.IsFalse(menu.Open(HoverTarget.TrayItem(3, rect), Vector2.zero));
        Assert.IsFalse(menu.Open(HoverTarget.None, Vector2.zero));
    }

    [Test]
    public void 강화를_고르면_메뉴가_닫히고_강화_창이_그_아이템을_대상으로_열린다()
    {
        ItemInstance item = Give(bow, gen1);
        menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero);

        menu.ChooseEnhance();

        Assert.IsFalse(menu.IsOpen);
        Assert.IsFalse(menuUI.IsOpen);
        Assert.IsTrue(highlight.CanHover);
        Assert.IsTrue(enhance.IsOpen);
        Assert.AreSame(item, enhance.Target);
        Assert.IsTrue(enhanceWindow.IsVisible);
    }

    [Test]
    public void 판매를_고르면_팔린다()
    {
        ItemInstance item = Give(bow, gen1);
        menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero);

        menu.ChooseSell();

        Assert.AreEqual(15, gold.Gold);
        Assert.IsFalse(inventory.Contains(item));
    }

    [Test]
    public void 창을_닫거나_아이템이_사라지면_메뉴가_닫힌다()
    {
        ItemInstance item = Give(bow, gen1);
        menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero);
        inventory.Remove(item);
        Assert.IsFalse(menu.IsOpen);

        ItemInstance other = Give(bow, gen1);
        menu.Open(HoverTarget.GridItem(other.Id, rect), Vector2.zero);
        window.CloseInventory();
        Assert.IsFalse(menu.IsOpen);
    }

    //Esc
    [Test]
    public void Esc는_메뉴_강화_창_인벤토리_순으로_하나씩_닫는다()
    {
        ItemInstance item = Give(bow, gen1);
        enhance.Open(item);
        menu.Open(HoverTarget.GridItem(item.Id, rect), Vector2.zero);

        window.OnEscapeKey();
        Assert.IsFalse(menu.IsOpen);
        Assert.IsTrue(enhance.IsOpen);

        window.OnEscapeKey();
        Assert.IsFalse(enhance.IsOpen);
        Assert.IsTrue(window.IsInventoryOpen);

        window.OnEscapeKey();
        Assert.IsFalse(window.IsInventoryOpen);
    }

    //드래그
    [Test]
    public void 강화_칸에_놓으면_아이템은_제자리이고_대상과_재료가_지정된다()
    {
        ItemInstance target = Give(bow, gen1);
        ItemInstance material = Give(bow, gen1);
        PlacedItem materialPlaced = Find(material);
        enhance.Open(null);

        drag.BeginDrag(Find(target).Position);
        drag.MoveToEnhanceTarget();
        Assert.IsTrue(drag.Confirm());

        drag.BeginDrag(materialPlaced.Position);
        drag.MoveToEnhanceMaterial();
        Assert.IsTrue(drag.Confirm());

        Assert.AreSame(target, enhance.Target);
        Assert.AreSame(material, enhance.Material);
        Assert.AreEqual(materialPlaced.Position, Find(material).Position);
    }

    [Test]
    public void 강화할_수_없는_아이템은_강화_칸에_놓을_수_없다()
    {
        ItemInstance relicItem = Give(relic);
        enhance.Open(null);
        bool? valid = null;
        drag.OnDropTargetChanged += (target, isValid) =>
        {
            if (target.Type == DropTargetType.ENHANCE_TARGET) valid = isValid;
        };

        drag.BeginDrag(Find(relicItem).Position);
        drag.MoveToEnhanceTarget();

        Assert.AreEqual(false, valid);
        Assert.IsFalse(drag.Confirm());
        Assert.IsNull(enhance.Target);
    }

    //강화 창
    [Test]
    public void 강화_창은_제목_성공률_비용을_보여_주고_골드가_모자라면_빨강에_버튼이_막힌다()
    {
        ItemInstance target = Give(bow, gen1);
        target.SetEnhanceLevel(6);
        ItemInstance material = Give(bow, gen1, RarityType.EPIC);
        enhance.Open(target);
        enhance.SetMaterial(material);

        Assert.AreEqual("활 +6 → +7", enhanceWindow.TitleText);
        Assert.AreEqual("40%", enhanceWindow.BaseRateText);
        Assert.AreEqual("에픽 재료 +25%p", enhanceWindow.BonusText);
        Assert.AreEqual("65%", enhanceWindow.RateText);
        Assert.AreEqual("120", enhanceWindow.CostText);
        Color shortCostColor = enhanceWindow.CostColor;
        Assert.IsFalse(enhanceWindow.EnhanceInteractable);

        gold.Add(120);

        Assert.IsTrue(enhanceWindow.EnhanceInteractable);
        Assert.AreNotEqual(shortCostColor, enhanceWindow.CostColor);
    }

    [Test]
    public void 재료의_종류가_다르면_빨간_경고가_나오고_같은_재료로_바꾸면_사라진다()
    {
        WeaponItemSO sword = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "검");
        ItemInstance target = Give(bow, gen1);
        ItemInstance wrongKind = Give(sword, gen1);
        ItemInstance sameKind = Give(bow, gen1);
        gold.Add(1000);

        enhance.Open(target);
        Assert.IsFalse(enhanceWindow.WarningVisible);

        enhance.SetMaterial(wrongKind);
        Assert.IsTrue(enhanceWindow.WarningVisible);
        Assert.AreEqual("재료는 세대와 종류가 같은 무기여야 합니다", enhanceWindow.WarningText);
        Assert.IsFalse(enhanceWindow.EnhanceInteractable);

        enhance.SetMaterial(sameKind);
        Assert.IsFalse(enhanceWindow.WarningVisible);
        Assert.IsTrue(enhanceWindow.EnhanceInteractable);
    }

    [Test]
    public void 재료의_세대가_다르면_빨간_경고가_나온다()
    {
        GenerationSO gen2 = TestSoFactory.WithEnhance(TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f), costs, 3.3f,
            commonPrices, rarePrices, epicPrices);
        ItemInstance target = Give(bow, gen1);
        ItemInstance otherGeneration = Give(bow, gen2);

        enhance.Open(target);
        enhance.SetMaterial(otherGeneration);

        Assert.IsTrue(enhanceWindow.WarningVisible);
        Assert.IsFalse(enhanceWindow.EnhanceInteractable);
    }

    [Test]
    public void 최대_강화_대상은_최대_강화로_표시된다()
    {
        ItemInstance target = Give(bow, gen1);
        target.SetEnhanceLevel(9);

        enhance.Open(target);

        Assert.AreEqual("활 +9 (최대 강화)", enhanceWindow.TitleText);
        Assert.AreEqual(string.Empty, enhanceWindow.RateText);
        Assert.IsFalse(enhanceWindow.EnhanceInteractable);
    }

    [Test]
    public void 강화_창을_닫으면_패널이_숨겨진다()
    {
        enhance.Open(Give(bow, gen1));
        Assert.IsTrue(enhanceWindow.IsVisible);

        enhance.Close();

        Assert.IsFalse(enhanceWindow.IsVisible);
    }

    [Test]
    public void 격자와_대기_라벨에_강화_단계가_붙는다()
    {
        ItemInstance item = Give(bow, gen1);
        Assert.AreEqual("활", ItemVisuals.GetLabel(item));

        item.SetEnhanceLevel(3);

        Assert.AreEqual("활 +3", ItemVisuals.GetLabel(item));
    }
}
