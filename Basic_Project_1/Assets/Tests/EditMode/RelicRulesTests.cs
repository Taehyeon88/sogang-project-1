using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F18 유물 조건 검증. 배치 조건(회전 불가·맨 아래 줄), 발동 조건(벽 필수·벽 금지·주변 8칸 고립), 빙고 제외, 고정 등급, ±2·±3 표식을 확인한다.
public class RelicRulesTests
{
    private const int maxUnits = 4;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] bar2 = { new Vector2Int(0, 0), new Vector2Int(0, 1) };
    private static readonly Vector2Int[] wide3 = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) };

    private static GridModel NewGrid()
    {
        return new GridModel(8, 8);
    }

    private static PlacedItem Put(GridModel grid, int id, ItemDataSO data, int x, int y, int rotation = 0)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), rotation, data);
        Assert.IsTrue(grid.Place(item), $"배치 실패: id {id}");
        return item;
    }

    private static WeaponItemSO Weapon()
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
    }

    //오른쪽 칸에 +1 하나를 뿌리는 2칸(세로) 유물
    private static RelicItemSO PlusRight(RelicConditionType condition = RelicConditionType.NONE)
    {
        return TestSoFactory.WithRules(TestSoFactory.Relic(bar2, (new Vector2Int(1, 0), 1)), condition: condition);
    }

    private static int Headcount(GridModel grid, int weaponId)
    {
        return SynergyResolver.Resolve(grid, maxUnits).Get(weaponId).Headcount;
    }

    //배치 조건
    [Test]
    public void 회전_불가_유물은_회전_0에서만_놓인다()
    {
        GridModel grid = NewGrid();
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(wide3), rotationLocked: true);
        ItemShape shape = new(relic.ShapeCells);

        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(shape, new Vector2Int(3, 3), 0, relic).Type);
        Assert.AreEqual(PlaceCheckType.RULE_BLOCKED, grid.Check(shape, new Vector2Int(3, 3), 1, relic).Type);
        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(shape, new Vector2Int(3, 3), 1).Type, "data 없이는 조건을 보지 않는다");
    }

    [Test]
    public void 맨_아래_줄_유물은_가장_아래_칸이_0행일_때만_놓인다()
    {
        GridModel grid = NewGrid();
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(bar2), placement: RelicPlacementType.BOTTOM_ROW);
        ItemShape shape = new(relic.ShapeCells);

        Assert.IsTrue(grid.CanPlace(shape, new Vector2Int(4, 0), 0, relic));
        Assert.AreEqual(PlaceCheckType.RULE_BLOCKED, grid.Check(shape, new Vector2Int(4, 1), 0, relic).Type);
        Assert.IsFalse(grid.Place(new PlacedItem(1, shape, new Vector2Int(4, 1), 0, relic)));
    }

    [Test]
    public void 격자_밖과_잠김은_배치_조건보다_먼저_판정한다()
    {
        GridModel grid = NewGrid();
        grid.SetLocked(new Vector2Int(2, 3));
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(bar2), placement: RelicPlacementType.BOTTOM_ROW);
        ItemShape shape = new(relic.ShapeCells);

        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(shape, new Vector2Int(8, 3), 0, relic).Type);
        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(shape, new Vector2Int(2, 3), 0, relic).Type);
    }

    [Test]
    public void 자동_배치는_배치_조건을_지킨다()
    {
        //세로 3칸(0열 0~2행)만 비워 두면 가로 3칸은 회전해야만 들어간다
        GridModel grid = NewGrid();
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (x != 0 || y > 2) grid.SetLocked(new Vector2Int(x, y));
            }
        }
        RelicItemSO locked = TestSoFactory.WithRules(TestSoFactory.Relic(wide3), rotationLocked: true);
        RelicItemSO free = TestSoFactory.Relic(wide3);

        Assert.IsFalse(AutoPlacer.TryFind(grid, new ItemShape(locked.ShapeCells), out _, locked));
        Assert.IsTrue(AutoPlacer.TryFind(grid, new ItemShape(free.ShapeCells), out AutoPlacement placement, free));
        Assert.AreNotEqual(0, placement.Rotation);
    }

    [Test]
    public void 회전_불가_유물은_드래그_중_회전하지_않는다()
    {
        GridModel grid = NewGrid();
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(wide3), rotationLocked: true);
        Put(grid, 1, relic, 2, 2);
        LayoutSnapshot snapshot = new(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
        DragSession session = new(snapshot, 1, new Vector2Int(2, 2));

        session.Rotate();

        Assert.AreEqual(0, session.Rotation);
    }

    //발동 조건
    [Test]
    public void 벽_금지_유물은_가장자리에_닿으면_표식이_무효다()
    {
        GridModel inside = NewGrid();
        Put(inside, 1, Weapon(), 4, 3);
        Put(inside, 2, PlusRight(RelicConditionType.AVOID_WALL), 3, 3);

        GridModel wall = NewGrid();
        Put(wall, 1, Weapon(), 1, 0);
        Put(wall, 2, PlusRight(RelicConditionType.AVOID_WALL), 0, 0);

        Assert.AreEqual(2, Headcount(inside, 1));
        Assert.AreEqual(1, Headcount(wall, 1));
    }

    [Test]
    public void 벽_필수_유물은_가장자리에_닿아야_발동한다()
    {
        GridModel inside = NewGrid();
        Put(inside, 1, Weapon(), 4, 3);
        Put(inside, 2, PlusRight(RelicConditionType.TOUCH_WALL), 3, 3);

        GridModel top = NewGrid();
        Put(top, 1, Weapon(), 4, 6);
        Put(top, 2, PlusRight(RelicConditionType.TOUCH_WALL), 3, 6);

        Assert.AreEqual(1, Headcount(inside, 1));
        Assert.AreEqual(2, Headcount(top, 1), "칸 (3,7)이 위쪽 가장자리");
    }

    [Test]
    public void 고립_유물은_주변_8칸에_다른_유물이_있으면_무효다()
    {
        GridModel alone = NewGrid();
        Put(alone, 1, Weapon(), 4, 3);
        Put(alone, 2, PlusRight(RelicConditionType.ISOLATED), 3, 3);
        Put(alone, 3, TestSoFactory.Relic(cell1), 1, 1);

        GridModel diagonal = NewGrid();
        Put(diagonal, 1, Weapon(), 4, 3);
        Put(diagonal, 2, PlusRight(RelicConditionType.ISOLATED), 3, 3);
        Put(diagonal, 3, TestSoFactory.Relic(cell1), 2, 5);

        GridModel weaponNear = NewGrid();
        Put(weaponNear, 1, Weapon(), 4, 3);
        Put(weaponNear, 2, PlusRight(RelicConditionType.ISOLATED), 3, 3);
        Put(weaponNear, 3, Weapon(), 2, 3);

        Assert.AreEqual(2, Headcount(alone, 1), "두 칸 떨어진 유물은 상관없음");
        Assert.AreEqual(1, Headcount(diagonal, 1), "대각선도 주변 8칸");
        Assert.AreEqual(2, Headcount(weaponNear, 1), "유물이 아닌 아이템은 상관없음");
    }

    [Test]
    public void 조건이_깨진_유물의_미리보기_표식은_효과_없음으로_표시된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(), 1, 3);
        Put(grid, 2, PlusRight(RelicConditionType.AVOID_WALL), 3, 3);
        LayoutSnapshot snapshot = new(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
        DragSession session = new(snapshot, 2, new Vector2Int(3, 3));

        PlacementPreview preview = session.Preview(new Vector2Int(0, 3), null, maxUnits, null);

        Assert.AreEqual(1, preview.Markers.Count);
        Assert.IsFalse(preview.Markers[0].HitsWeapon);
    }

    //표식 값
    [Test]
    public void 표식_값_2와_3도_그대로_합산한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(), 4, 4);
        Put(grid, 2, TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 3)), 3, 4);
        Put(grid, 3, TestSoFactory.Relic(cell1, (new Vector2Int(-1, 0), -2)), 5, 4);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(2, result.RawHeadcount);
        Assert.AreEqual(2, result.Headcount);
    }

    //빙고
    [Test]
    public void 빙고_제외_유물이_덮은_줄은_완성되지_않는다()
    {
        GridModel grid = NewGrid();
        RelicItemSO gift = TestSoFactory.WithRules(TestSoFactory.Relic(cell1), excludeFromBingo: true);
        Put(grid, 1, gift, 0, 0);
        for (int x = 1; x < 8; x++) Put(grid, 10 + x, TestSoFactory.Relic(cell1), x, 0);

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid);

        Assert.AreEqual(0, lines.Count);
    }

    //등급
    [Test]
    public void 유물_개체는_넘긴_등급을_무시하고_SO_등급을_쓴다()
    {
        RelicItemSO relic = TestSoFactory.WithRules(TestSoFactory.Relic(bar2), RarityType.EPIC);

        ItemInstance item = new(1, relic, null, RarityType.COMMON);

        Assert.AreEqual(RarityType.EPIC, item.Rarity);
    }
}
