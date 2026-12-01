using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F12 GridHighlightUI 검증. 호버 아이템 칸 강조·해제, 레이아웃 변경 시 위치 갱신, 빙고 줄 빛남(칸 수·옅어짐·종료), 구독 해제를 확인한다.
public class GridHighlightUITests
{
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private HighlightSystem highlightSystem;
    private GridHighlightUI ui;

    [SetUp]
    public void SetUp()
    {
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());

        GameObject inventoryObject = new("InventoryForGridHighlight");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject gridObject = new("GridForGridHighlight", typeof(RectTransform));
        created.Add(gridObject);
        GridUI gridUI = gridObject.AddComponent<GridUI>();
        gridUI.Initialize(8, 8);

        GameObject highlightObject = new("HighlightForGrid");
        created.Add(highlightObject);
        highlightSystem = highlightObject.AddComponent<HighlightSystem>();

        GameObject uiObject = new("GridHighlightUITest", typeof(RectTransform));
        created.Add(uiObject);
        ui = uiObject.AddComponent<GridHighlightUI>();
        SerializedObject so = new(ui);
        so.FindProperty("gridUI").objectReferenceValue = gridUI;
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("highlightSystem").objectReferenceValue = highlightSystem;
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
        created.Clear();
    }

    private static List<BingoLine> RowLine(int index)
    {
        List<Vector2Int> cells = new();
        for (int x = 0; x < 8; x++) cells.Add(new Vector2Int(x, index));
        return new List<BingoLine> { new BingoLine(BingoLineType.ROW, index, cells) };
    }

    [Test]
    public void 아이템_칸_수만큼_강조되고_해제하면_사라진다()
    {
        ui.ShowHighlight(1);
        Assert.AreEqual(4, ui.ActiveHighlightCount);

        ui.ShowHighlight(-1);
        Assert.AreEqual(0, ui.ActiveHighlightCount);
    }

    [Test]
    public void 격자에_없는_ID는_강조하지_않는다()
    {
        ui.ShowHighlight(99);

        Assert.AreEqual(0, ui.ActiveHighlightCount);
    }

    [Test]
    public void 호버_이벤트로_격자_아이템_강조가_켜지고_대기_슬롯이나_없음이면_꺼진다()
    {
        highlightSystem.SetHover(HoverTarget.GridItem(1, rect));
        Assert.AreEqual(4, ui.ActiveHighlightCount);

        highlightSystem.SetHover(HoverTarget.TrayItem(0, rect));
        Assert.AreEqual(0, ui.ActiveHighlightCount);

        highlightSystem.SetHover(HoverTarget.Unit(1, rect));
        Assert.AreEqual(4, ui.ActiveHighlightCount);

        highlightSystem.SetHover(HoverTarget.None);
        Assert.AreEqual(0, ui.ActiveHighlightCount);
    }

    [Test]
    public void 아이템이_사라지면_레이아웃_변경_때_강조가_사라진다()
    {
        ui.ShowHighlight(1);

        inventory.DiscardFromGrid(1);

        Assert.AreEqual(0, ui.ActiveHighlightCount);
    }

    [Test]
    public void 빙고_줄_빛남은_줄의_칸_수만큼_켜지고_시간이_지나면_옅어지다가_끝난다()
    {
        ui.PlayBingoFlash(RowLine(0));
        Assert.AreEqual(8, ui.ActiveFlashCount);
        float start = ui.GetFlashColor(0).a;

        ui.TickFlash(0.4f);
        float middle = ui.GetFlashColor(0).a;
        Assert.Less(middle, start);
        Assert.AreEqual(8, ui.ActiveFlashCount);

        ui.TickFlash(0.5f);
        Assert.AreEqual(0, ui.ActiveFlashCount);
    }

    [Test]
    public void 여러_줄이_겹치는_칸은_한_번만_센다()
    {
        List<BingoLine> lines = RowLine(0);
        List<Vector2Int> column = new();
        for (int y = 0; y < 8; y++) column.Add(new Vector2Int(0, y));
        lines.Add(new BingoLine(BingoLineType.COLUMN, 0, column));

        ui.PlayBingoFlash(lines);

        Assert.AreEqual(15, ui.ActiveFlashCount);
    }

    [Test]
    public void 비활성화하면_구독이_해제된다()
    {
        TestLifecycle.Disable(ui);

        highlightSystem.SetHover(HoverTarget.GridItem(1, rect));

        Assert.AreEqual(0, ui.ActiveHighlightCount);
    }
}
