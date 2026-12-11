using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//잠긴 칸 검증. 격자 모델(잠긴 칸 걸침 → LOCKED, 우선순위, 열린 칸 수, 복제), 자동 배치, 유물 조건(벽·맨 아래 줄 = 격자 밖이거나 잠긴 칸 인접),
//빙고(열린 칸만 줄로 보고 잠긴 칸 상한 초과 줄 제외), 툴팁 위치 뒤집기, 격자 화면의 잠긴 칸 표시·상태, 호버 시스템 조건, 부대 패널의 사용 가능한 칸, 에셋 값을 확인한다.
public class LockedCellTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] bar2 = { new Vector2Int(0, 0), new Vector2Int(0, 1) };

    private readonly List<GameObject> created = new();
    private int nextId;

    [SetUp]
    public void SetUp()
    {
        nextId = 1;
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

    //바깥 한 줄이 잠긴 10×10 격자(열린 칸 8×8)
    private static GridModel BorderGrid()
    {
        return new GridModel(10, 10, cell => cell.x >= 1 && cell.x <= 8 && cell.y >= 1 && cell.y <= 8);
    }

    private PlacedItem PutOne(GridModel grid, int x, int y)
    {
        PlacedItem item = new(nextId++, new ItemShape(cell1), new Vector2Int(x, y), 0);
        Assert.IsTrue(grid.Place(item), $"배치 실패 ({x},{y})");
        return item;
    }

    private static PlacedItem PutData(GridModel grid, int id, ItemDataSO data, int x, int y)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), 0, data);
        Assert.IsTrue(grid.Place(item), $"배치 실패: id {id}");
        return item;
    }

    private static LayoutSnapshot Snapshot(GridModel grid)
    {
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
    }

    private GridUI MakeGridUI(LockedCellSkinSO skin)
    {
        GameObject go = new("GridUILocked", typeof(RectTransform));
        created.Add(go);
        GridUI ui = go.AddComponent<GridUI>();
        if (skin != null)
        {
            SerializedObject so = new(ui);
            so.FindProperty("lockedSkin").objectReferenceValue = skin;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return ui;
    }

    private static LockedCellSkinSO MakeSkin()
    {
        return ScriptableObject.CreateInstance<LockedCellSkinSO>();
    }

    //격자 모델
    [Test]
    public void 잠긴_칸에_걸치면_LOCKED이고_열린_칸_안이면_VALID다()
    {
        GridModel grid = BorderGrid();
        ItemShape one = new(cell1);

        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(one, new Vector2Int(0, 5), 0).Type);
        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(new ItemShape(bar2), new Vector2Int(5, 8), 0).Type);
        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(one, new Vector2Int(1, 1), 0).Type);
        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(one, new Vector2Int(10, 5), 0).Type);
    }

    [Test]
    public void 잠긴_칸은_겹침_판정보다_먼저다()
    {
        GridModel grid = BorderGrid();
        PutOne(grid, 8, 8);
        ItemShape wide = new(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) });

        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(wide, new Vector2Int(8, 8), 0).Type);
    }

    [Test]
    public void 열린_칸_수와_복제가_잠금을_유지하고_마스크가_없으면_모두_열린다()
    {
        GridModel grid = BorderGrid();
        GridModel copy = grid.Clone();
        GridModel plain = new(8, 8);

        Assert.AreEqual(64, grid.UnlockedCount);
        Assert.AreEqual(64, copy.UnlockedCount);
        Assert.IsTrue(copy.IsLocked(new Vector2Int(0, 0)));
        Assert.IsTrue(copy.IsUnlocked(new Vector2Int(1, 1)));
        Assert.IsFalse(copy.IsUnlocked(new Vector2Int(-1, 0)));
        Assert.IsFalse(copy.IsLocked(new Vector2Int(10, 0)));
        Assert.AreEqual(64, plain.UnlockedCount);
        Assert.IsFalse(plain.IsLocked(new Vector2Int(0, 0)));
    }

    [Test]
    public void 자동_배치는_열린_칸만_후보로_쓴다()
    {
        GridModel grid = BorderGrid();

        Assert.IsTrue(AutoPlacer.TryFind(grid, new ItemShape(cell1), out AutoPlacement placement));

        Assert.AreEqual(new Vector2Int(1, 1), placement.Position);
    }

    //유물 조건
    [Test]
    public void 잠긴_칸에_맞닿으면_벽이고_안쪽이면_벽이_아니다()
    {
        RelicItemSO touch = TestSoFactory.WithRules(TestSoFactory.Relic(cell1), condition: RelicConditionType.TOUCH_WALL);
        RelicItemSO avoid = TestSoFactory.WithRules(TestSoFactory.Relic(cell1), condition: RelicConditionType.AVOID_WALL);
        GridModel grid = BorderGrid();
        PlacedItem edge = PutData(grid, 1, touch, 1, 4);
        PlacedItem inner = PutData(grid, 2, touch, 4, 4);
        PlacedItem avoidEdge = PutData(grid, 3, avoid, 8, 6);
        PlacedItem avoidInner = PutData(grid, 4, avoid, 5, 6);

        Assert.IsTrue(RelicRules.IsActive(grid, edge));
        Assert.IsFalse(RelicRules.IsActive(grid, inner));
        Assert.IsFalse(RelicRules.IsActive(grid, avoidEdge));
        Assert.IsTrue(RelicRules.IsActive(grid, avoidInner));
    }

    [Test]
    public void 맨_아래_줄은_아래_칸이_잠겼거나_격자_밖인_줄이다()
    {
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(cell1), placement: RelicPlacementType.BOTTOM_ROW);
        GridModel border = BorderGrid();
        PlacedItem bottom = PutData(border, 1, relic, 3, 1);
        PlacedItem above = PutData(border, 2, relic, 3, 2);
        GridModel plain = new(8, 8);
        PlacedItem plainBottom = PutData(plain, 1, relic, 3, 0);

        Assert.IsTrue(RelicRules.IsActive(border, bottom));
        Assert.IsFalse(RelicRules.IsActive(border, above));
        Assert.IsTrue(RelicRules.IsActive(plain, plainBottom));
    }

    //빙고
    [Test]
    public void 열린_8x8을_다_채우면_기존과_같은_18줄이고_잠긴_테두리는_줄이_아니다()
    {
        GridModel grid = BorderGrid();
        for (int x = 1; x <= 8; x++)
        {
            for (int y = 1; y <= 8; y++) PutOne(grid, x, y);
        }

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid, 2);

        Assert.AreEqual(18, lines.Count);
        foreach (BingoLine line in lines)
        {
            Assert.AreEqual(8, line.Cells.Count);
            foreach (Vector2Int cell in line.Cells) Assert.IsTrue(grid.IsUnlocked(cell));
        }
    }

    [Test]
    public void 잠긴_칸_수에_따라_줄의_칸_수가_다르고_상한을_넘으면_줄이_아니다()
    {
        //행 0에 잠긴 칸 0개(10칸), 행 1에 1개(9칸), 행 2에 3개(7칸)
        GridModel grid = new(10, 4, cell => !((cell.y == 1 && cell.x == 0) || (cell.y == 2 && cell.x < 3)));
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                if (grid.IsUnlocked(new Vector2Int(x, y))) PutOne(grid, x, y);
            }
        }

        List<BingoLine> capped = BingoEvaluator.FindCompletedLines(grid, 2);
        List<BingoLine> open = BingoEvaluator.FindCompletedLines(grid, 3);

        List<BingoLine> rowsCapped = Rows(capped);
        Assert.AreEqual(2, rowsCapped.Count);
        Assert.AreEqual(10, rowsCapped[0].Cells.Count);
        Assert.AreEqual(9, rowsCapped[1].Cells.Count);
        List<BingoLine> rowsOpen = Rows(open);
        Assert.AreEqual(3, rowsOpen.Count);
        Assert.AreEqual(7, rowsOpen[2].Cells.Count);
    }

    private static List<BingoLine> Rows(List<BingoLine> lines)
    {
        List<BingoLine> rows = new();
        foreach (BingoLine line in lines)
        {
            if (line.Type == BingoLineType.ROW) rows.Add(line);
        }
        return rows;
    }

    [Test]
    public void 줄의_열린_칸이_하나라도_비면_완성되지_않는다()
    {
        GridModel grid = BorderGrid();
        for (int x = 1; x <= 7; x++) PutOne(grid, x, 1);

        Assert.AreEqual(0, Rows(BingoEvaluator.FindCompletedLines(grid, 2)).Count);
    }

    //툴팁 위치
    [Test]
    public void 툴팁은_칸_오른쪽에_붙고_윗변보다_간격만큼_아래에_맞춘다()
    {
        Rect cell = new(100f, 500f, 72f, 72f);

        Rect tip = TooltipPlacer.Place(cell, new Vector2(255f, 86f), new Vector2(1920f, 1080f), 9f);

        Assert.AreEqual(cell.xMax + 9f, tip.x, 0.001f);
        Assert.AreEqual(cell.yMax - 9f - 86f, tip.y, 0.001f);
    }

    [Test]
    public void 툴팁은_오른쪽_끝이면_칸_왼쪽으로_아래_끝이면_위쪽으로_뒤집힌다()
    {
        Vector2 screen = new(1920f, 1080f);
        Vector2 size = new(255f, 86f);

        Rect right = TooltipPlacer.Place(new Rect(1800f, 500f, 72f, 72f), size, screen, 9f);
        Rect bottom = TooltipPlacer.Place(new Rect(500f, 20f, 72f, 72f), size, screen, 9f);

        Assert.AreEqual(1800f - 9f - 255f, right.x, 0.001f);
        Assert.AreEqual(20f + 9f, bottom.y, 0.001f);
    }

    [Test]
    public void 툴팁은_네_모서리_칸에서도_화면_안에_들어온다()
    {
        Vector2 screen = new(1280f, 720f);
        Vector2 size = new(255f, 86f);
        Rect[] cells =
        {
            new Rect(0f, 0f, 72f, 72f), new Rect(1208f, 0f, 72f, 72f),
            new Rect(0f, 648f, 72f, 72f), new Rect(1208f, 648f, 72f, 72f)
        };

        foreach (Rect cell in cells)
        {
            Rect tip = TooltipPlacer.Place(cell, size, screen, 9f);
            Assert.GreaterOrEqual(tip.xMin, 0f);
            Assert.GreaterOrEqual(tip.yMin, 0f);
            Assert.LessOrEqual(tip.xMax, screen.x);
            Assert.LessOrEqual(tip.yMax, screen.y);
        }
    }

    //격자 화면
    [Test]
    public void 잠긴_칸에만_자물쇠와_빗금이_켜지고_상태_색이_바뀐다()
    {
        LockedCellSkinSO skin = MakeSkin();
        GridUI ui = MakeGridUI(skin);
        ui.Render(Snapshot(BorderGrid()));
        Vector2Int locked = new(0, 5);
        Vector2Int open = new(4, 4);

        Assert.IsTrue(ui.IsLockedCell(locked));
        Assert.IsFalse(ui.IsLockedCell(open));
        Assert.IsTrue(ui.GetLockImage(locked).gameObject.activeSelf);
        Assert.IsTrue(ui.GetHatchImage(locked).gameObject.activeSelf);
        Assert.IsNull(ui.GetLockImage(open));
        Assert.AreEqual(skin.LockedFill, ui.GetCellImage(locked).color);
        Assert.AreEqual(skin.LockedIcon, ui.GetLockImage(locked).color);

        ui.SetLockedHover(locked);
        Assert.AreEqual(skin.HoverFill, ui.GetCellImage(locked).color);
        Assert.AreEqual(skin.HoverIcon, ui.GetLockImage(locked).color);
        Assert.IsTrue(ui.TryGetLockedState(locked, out LockedCellStateType hover));
        Assert.AreEqual(LockedCellStateType.HOVER, hover);

        ui.SetLockedReject(new[] { locked, open });
        Assert.AreEqual(skin.RejectFill, ui.GetCellImage(locked).color);
        Assert.IsTrue(ui.TryGetLockedState(locked, out LockedCellStateType reject));
        Assert.AreEqual(LockedCellStateType.REJECT, reject);
        Assert.IsFalse(ui.TryGetLockedState(open, out _));

        ui.SetLockedReject(null);
        ui.SetLockedHover(null);
        Assert.AreEqual(skin.LockedFill, ui.GetCellImage(locked).color);
    }

    [Test]
    public void 열린_칸은_호버해도_상태가_바뀌지_않는다()
    {
        GridUI ui = MakeGridUI(MakeSkin());
        ui.Render(Snapshot(BorderGrid()));
        Color before = ui.GetCellImage(new Vector2Int(4, 4)).color;

        ui.SetLockedHover(new Vector2Int(4, 4));

        Assert.AreEqual(before, ui.GetCellImage(new Vector2Int(4, 4)).color);
        Assert.IsFalse(ui.TryGetLockedState(new Vector2Int(4, 4), out _));
    }

    //호버 시스템
    private LockedCellHoverSystem MakeHover(GridUI ui, out WindowSystem window, out LockedCellTooltipUI tooltip)
    {
        GameObject windowObject = new("WindowForLocked");
        created.Add(windowObject);
        window = windowObject.AddComponent<WindowSystem>();

        GameObject tooltipObject = new("TooltipForLocked", typeof(RectTransform));
        created.Add(tooltipObject);
        tooltip = tooltipObject.AddComponent<LockedCellTooltipUI>();

        GameObject hoverObject = new("HoverForLocked");
        created.Add(hoverObject);
        LockedCellHoverSystem hover = hoverObject.AddComponent<LockedCellHoverSystem>();
        SerializedObject so = new(hover);
        so.FindProperty("window").objectReferenceValue = window;
        so.FindProperty("gridUI").objectReferenceValue = ui;
        so.FindProperty("tooltip").objectReferenceValue = tooltip;
        so.ApplyModifiedPropertiesWithoutUndo();
        return hover;
    }

    //GridUI 루트가 원점·피벗 0.5일 때 셀 중심의 화면(=월드) 좌표
    private static Vector2 CenterOf(GridUI ui, Vector2Int cell)
    {
        RectTransform root = (RectTransform)ui.transform;
        return ui.CellToAnchoredPosition(cell) - root.sizeDelta / 2f + new Vector2(ui.CellSize, ui.CellSize) / 2f;
    }

    [Test]
    public void 호버는_창이_열려_있고_잠긴_칸_위일_때만_켜지고_벗어나면_꺼진다()
    {
        GridUI ui = MakeGridUI(MakeSkin());
        ui.Render(Snapshot(BorderGrid()));
        LockedCellHoverSystem hover = MakeHover(ui, out WindowSystem window, out LockedCellTooltipUI tooltip);
        tooltip.gameObject.SetActive(false);
        Vector2 lockedPoint = CenterOf(ui, new Vector2Int(0, 5));
        Vector2 openPoint = CenterOf(ui, new Vector2Int(4, 4));

        hover.Refresh(lockedPoint);
        Assert.IsFalse(hover.IsHovering, "창이 닫혀 있으면 호버하지 않는다");

        window.OpenInventory();
        hover.Refresh(lockedPoint);
        Assert.IsTrue(hover.IsHovering);
        Assert.AreEqual(new Vector2Int(0, 5), hover.HoveredCell);
        Assert.IsTrue(tooltip.IsOpen);
        Assert.IsTrue(ui.TryGetLockedState(new Vector2Int(0, 5), out LockedCellStateType state));
        Assert.AreEqual(LockedCellStateType.HOVER, state);

        hover.Refresh(openPoint);
        Assert.IsFalse(hover.IsHovering);
        Assert.IsFalse(tooltip.IsOpen);
        Assert.IsTrue(ui.TryGetLockedState(new Vector2Int(0, 5), out state));
        Assert.AreEqual(LockedCellStateType.LOCKED, state);
    }

    [Test]
    public void 창이_닫히면_호버가_풀린다()
    {
        GridUI ui = MakeGridUI(MakeSkin());
        ui.Render(Snapshot(BorderGrid()));
        LockedCellHoverSystem hover = MakeHover(ui, out WindowSystem window, out LockedCellTooltipUI tooltip);
        window.OpenInventory();
        Vector2 lockedPoint = CenterOf(ui, new Vector2Int(9, 9));

        hover.Refresh(lockedPoint);
        Assert.IsTrue(hover.IsHovering);

        window.CloseInventory();
        hover.Refresh(lockedPoint);
        Assert.IsFalse(hover.IsHovering);
        Assert.IsFalse(tooltip.IsOpen);
    }

    //부대 패널·에셋
    [Test]
    public void 부대_패널은_사용_가능한_칸을_열린_칸_대_전체로_보여준다()
    {
        SquadPanelUI panel = TestPrefabs.Instantiate<SquadPanelUI>(TestPrefabs.SquadPanel, created);
        SerializedObject so = new(panel);
        Assert.IsNotNull(so.FindProperty("availableCellsText").objectReferenceValue, "프리팹에 사용 가능한 칸 텍스트가 연결돼 있어야 한다");

        panel.Render(Snapshot(BorderGrid()));

        Assert.AreEqual("사용 가능한 칸 64 / 100", panel.AvailableCellsMessage);
    }

    [Test]
    public void 게임_밸런스는_10x10에_테두리_1칸이_잠기고_빙고_상한은_2다()
    {
        GameBalanceSO balance = AssetDatabase.LoadAssetAtPath<GameBalanceSO>("Assets/Datas/GameBalance.asset");
        BingoRuleSO bingo = AssetDatabase.LoadAssetAtPath<BingoRuleSO>("Assets/Datas/BingoRule.asset");

        Assert.AreEqual(10, balance.GridWidth);
        Assert.AreEqual(10, balance.GridHeight);
        Assert.AreEqual(1, balance.LockedBorder);
        Assert.AreEqual(2, bingo.MaxLockedPerLine);
    }

    [Test]
    public void 해금_비용은_첫_비용에_증가량_곱하기_해금_횟수를_더한다()
    {
        Assert.AreEqual(50, UnlockCostCalculator.GetCost(50, 70, 0));
        Assert.AreEqual(120, UnlockCostCalculator.GetCost(50, 70, 1));
        Assert.AreEqual(260, UnlockCostCalculator.GetCost(50, 70, 3));
        Assert.AreEqual(50, UnlockCostCalculator.GetCost(50, 70, -2));
        Assert.AreEqual(0, UnlockCostCalculator.GetCost(null, 5));
    }

    [Test]
    public void 게임_밸런스의_해금_비용은_50에_70씩_늘어난다()
    {
        GameBalanceSO balance = AssetDatabase.LoadAssetAtPath<GameBalanceSO>("Assets/Datas/GameBalance.asset");

        Assert.AreEqual(50, UnlockCostCalculator.GetCost(balance, 0));
        Assert.AreEqual(120, UnlockCostCalculator.GetCost(balance, 1));
        Assert.AreEqual(190, UnlockCostCalculator.GetCost(balance, 2));
    }

    [Test]
    public void 시작_배치는_모두_열린_칸_안에_놓인다()
    {
        StartingLayoutSO layout = AssetDatabase.LoadAssetAtPath<StartingLayoutSO>("Assets/Datas/StartingLayout.asset");
        GridModel grid = BorderGrid();

        foreach (StartingPlacement placement in layout.Placements)
        {
            ItemShape shape = new(placement.Item.ShapeCells);
            Assert.AreEqual(PlaceCheckType.VALID, grid.Check(shape, placement.Position, placement.Rotation).Type, placement.Item.name);
            grid.Place(new PlacedItem(nextId++, shape, placement.Position, placement.Rotation));
        }
    }
}
