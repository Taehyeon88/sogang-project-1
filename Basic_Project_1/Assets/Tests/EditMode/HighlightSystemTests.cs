using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F12 HighlightSystem 검증. 호버 이벤트 발행·중복 억제, 호버 가능 조건(창·드래그), 창 닫힘·드래그 시작 시 해제, 새 빙고 줄 알림(첫 스냅샷은 기준값), 격자 아이템 판정, 구독 해제를 확인한다.
public class HighlightSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private WindowSystem window;
    private DragDropSystem drag;
    private HighlightSystem highlight;
    private GridUI gridUI;
    private readonly List<HoverTarget> hoverEvents = new();
    private readonly List<IReadOnlyList<BingoLine>> bingoEvents = new();

    [SetUp]
    public void SetUp()
    {
        hoverEvents.Clear();
        bingoEvents.Clear();

        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(), displayName: "활");
        BingoRuleSO rule = TestSoFactory.BingoRule(new (int, (StatType, float)[])[] { (1, new[] { (StatType.ATTACK, 10f) }) });

        GameObject inventoryObject = new("InventoryForHighlight");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, bingoRule: rule, startingLayout: TestSoFactory.StartingLayout(
            (bow, new Vector2Int(3, 3), 0)));
        TestDataSystem.Start(inventory);

        GameObject dragObject = new("DragForHighlight");
        created.Add(dragObject);
        drag = dragObject.AddComponent<DragDropSystem>();
        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("inventory").objectReferenceValue = inventory;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject windowObject = new("WindowForHighlight");
        created.Add(windowObject);
        window = windowObject.AddComponent<WindowSystem>();

        GameObject gridObject = new("GridForHighlight", typeof(RectTransform));
        created.Add(gridObject);
        gridUI = gridObject.AddComponent<GridUI>();
        gridUI.Initialize(8, 8);

        GameObject highlightObject = new("HighlightSystemTest");
        created.Add(highlightObject);
        highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject highlightSo = new(highlight);
        highlightSo.FindProperty("inventory").objectReferenceValue = inventory;
        highlightSo.FindProperty("dragDrop").objectReferenceValue = drag;
        highlightSo.FindProperty("window").objectReferenceValue = window;
        highlightSo.FindProperty("gridUI").objectReferenceValue = gridUI;
        highlightSo.ApplyModifiedPropertiesWithoutUndo();

        TestLifecycle.Enable(highlight);
        highlight.OnHoverTargetChanged += hoverEvents.Add;
        highlight.OnBingoCompleted += bingoEvents.Add;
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

    private static List<ItemDataSO> Cells(int count)
    {
        List<ItemDataSO> items = new();
        for (int i = 0; i < count; i++) items.Add(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass()));
        return items;
    }

    //호버 이벤트
    [Test]
    public void SetHover는_대상이_바뀔_때만_이벤트를_발행한다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        highlight.SetHover(HoverTarget.GridItem(1, new Rect(5f, 5f, 10f, 10f)));
        highlight.SetHover(HoverTarget.Unit(1, rect));

        Assert.AreEqual(2, hoverEvents.Count);
        Assert.AreEqual(HoverTargetType.GRID_ITEM, hoverEvents[0].Type);
        Assert.AreEqual(HoverTargetType.UNIT, hoverEvents[1].Type);
        Assert.AreEqual(HoverTargetType.UNIT, highlight.Current.Type);
    }

    [Test]
    public void 대상을_없음으로_바꾸면_없음_이벤트가_나온다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));

        highlight.SetHover(HoverTarget.None);

        Assert.IsTrue(hoverEvents[hoverEvents.Count - 1].IsNone);
        Assert.IsTrue(highlight.Current.IsNone);
    }

    //호버 가능 조건
    [Test]
    public void 창이_닫혀_있으면_호버할_수_없고_열리면_할_수_있다()
    {
        Assert.IsFalse(highlight.CanHover);

        window.OpenInventory();
        Assert.IsTrue(highlight.CanHover);
    }

    [Test]
    public void 드래그_중에는_호버할_수_없다()
    {
        window.OpenInventory();
        drag.BeginDrag(new Vector2Int(3, 3));

        Assert.IsFalse(highlight.CanHover);

        drag.Cancel();
        Assert.IsTrue(highlight.CanHover);
    }

    [Test]
    public void 설정_창이_열려_있으면_호버할_수_없고_닫으면_할_수_있다()
    {
        window.OpenInventory();
        GameObject settingsObject = new("SettingsForHighlight");
        created.Add(settingsObject);
        SerializedObject highlightSo = new(highlight);
        highlightSo.FindProperty("settingsWindow").objectReferenceValue = settingsObject.AddComponent<SettingsWindowUI>();
        highlightSo.ApplyModifiedPropertiesWithoutUndo();

        Assert.IsFalse(highlight.CanHover);

        settingsObject.SetActive(false);
        Assert.IsTrue(highlight.CanHover);
    }

    [Test]
    public void 창을_닫으면_호버_대상이_없음으로_해제된다()
    {
        window.OpenInventory();
        highlight.SetHover(HoverTarget.GridItem(1, rect));

        window.CloseInventory();

        Assert.IsTrue(highlight.Current.IsNone);
        Assert.IsTrue(hoverEvents[hoverEvents.Count - 1].IsNone);
    }

    [Test]
    public void 드래그를_시작하면_호버_대상이_해제된다()
    {
        window.OpenInventory();
        highlight.SetHover(HoverTarget.GridItem(1, rect));

        drag.BeginDrag(new Vector2Int(3, 3));

        Assert.IsTrue(highlight.Current.IsNone);
    }

    [Test]
    public void Suppress를_켜면_호버가_해제되고_호버할_수_없다()
    {
        window.OpenInventory();
        highlight.SetHover(HoverTarget.GridItem(1, rect));

        highlight.Suppress(true);

        Assert.IsTrue(highlight.Current.IsNone);
        Assert.IsFalse(highlight.CanHover);

        highlight.Suppress(false);
        Assert.IsTrue(highlight.CanHover);
    }

    //판정
    [Test]
    public void 격자_아이템_위_화면_좌표는_격자_아이템_대상으로_판정된다()
    {
        //격자가 월드 원점에 있으면 화면 좌표 (0,0)이 셀 (3,3)에 해당한다
        HoverTarget target = highlight.Resolve(Vector2.zero);

        Assert.AreEqual(HoverTargetType.GRID_ITEM, target.Type);
        Assert.AreEqual(1, target.InstanceId);
        Assert.Greater(target.ScreenRect.width, 0f);
    }

    [Test]
    public void 아이템이_없는_칸은_대상_없음이다()
    {
        HoverTarget target = highlight.Resolve(new Vector2(-300f, -300f));

        Assert.IsTrue(target.IsNone);
    }

    //빙고
    [Test]
    public void 새_빙고_줄이_완성되면_이벤트가_한_번_발행된다()
    {
        inventory.Acquire(TestSoFactory.Specs(Cells(8)));

        Assert.AreEqual(1, bingoEvents.Count);
        Assert.AreEqual(1, bingoEvents[0].Count);
        Assert.AreEqual(BingoLineType.ROW, bingoEvents[0][0].Type);
    }

    [Test]
    public void 이미_완성된_줄은_다시_알리지_않는다()
    {
        inventory.Acquire(TestSoFactory.Specs(Cells(8)));
        bingoEvents.Clear();

        inventory.Acquire(TestSoFactory.Specs(Cells(1)));

        Assert.AreEqual(0, bingoEvents.Count);
    }

    [Test]
    public void 시스템을_켤_때_이미_완성된_줄은_기준값이라_알리지_않는다()
    {
        TestLifecycle.Disable(highlight);
        inventory.Acquire(TestSoFactory.Specs(Cells(8)));
        bingoEvents.Clear();

        TestLifecycle.Enable(highlight);
        inventory.Acquire(TestSoFactory.Specs(Cells(1)));

        Assert.AreEqual(0, bingoEvents.Count);
    }

    [Test]
    public void 비활성화하면_구독이_해제된다()
    {
        TestLifecycle.Disable(highlight);

        inventory.Acquire(TestSoFactory.Specs(Cells(8)));
        window.OpenInventory();
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        window.CloseInventory();

        Assert.AreEqual(0, bingoEvents.Count);
        Assert.IsFalse(highlight.Current.IsNone);
    }
}
