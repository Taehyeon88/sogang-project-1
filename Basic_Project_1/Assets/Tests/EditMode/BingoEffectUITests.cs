using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 BingoEffectUI 검증. 빙고 완성 반짝임(고유 칸 수·크기·위치·시간 뒤 꺼짐·이벤트 연결), 빙고 글자 호버 테두리(줄 수만큼·배치·호버 해제 시 숨김·구독 해제)를 확인한다.
public class BingoEffectUITests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private readonly List<Object> createdObjects = new();
    private InventorySystem inventory;
    private HighlightSystem highlight;
    private GridUI gridUI;
    private BingoEffectUI ui;

    [SetUp]
    public void SetUp()
    {
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(), displayName: "활");
        BingoRuleSO rule = TestSoFactory.BingoRule(new (int, (StatType, float)[])[] { (1, new[] { (StatType.ATTACK, 10f) }) });

        GameObject inventoryObject = new("InventoryForBingoEffect");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, bingoRule: rule, startingLayout: TestSoFactory.StartingLayout(
            (bow, new Vector2Int(3, 3), 0)));
        TestDataSystem.Start(inventory);

        GameObject gridObject = new("GridForBingoEffect", typeof(RectTransform));
        created.Add(gridObject);
        gridUI = gridObject.AddComponent<GridUI>();
        gridUI.Initialize(8, 8);

        GameObject highlightObject = new("HighlightForBingoEffect");
        created.Add(highlightObject);
        highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject highlightSo = new(highlight);
        highlightSo.FindProperty("inventory").objectReferenceValue = inventory;
        highlightSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(highlight);

        BorderGlowUI template = TestBorderGlow.Template(created, createdObjects);
        VfxClipSO clip = TestVfx.Clip(createdObjects, 3, 0.1f, true);

        GameObject uiObject = new("BingoEffectUITest", typeof(RectTransform));
        created.Add(uiObject);
        ui = uiObject.AddComponent<BingoEffectUI>();
        SerializedObject so = new(ui);
        so.FindProperty("gridUI").objectReferenceValue = gridUI;
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("highlightSystem").objectReferenceValue = highlight;
        so.FindProperty("sparkleClip").objectReferenceValue = clip;
        so.FindProperty("borderTemplate").objectReferenceValue = template;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(ui);
    }

    [TearDown]
    public void TearDown()
    {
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

    private static List<BingoLine> RowLine(int index)
    {
        List<Vector2Int> cells = new();
        for (int x = 0; x < 8; x++) cells.Add(new Vector2Int(x, index));
        return new List<BingoLine> { new BingoLine(BingoLineType.ROW, index, cells) };
    }

    private void CompleteRow()
    {
        List<ItemDataSO> items = new();
        for (int i = 0; i < 8; i++) items.Add(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass()));
        inventory.Acquire(TestSoFactory.Specs(items));
    }

    //반짝임
    [Test]
    public void 반짝임은_줄의_고유_칸_수만큼_켜지고_겹치는_칸은_한_번만_센다()
    {
        List<BingoLine> lines = RowLine(0);
        List<Vector2Int> column = new();
        for (int y = 0; y < 8; y++) column.Add(new Vector2Int(0, y));
        lines.Add(new BingoLine(BingoLineType.COLUMN, 0, column));

        ui.PlaySparkles(lines);

        Assert.AreEqual(15, ui.ActiveSparkleCount);
        Assert.IsTrue(ui.GetSparkleImage(14).gameObject.activeSelf);
    }

    [Test]
    public void 반짝임은_칸_중심에_칸_크기의_배율로_놓인다()
    {
        ui.PlaySparkles(RowLine(2));

        RectTransform sparkle = (RectTransform)ui.GetSparkleImage(1).transform;
        Vector2 expected = gridUI.CellToAnchoredPosition(new Vector2Int(1, 2)) + Vector2.one * (gridUI.CellSize * 0.5f);
        Assert.AreEqual(expected.x, sparkle.anchoredPosition.x, 0.01f);
        Assert.AreEqual(expected.y, sparkle.anchoredPosition.y, 0.01f);
        Assert.AreEqual(gridUI.CellSize * 1.5f, sparkle.sizeDelta.x, 0.01f);
        Assert.AreEqual(new Vector2(0.5f, 0.5f), sparkle.pivot);
    }

    [Test]
    public void 반짝임은_정해진_시간이_지나면_모두_꺼진다()
    {
        ui.PlaySparkles(RowLine(0));

        ui.TickSparkle(0.5f);
        Assert.AreEqual(8, ui.ActiveSparkleCount);

        ui.TickSparkle(0.4f);
        Assert.AreEqual(0, ui.ActiveSparkleCount);
        Assert.IsFalse(ui.GetSparkleImage(0).gameObject.activeSelf);
    }

    [Test]
    public void 빙고_완성_이벤트가_오면_반짝임이_켜진다()
    {
        CompleteRow();

        Assert.AreEqual(8, ui.ActiveSparkleCount);
    }

    [Test]
    public void 클립이_없으면_반짝임을_켜지_않는다()
    {
        SerializedObject so = new(ui);
        so.FindProperty("sparkleClip").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();

        ui.PlaySparkles(RowLine(0));

        Assert.AreEqual(0, ui.ActiveSparkleCount);
    }

    //호버 테두리
    [Test]
    public void 빙고_글자_호버는_완성된_줄마다_테두리를_하나씩_보여_주고_호버를_벗어나면_숨긴다()
    {
        CompleteRow();
        int lineCount = inventory.Current.Bingo.Lines.Count;
        Assert.AreEqual(1, lineCount);

        highlight.SetHover(HoverTarget.BingoLabel(rect));

        Assert.AreEqual(lineCount, ui.ActiveBorderCount);
        Assert.IsTrue(ui.GetBorder(0).gameObject.activeSelf);
        Assert.IsTrue(ui.GetBorder(0).IsTravelling);

        highlight.SetHover(HoverTarget.GridItem(1, rect));
        Assert.AreEqual(0, ui.ActiveBorderCount);
        Assert.IsFalse(ui.GetBorder(0).gameObject.activeSelf);
    }

    [Test]
    public void 테두리는_줄의_사각형_위치와_크기로_놓인다()
    {
        CompleteRow();
        BingoLine line = inventory.Current.Bingo.Lines[0];
        BorderRect expected = BingoBorderLayout.Compute(line,
            c => gridUI.CellToAnchoredPosition(c) + Vector2.one * (gridUI.CellSize * 0.5f), gridUI.CellSize);

        highlight.SetHover(HoverTarget.BingoLabel(rect));

        RectTransform border = (RectTransform)ui.GetBorder(0).transform;
        Assert.AreEqual(expected.Center.x, border.anchoredPosition.x, 0.01f);
        Assert.AreEqual(expected.Center.y, border.anchoredPosition.y, 0.01f);
        Assert.AreEqual(expected.Size.x, border.sizeDelta.x, 0.01f);
        Assert.AreEqual(expected.Size.y, border.sizeDelta.y, 0.01f);
    }

    [Test]
    public void 완성된_줄이_없으면_테두리가_보이지_않는다()
    {
        highlight.SetHover(HoverTarget.BingoLabel(rect));

        Assert.AreEqual(0, ui.ActiveBorderCount);
    }

    [Test]
    public void 비활성화하면_구독이_해제된다()
    {
        CompleteRow();
        TestLifecycle.Disable(ui);

        highlight.SetHover(HoverTarget.BingoLabel(rect));

        Assert.AreEqual(0, ui.ActiveBorderCount);
    }
}
