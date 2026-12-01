using NUnit.Framework;
using UnityEngine;

//F10a AutoPlacer 검증. 행 우선 탐색, 점유·잠긴 칸 건너뜀, 회전 순서(기본 방향 우선), 실패, 격자 불변을 확인한다.
public class AutoPlacerTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] bar3 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) };

    private static ItemShape Shape(Vector2Int[] cells)
    {
        return new ItemShape(cells);
    }

    private static void Fill(GridModel grid, int id, int x, int y)
    {
        Assert.IsTrue(grid.Place(new PlacedItem(id, Shape(cell1), new Vector2Int(x, y), 0, null)));
    }

    [Test]
    public void 빈_격자에서는_0_0_회전_0이다()
    {
        GridModel grid = new(8, 8);

        Assert.IsTrue(AutoPlacer.TryFind(grid, Shape(cell1), out AutoPlacement placement));

        Assert.AreEqual(new Vector2Int(0, 0), placement.Position);
        Assert.AreEqual(0, placement.Rotation);
    }

    [Test]
    public void 점유된_칸을_건너뛰고_행_우선으로_다음_칸을_찾는다()
    {
        GridModel grid = new(8, 8);
        Fill(grid, 1, 0, 0);
        Fill(grid, 2, 1, 0);

        AutoPlacer.TryFind(grid, Shape(cell1), out AutoPlacement placement);

        Assert.AreEqual(new Vector2Int(2, 0), placement.Position);
    }

    [Test]
    public void 한_행이_차면_위_행으로_올라간다()
    {
        GridModel grid = new(3, 3);
        Fill(grid, 1, 0, 0);
        Fill(grid, 2, 1, 0);
        Fill(grid, 3, 2, 0);

        AutoPlacer.TryFind(grid, Shape(cell1), out AutoPlacement placement);

        Assert.AreEqual(new Vector2Int(0, 1), placement.Position);
    }

    [Test]
    public void 잠긴_칸은_건너뛴다()
    {
        GridModel grid = new(8, 8);
        grid.SetLocked(new Vector2Int(0, 0));

        AutoPlacer.TryFind(grid, Shape(cell1), out AutoPlacement placement);

        Assert.AreEqual(new Vector2Int(1, 0), placement.Position);
    }

    [Test]
    public void 회전_0이_들어가면_가까운_회전_90보다_회전_0이_우선이다()
    {
        //세로 3칸 막대: 3×3 격자에서 (0,0)~(0,2)가 막혀 있고, 가로로 누이면 (0,0)부터 들어가지만 회전 0은 (1,0)에 들어간다
        GridModel grid = new(3, 3);
        Fill(grid, 1, 0, 0);

        AutoPlacer.TryFind(grid, Shape(bar3), out AutoPlacement placement);

        Assert.AreEqual(0, placement.Rotation);
        Assert.AreEqual(new Vector2Int(1, 0), placement.Position);
    }

    [Test]
    public void 회전_0이_어디에도_안_들어가면_회전_90으로_찾는다()
    {
        //높이 2짜리 격자엔 세로 3칸 막대가 안 들어가지만 가로(회전 90)로는 들어간다
        GridModel grid = new(3, 2);

        Assert.IsTrue(AutoPlacer.TryFind(grid, Shape(bar3), out AutoPlacement placement));

        Assert.AreEqual(1, placement.Rotation);
        Assert.IsTrue(grid.CanPlace(Shape(bar3), placement.Position, placement.Rotation));
    }

    [Test]
    public void 어디에도_안_들어가면_false다()
    {
        GridModel grid = new(2, 2);

        Assert.IsFalse(AutoPlacer.TryFind(grid, Shape(bar3), out _));
    }

    [Test]
    public void 탐색해도_기존_격자는_바뀌지_않는다()
    {
        GridModel grid = new(8, 8);
        Fill(grid, 1, 0, 0);

        AutoPlacer.TryFind(grid, Shape(cell1), out _);

        Assert.AreEqual(1, grid.Items.Count);
        Assert.IsNull(grid.GetItemAt(new Vector2Int(1, 0)));
    }
}
