using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GridModelTests
{
    private static ItemShape Bar(int length)
    {
        List<Vector2Int> cells = new();
        for (int y = 0; y < length; y++) cells.Add(new Vector2Int(0, y));
        return new ItemShape(cells);
    }

    private static PlacedItem Item(int id, ItemShape shape, int x, int y, int rotation = 0)
    {
        return new PlacedItem(id, shape, new Vector2Int(x, y), rotation);
    }

    private static GridModel NewGrid()
    {
        return new GridModel(8, 8);
    }

    [Test]
    public void 빈_격자_안쪽_배치는_VALID이다()
    {
        GridModel grid = NewGrid();

        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(Bar(1), new Vector2Int(3, 3), 0).Type);
        Assert.IsTrue(grid.CanPlace(Bar(1), new Vector2Int(3, 3), 0));
    }

    [Test]
    public void 격자_경계를_벗어나면_OUT_OF_BOUNDS이다()
    {
        GridModel grid = NewGrid();
        ItemShape one = Bar(1);

        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(one, new Vector2Int(8, 0), 0).Type);
        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(one, new Vector2Int(-1, 0), 0).Type);
        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(one, new Vector2Int(0, 8), 0).Type);
        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(one, new Vector2Int(0, -1), 0).Type);
    }

    [Test]
    public void 경계에_딱_맞으면_VALID이다()
    {
        GridModel grid = NewGrid();

        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(Bar(1), new Vector2Int(7, 7), 0).Type);
        Assert.AreEqual(PlaceCheckType.VALID, grid.Check(Bar(5), new Vector2Int(0, 3), 0).Type);
        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(Bar(5), new Vector2Int(0, 4), 0).Type);
    }

    [Test]
    public void 잠긴_칸과_겹치면_LOCKED이다()
    {
        GridModel grid = NewGrid();
        grid.SetLocked(new Vector2Int(2, 2));

        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(Bar(1), new Vector2Int(2, 2), 0).Type);
        Assert.AreEqual(PlaceCheckType.LOCKED, grid.Check(Bar(3), new Vector2Int(2, 0), 0).Type);
        Assert.IsTrue(grid.IsLocked(new Vector2Int(2, 2)));
    }

    [Test]
    public void 격자_밖은_잠긴_칸보다_우선한다()
    {
        GridModel grid = NewGrid();
        grid.SetLocked(new Vector2Int(2, 7));

        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, grid.Check(Bar(3), new Vector2Int(2, 6), 0).Type);
    }

    [Test]
    public void 아이템_하나와_겹치면_REPLACE이고_겹친_아이템을_돌려준다()
    {
        GridModel grid = NewGrid();
        PlacedItem a = Item(1, Bar(1), 1, 1);
        grid.Place(a);

        PlaceCheckResult result = grid.Check(Bar(1), new Vector2Int(1, 1), 0);

        Assert.AreEqual(PlaceCheckType.REPLACE, result.Type);
        Assert.AreSame(a, result.Overlapped);
        Assert.IsTrue(grid.CanReplace(Bar(1), new Vector2Int(1, 1), 0));
        Assert.IsFalse(grid.CanPlace(Bar(1), new Vector2Int(1, 1), 0));
    }

    [Test]
    public void 아이템_둘과_겹치면_OVERLAP이다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(1), 1, 1));
        grid.Place(Item(2, Bar(1), 2, 1));

        PlaceCheckResult result = grid.Check(Bar(2), new Vector2Int(1, 1), 1);

        Assert.AreEqual(PlaceCheckType.OVERLAP, result.Type);
    }

    [Test]
    public void 같은_아이템에_여러_칸_겹쳐도_REPLACE이다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(3), 0, 0));

        PlaceCheckResult result = grid.Check(Bar(2), new Vector2Int(0, 1), 0);

        Assert.AreEqual(PlaceCheckType.REPLACE, result.Type);
        Assert.AreEqual(1, result.Overlapped.InstanceId);
    }

    [Test]
    public void 회전한_아이템의_점유_셀이_맞다()
    {
        GridModel grid = NewGrid();
        PlacedItem item = Item(1, Bar(3), 2, 2, 1);

        Assert.IsTrue(grid.Place(item));

        Assert.AreSame(item, grid.GetItemAt(new Vector2Int(2, 2)));
        Assert.AreSame(item, grid.GetItemAt(new Vector2Int(3, 2)));
        Assert.AreSame(item, grid.GetItemAt(new Vector2Int(4, 2)));
        Assert.IsNull(grid.GetItemAt(new Vector2Int(2, 3)));
    }

    [Test]
    public void Remove하면_빈칸으로_돌아간다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(2), 0, 0));

        PlacedItem removed = grid.Remove(1);

        Assert.IsNotNull(removed);
        Assert.IsFalse(grid.IsOccupied(new Vector2Int(0, 0)));
        Assert.IsTrue(grid.CanPlace(Bar(2), new Vector2Int(0, 0), 0));
        Assert.IsNull(grid.Remove(1));
    }

    [Test]
    public void 같은_InstanceId는_중복_배치할_수_없다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(1), 0, 0));

        Assert.IsFalse(grid.Place(Item(1, Bar(1), 5, 5)));
    }

    [Test]
    public void 유효하지_않은_배치는_false이다()
    {
        GridModel grid = NewGrid();

        Assert.IsFalse(grid.Place(Item(1, Bar(1), 8, 8)));
        Assert.AreEqual(0, grid.Items.Count);
    }

    [Test]
    public void Replace는_기존_아이템을_제거하고_반환한다()
    {
        GridModel grid = NewGrid();
        PlacedItem old = Item(1, Bar(1), 3, 3);
        grid.Place(old);
        PlacedItem incoming = Item(2, Bar(2), 3, 3);

        PlacedItem removed = grid.Replace(incoming);

        Assert.AreSame(old, removed);
        Assert.AreSame(incoming, grid.GetItemAt(new Vector2Int(3, 3)));
        Assert.AreSame(incoming, grid.GetItemAt(new Vector2Int(3, 4)));
        Assert.AreEqual(1, grid.Items.Count);
    }

    [Test]
    public void REPLACE가_아니면_Replace는_null이다()
    {
        GridModel grid = NewGrid();

        Assert.IsNull(grid.Replace(Item(1, Bar(1), 0, 0)));
        Assert.AreEqual(0, grid.Items.Count);
    }

    [Test]
    public void Clone은_원본과_독립적이다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(2), 0, 0));
        GridModel copy = grid.Clone();

        copy.Place(Item(2, Bar(1), 5, 5));
        copy.Remove(1);

        Assert.AreEqual(1, grid.Items.Count);
        Assert.IsTrue(grid.IsOccupied(new Vector2Int(0, 0)));
        Assert.IsFalse(grid.IsOccupied(new Vector2Int(5, 5)));
        Assert.AreEqual(1, copy.Items.Count);
    }

    [Test]
    public void 복제본에서_아이템을_빼면_같은_자리가_VALID이다()
    {
        GridModel grid = NewGrid();
        grid.Place(Item(1, Bar(3), 2, 2));
        Assert.AreEqual(PlaceCheckType.REPLACE, grid.Check(Bar(3), new Vector2Int(2, 2), 0).Type);

        GridModel preview = grid.Clone();
        preview.Remove(1);

        Assert.AreEqual(PlaceCheckType.VALID, preview.Check(Bar(3), new Vector2Int(2, 2), 0).Type);
    }

    [Test]
    public void Clone은_잠긴_칸을_유지한다()
    {
        GridModel grid = NewGrid();
        grid.SetLocked(new Vector2Int(4, 4));

        GridModel copy = grid.Clone();

        Assert.IsTrue(copy.IsLocked(new Vector2Int(4, 4)));
    }

    [Test]
    public void 격자를_가득_채우면_어떤_위치도_VALID가_아니다()
    {
        GridModel grid = NewGrid();
        int id = 0;
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Assert.IsTrue(grid.Place(Item(id++, Bar(1), x, y)));
            }
        }

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Assert.IsFalse(grid.CanPlace(Bar(1), new Vector2Int(x, y), 0));
            }
        }
    }
}
