using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ItemShapeTests
{
    private static ItemShape Bar(int length)
    {
        List<Vector2Int> cells = new();
        for (int y = 0; y < length; y++) cells.Add(new Vector2Int(0, y));
        return new ItemShape(cells);
    }

    private static ItemShape LShape()
    {
        return new ItemShape(new[]
        {
            new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(1, 0)
        });
    }

    private static ItemShape Cross()
    {
        return new ItemShape(new[]
        {
            new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1),
            new Vector2Int(2, 1), new Vector2Int(1, 2)
        });
    }

    [Test]
    public void 세로_막대는_회전0과180에서_세로_90과270에서_가로()
    {
        ItemShape bar = Bar(5);

        Assert.AreEqual(new Vector2Int(1, 5), bar.GetSize(0));
        Assert.AreEqual(new Vector2Int(5, 1), bar.GetSize(1));
        Assert.AreEqual(new Vector2Int(1, 5), bar.GetSize(2));
        Assert.AreEqual(new Vector2Int(5, 1), bar.GetSize(3));
    }

    [Test]
    public void 회전해도_최소_좌표는_항상_0이다()
    {
        ItemShape shape = LShape();

        for (int rotation = 0; rotation < 4; rotation++)
        {
            Vector2Int[] cells = shape.GetCells(rotation);
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            foreach (Vector2Int cell in cells)
            {
                minX = Mathf.Min(minX, cell.x);
                minY = Mathf.Min(minY, cell.y);
            }
            Assert.AreEqual(0, minX, $"회전 {rotation} minX");
            Assert.AreEqual(0, minY, $"회전 {rotation} minY");
        }
    }

    [Test]
    public void L자_시계_방향_90도_회전_결과가_맞다()
    {
        HashSet<Vector2Int> expected = new()
        {
            new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1)
        };

        HashSet<Vector2Int> actual = new(LShape().GetCells(1));

        Assert.IsTrue(expected.SetEquals(actual));
    }

    [Test]
    public void 십자_모양은_네_방향_모두_같은_셀_집합이다()
    {
        ItemShape cross = Cross();
        HashSet<Vector2Int> baseSet = new(cross.GetCells(0));

        for (int rotation = 1; rotation < 4; rotation++)
        {
            Assert.IsTrue(baseSet.SetEquals(cross.GetCells(rotation)), $"회전 {rotation}");
        }
    }

    [Test]
    public void 네_번_회전하면_원래_모양이고_음수_회전도_정규화된다()
    {
        ItemShape shape = LShape();
        HashSet<Vector2Int> baseSet = new(shape.GetCells(0));

        Assert.IsTrue(baseSet.SetEquals(shape.GetCells(4)));
        Assert.IsTrue(new HashSet<Vector2Int>(shape.GetCells(3)).SetEquals(shape.GetCells(-1)));
    }

    [Test]
    public void 빈_모양은_생성할_수_없다()
    {
        Assert.Throws<ArgumentException>(() => new ItemShape(new List<Vector2Int>()));
    }

    [Test]
    public void 중복_셀이_있으면_생성할_수_없다()
    {
        Assert.Throws<ArgumentException>(() =>
            new ItemShape(new[] { new Vector2Int(0, 0), new Vector2Int(0, 0) }));
    }
}
