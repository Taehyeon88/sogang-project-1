using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//칸 해금 검증. 격자 모델의 열기(카운트·중복·배치 가능·복제), 비용 공식(50 + 70 × 횟수), 유물 조각 소비, 해금 시스템(팝업 열기·확인·연타·부족·비용 상승), 호버·툴팁(충분/부족 상태·문구·열린 자물쇠·클릭으로 팝업), 해금 연출 오버레이 생성을 확인한다.
public class CellUnlockTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private GameObject fragmentObject;

    [TearDown]
    public void TearDown()
    {
        if (fragmentObject != null) Object.DestroyImmediate(fragmentObject);
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        TestDataSystem.Clear();
    }

    //10×10 + 바깥 한 줄 잠김 + 비용 50/70인 인벤토리·조각·해금 시스템
    private CellUnlockSystem MakeSystem(int fragmentAmount, out InventorySystem inventory, out FragmentSystem fragments)
    {
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();
        SerializedObject balanceSo = new(balance);
        balanceSo.FindProperty("<GridWidth>k__BackingField").intValue = 10;
        balanceSo.FindProperty("<GridHeight>k__BackingField").intValue = 10;
        balanceSo.FindProperty("<LockedBorder>k__BackingField").intValue = 1;
        balanceSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject inventoryObject = new("InventoryForUnlock");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, balance: balance, startingLayout: TestSoFactory.StartingLayout());
        TestDataSystem.Start(inventory);

        GameObject fragmentsObject = new("FragmentsForUnlock");
        created.Add(fragmentsObject);
        fragments = fragmentsObject.AddComponent<FragmentSystem>();
        fragments.Add(fragmentAmount);

        GameObject systemObject = new("CellUnlockForTest");
        created.Add(systemObject);
        CellUnlockSystem system = systemObject.AddComponent<CellUnlockSystem>();
        SerializedObject so = new(system);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("fragments").objectReferenceValue = fragments;
        so.ApplyModifiedPropertiesWithoutUndo();
        return system;
    }

    private static GridModel BorderGrid()
    {
        return new GridModel(10, 10, cell => cell.x >= 1 && cell.x <= 8 && cell.y >= 1 && cell.y <= 8);
    }

    private FragmentSystem MakeFragments(int amount)
    {
        fragmentObject = new GameObject("Fragments");
        FragmentSystem fragments = fragmentObject.AddComponent<FragmentSystem>();
        fragments.Add(amount);
        return fragments;
    }

    //격자 모델
    [Test]
    public void 잠긴_칸을_열면_열린_칸_수가_1_늘고_true다()
    {
        GridModel grid = BorderGrid();
        Assert.AreEqual(64, grid.UnlockedCount);

        Assert.IsTrue(grid.Unlock(new Vector2Int(0, 0)));

        Assert.IsTrue(grid.IsUnlocked(new Vector2Int(0, 0)));
        Assert.IsFalse(grid.IsLocked(new Vector2Int(0, 0)));
        Assert.AreEqual(65, grid.UnlockedCount);
    }

    [Test]
    public void 이미_열린_칸과_격자_밖은_열지_못하고_카운트가_변하지_않는다()
    {
        GridModel grid = BorderGrid();

        Assert.IsFalse(grid.Unlock(new Vector2Int(4, 4)));
        Assert.IsFalse(grid.Unlock(new Vector2Int(-1, 0)));
        Assert.IsFalse(grid.Unlock(new Vector2Int(10, 10)));
        Assert.AreEqual(64, grid.UnlockedCount);

        Assert.IsTrue(grid.Unlock(new Vector2Int(0, 5)));
        Assert.IsFalse(grid.Unlock(new Vector2Int(0, 5)));
        Assert.AreEqual(65, grid.UnlockedCount);
    }

    [Test]
    public void 연_칸에는_아이템을_놓을_수_있다()
    {
        GridModel grid = BorderGrid();
        ItemShape shape = new(cell1);
        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(shape, new Vector2Int(0, 3), 0).Type);

        grid.Unlock(new Vector2Int(0, 3));

        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(shape, new Vector2Int(0, 3), 0).Type);
    }

    [Test]
    public void 복제한_격자는_연_칸을_유지한다()
    {
        GridModel grid = BorderGrid();
        grid.Unlock(new Vector2Int(9, 9));

        GridModel copy = grid.Clone();

        Assert.IsTrue(copy.IsUnlocked(new Vector2Int(9, 9)));
        Assert.AreEqual(65, copy.UnlockedCount);
    }

    //비용 공식
    [Test]
    public void 비용은_첫_비용에_증가폭_곱하기_해금_횟수를_더한_값이다()
    {
        Assert.AreEqual(50, CellUnlockRules.GetCost(0, 50, 70));
        Assert.AreEqual(120, CellUnlockRules.GetCost(1, 50, 70));
        Assert.AreEqual(2500, CellUnlockRules.GetCost(35, 50, 70));
    }

    [Test]
    public void 해금_횟수가_음수여도_첫_비용_밑으로_내려가지_않는다()
    {
        Assert.AreEqual(50, CellUnlockRules.GetCost(-3, 50, 70));
    }

    //유물 조각 소비
    [Test]
    public void 조각을_쓰면_줄고_이벤트가_한_번_발행된다()
    {
        FragmentSystem fragments = MakeFragments(150);
        int raised = 0;
        int last = -1;
        fragments.OnFragmentsChanged += value => { raised++; last = value; };

        Assert.IsTrue(fragments.TrySpend(50));

        Assert.AreEqual(100, fragments.Fragments);
        Assert.AreEqual(1, raised);
        Assert.AreEqual(100, last);
    }

    [Test]
    public void 조각이_모자라면_쓰지_않고_false이며_이벤트도_없다()
    {
        FragmentSystem fragments = MakeFragments(30);
        int raised = 0;
        fragments.OnFragmentsChanged += _ => raised++;

        Assert.IsFalse(fragments.TrySpend(50));
        Assert.IsFalse(fragments.TrySpend(-1));

        Assert.AreEqual(30, fragments.Fragments);
        Assert.AreEqual(0, raised);
    }

    [Test]
    public void 정확히_보유량만큼은_쓸_수_있다()
    {
        FragmentSystem fragments = MakeFragments(50);

        Assert.IsTrue(fragments.TrySpend(50));
        Assert.AreEqual(0, fragments.Fragments);
    }

    //해금 시스템
    [Test]
    public void 잠긴_칸이면_팝업이_열리고_열린_칸이면_열리지_않는다()
    {
        CellUnlockSystem system = MakeSystem(0, out _, out _);
        int raised = 0;
        system.OnPopupChanged += (open, cell) => raised++;

        Assert.IsFalse(system.OpenPopup(new Vector2Int(4, 4)));
        Assert.IsTrue(system.OpenPopup(new Vector2Int(0, 0)));

        Assert.IsTrue(system.IsPopupOpen);
        Assert.AreEqual(new Vector2Int(0, 0), system.PopupCell);
        Assert.AreEqual(1, raised);
    }

    [Test]
    public void 조각이_충분하면_예로_비용만큼_차감하고_그_칸만_열린다()
    {
        CellUnlockSystem system = MakeSystem(150, out InventorySystem inventory, out FragmentSystem fragments);
        List<Vector2Int> unlockedCells = new();
        system.OnCellUnlocked += unlockedCells.Add;
        system.OpenPopup(new Vector2Int(3, 0));

        Assert.IsTrue(system.ConfirmUnlock());

        Assert.AreEqual(100, fragments.Fragments);
        Assert.IsFalse(system.IsPopupOpen);
        Assert.IsTrue(inventory.Current.Grid.IsUnlocked(new Vector2Int(3, 0)));
        Assert.IsTrue(inventory.Current.Grid.IsLocked(new Vector2Int(4, 0)));
        Assert.AreEqual(65, inventory.Current.Grid.UnlockedCount);
        CollectionAssert.AreEqual(new[] { new Vector2Int(3, 0) }, unlockedCells);
    }

    [Test]
    public void 예를_연타해도_한_번만_차감한다()
    {
        CellUnlockSystem system = MakeSystem(150, out _, out FragmentSystem fragments);
        system.OpenPopup(new Vector2Int(3, 0));

        Assert.IsTrue(system.ConfirmUnlock());
        Assert.IsFalse(system.ConfirmUnlock());

        Assert.AreEqual(100, fragments.Fragments);
    }

    [Test]
    public void 조각이_부족하면_예를_눌러도_아무것도_바뀌지_않는다()
    {
        CellUnlockSystem system = MakeSystem(49, out InventorySystem inventory, out FragmentSystem fragments);
        system.OpenPopup(new Vector2Int(3, 0));
        Assert.IsFalse(system.CanAfford);

        Assert.IsFalse(system.ConfirmUnlock());

        Assert.AreEqual(49, fragments.Fragments);
        Assert.IsTrue(inventory.Current.Grid.IsLocked(new Vector2Int(3, 0)));
        Assert.AreEqual(0, inventory.UnlockCount);
    }

    [Test]
    public void 이미_열린_칸은_조각을_차감하지_않는다()
    {
        CellUnlockSystem system = MakeSystem(500, out _, out FragmentSystem fragments);

        Assert.IsFalse(system.TryUnlock(new Vector2Int(4, 4)));

        Assert.AreEqual(500, fragments.Fragments);
    }

    [Test]
    public void 해금할수록_다음_비용이_오른다()
    {
        CellUnlockSystem system = MakeSystem(1000, out _, out FragmentSystem fragments);
        Assert.AreEqual(50, system.Cost);

        system.TryUnlock(new Vector2Int(0, 0));
        Assert.AreEqual(120, system.Cost);

        system.TryUnlock(new Vector2Int(1, 0));
        Assert.AreEqual(190, system.Cost);
        Assert.AreEqual(1000 - 50 - 120, fragments.Fragments);
    }

    [Test]
    public void 닫기는_변화_없이_팝업만_닫는다()
    {
        CellUnlockSystem system = MakeSystem(150, out InventorySystem inventory, out FragmentSystem fragments);
        system.OpenPopup(new Vector2Int(3, 0));

        system.ClosePopup();

        Assert.IsFalse(system.IsPopupOpen);
        Assert.AreEqual(150, fragments.Fragments);
        Assert.AreEqual(0, inventory.UnlockCount);
    }

    //호버·툴팁
    private static Sprite MakeSprite()
    {
        Texture2D texture = new(4, 4);
        return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
    }

    private static void SetObject(Object target, string property, Object value)
    {
        SerializedObject so = new(target);
        so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private Text MakeText(string name)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Text));
        created.Add(go);
        return go.GetComponent<Text>();
    }

    //격자·툴팁·호버 시스템을 만들어 해금 시스템과 연결한다. 창은 열어 둔다
    private LockedCellHoverSystem MakeHover(CellUnlockSystem system, InventorySystem inventory, LockedCellSkinSO skin, out GridUI ui, out LockedCellTooltipUI tooltip)
    {
        GameObject gridObject = new("GridForUnlock", typeof(RectTransform));
        created.Add(gridObject);
        ui = gridObject.AddComponent<GridUI>();
        SetObject(ui, "lockedSkin", skin);
        ui.Render(inventory.Current);

        GameObject tooltipObject = new("TooltipForUnlock", typeof(RectTransform));
        created.Add(tooltipObject);
        tooltip = tooltipObject.AddComponent<LockedCellTooltipUI>();
        SetObject(tooltip, "skin", skin);
        SetObject(tooltip, "titleText", MakeText("Title"));
        SetObject(tooltip, "costText", MakeText("Cost"));
        SetObject(tooltip, "bodyText", MakeText("Body"));

        GameObject windowObject = new("WindowForUnlock");
        created.Add(windowObject);
        WindowSystem window = windowObject.AddComponent<WindowSystem>();
        window.OpenInventory();

        GameObject hoverObject = new("HoverForUnlock");
        created.Add(hoverObject);
        LockedCellHoverSystem hover = hoverObject.AddComponent<LockedCellHoverSystem>();
        SetObject(hover, "window", window);
        SetObject(hover, "gridUI", ui);
        SetObject(hover, "tooltip", tooltip);
        SetObject(hover, "cellUnlock", system);
        return hover;
    }

    private static Vector2 CenterOf(GridUI ui, Vector2Int cell)
    {
        RectTransform root = (RectTransform)ui.transform;
        return ui.CellToAnchoredPosition(cell) - root.sizeDelta / 2f + new Vector2(ui.CellSize, ui.CellSize) / 2f;
    }

    [Test]
    public void 조각이_충분한_칸에_호버하면_해금_가능_상태와_안내_문구가_나온다()
    {
        CellUnlockSystem system = MakeSystem(50, out InventorySystem inventory, out _);
        LockedCellSkinSO skin = ScriptableObject.CreateInstance<LockedCellSkinSO>();
        LockedCellHoverSystem hover = MakeHover(system, inventory, skin, out GridUI ui, out LockedCellTooltipUI tooltip);

        hover.Refresh(CenterOf(ui, new Vector2Int(0, 5)));

        Assert.IsTrue(ui.TryGetLockedState(new Vector2Int(0, 5), out LockedCellStateType state));
        Assert.AreEqual(LockedCellStateType.HOVER, state);
        Assert.AreEqual("유물 조각 50", tooltip.CostMessage);
        Assert.AreEqual(skin.TooltipHintEnough, tooltip.BodyMessage);
    }

    [Test]
    public void 조각이_부족한_칸에_호버하면_부족_상태와_경고_문구가_나온다()
    {
        CellUnlockSystem system = MakeSystem(10, out InventorySystem inventory, out _);
        LockedCellSkinSO skin = ScriptableObject.CreateInstance<LockedCellSkinSO>();
        LockedCellHoverSystem hover = MakeHover(system, inventory, skin, out GridUI ui, out LockedCellTooltipUI tooltip);

        hover.Refresh(CenterOf(ui, new Vector2Int(0, 5)));

        Assert.IsTrue(ui.TryGetLockedState(new Vector2Int(0, 5), out LockedCellStateType state));
        Assert.AreEqual(LockedCellStateType.HOVER_POOR, state);
        Assert.AreEqual(skin.RejectFill, ui.GetCellImage(new Vector2Int(0, 5)).color);
        Assert.AreEqual(skin.TooltipHintPoor, tooltip.BodyMessage);
    }

    [Test]
    public void 호버_중에_조각이_늘면_같은_칸이어도_상태가_다시_계산된다()
    {
        CellUnlockSystem system = MakeSystem(10, out InventorySystem inventory, out FragmentSystem fragments);
        LockedCellSkinSO skin = ScriptableObject.CreateInstance<LockedCellSkinSO>();
        LockedCellHoverSystem hover = MakeHover(system, inventory, skin, out GridUI ui, out LockedCellTooltipUI tooltip);
        Vector2 point = CenterOf(ui, new Vector2Int(0, 5));
        hover.Refresh(point);

        fragments.Add(100);
        hover.Refresh(point);

        ui.TryGetLockedState(new Vector2Int(0, 5), out LockedCellStateType state);
        Assert.AreEqual(LockedCellStateType.HOVER, state);
        Assert.AreEqual(skin.TooltipHintEnough, tooltip.BodyMessage);
    }

    [Test]
    public void 호버한_칸을_클릭하면_해금_팝업을_요청하고_호버는_멈춘다()
    {
        CellUnlockSystem system = MakeSystem(0, out InventorySystem inventory, out _);
        LockedCellHoverSystem hover = MakeHover(system, inventory, ScriptableObject.CreateInstance<LockedCellSkinSO>(), out GridUI ui, out _);
        Vector2 point = CenterOf(ui, new Vector2Int(0, 5));

        hover.Click();
        Assert.IsFalse(system.IsPopupOpen, "호버 중이 아니면 열지 않는다");

        hover.Refresh(point);
        hover.Click();
        Assert.IsTrue(system.IsPopupOpen);
        Assert.AreEqual(new Vector2Int(0, 5), system.PopupCell);

        hover.Refresh(point);
        Assert.IsFalse(hover.IsHovering, "팝업이 열려 있으면 호버를 멈춘다");
    }

    [Test]
    public void 설정_창이_열려_있으면_잠긴_칸_호버를_하지_않고_닫으면_다시_한다()
    {
        CellUnlockSystem system = MakeSystem(50, out InventorySystem inventory, out _);
        LockedCellHoverSystem hover = MakeHover(system, inventory, ScriptableObject.CreateInstance<LockedCellSkinSO>(), out GridUI ui, out _);
        GameObject settingsObject = new("SettingsForUnlock");
        created.Add(settingsObject);
        SetObject(hover, "settingsWindow", settingsObject.AddComponent<SettingsWindowUI>());
        Vector2 point = CenterOf(ui, new Vector2Int(0, 5));

        hover.Refresh(point);
        Assert.IsFalse(hover.IsHovering);

        settingsObject.SetActive(false);
        hover.Refresh(point);
        Assert.IsTrue(hover.IsHovering);
    }

    [Test]
    public void 해금_가능한_호버만_열린_자물쇠를_쓰고_부족하면_닫힌_자물쇠다()
    {
        CellUnlockSystem system = MakeSystem(10, out InventorySystem inventory, out FragmentSystem fragments);
        LockedCellSkinSO skin = ScriptableObject.CreateInstance<LockedCellSkinSO>();
        Sprite closed = MakeSprite();
        Sprite open = MakeSprite();
        SetObject(skin, "<LockSprite>k__BackingField", closed);
        SetObject(skin, "<UnlockableLockSprite>k__BackingField", open);
        LockedCellHoverSystem hover = MakeHover(system, inventory, skin, out GridUI ui, out _);
        Vector2Int cell = new(0, 5);
        Vector2 point = CenterOf(ui, cell);

        hover.Refresh(point);
        Assert.AreSame(closed, ui.GetLockImage(cell).sprite);

        fragments.Add(100);
        hover.Refresh(point);
        Assert.AreSame(open, ui.GetLockImage(cell).sprite);

        hover.Refresh(CenterOf(ui, new Vector2Int(4, 4)));
        Assert.AreSame(closed, ui.GetLockImage(cell).sprite);
    }

    [Test]
    public void 잠겼다가_열린_칸에만_해금_연출_오버레이가_생기고_처음_그릴_때는_없다()
    {
        CellUnlockSystem system = MakeSystem(500, out InventorySystem inventory, out _);
        LockedCellHoverSystem hover = MakeHover(system, inventory, ScriptableObject.CreateInstance<LockedCellSkinSO>(), out GridUI ui, out _);
        Assert.IsNull(ui.transform.Find("UnlockFx_3_0"), "처음 그릴 때는 연출이 없다");

        system.TryUnlock(new Vector2Int(3, 0));
        ui.Render(inventory.Current);

        Assert.IsNotNull(ui.transform.Find("UnlockFx_3_0"));
        Assert.IsNull(ui.transform.Find("UnlockFx_4_0"));
        Assert.IsFalse(ui.IsLockedCell(new Vector2Int(3, 0)));
    }
}
