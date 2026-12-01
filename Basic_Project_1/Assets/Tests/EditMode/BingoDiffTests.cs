using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F12 BingoDiff 검증. 새로 완성된 줄만 골라내는지, 같은 줄 유지·줄 감소·이전 없음을 확인한다.
public class BingoDiffTests
{
    private static BingoLine Line(BingoLineType type, int index)
    {
        return new BingoLine(type, index, new List<Vector2Int> { new Vector2Int(0, index) });
    }

    [Test]
    public void 이전에_없던_줄만_새_줄이다()
    {
        List<BingoLine> previous = new() { Line(BingoLineType.ROW, 0) };
        List<BingoLine> current = new() { Line(BingoLineType.ROW, 0), Line(BingoLineType.ROW, 1), Line(BingoLineType.COLUMN, 0) };

        List<BingoLine> result = BingoDiff.NewLines(previous, current);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(BingoLineType.ROW, result[0].Type);
        Assert.AreEqual(1, result[0].Index);
        Assert.AreEqual(BingoLineType.COLUMN, result[1].Type);
    }

    [Test]
    public void 같은_줄이_유지되면_새_줄이_없다()
    {
        List<BingoLine> lines = new() { Line(BingoLineType.ROW, 2) };

        Assert.AreEqual(0, BingoDiff.NewLines(lines, new List<BingoLine> { Line(BingoLineType.ROW, 2) }).Count);
    }

    [Test]
    public void 줄이_사라지기만_하면_새_줄이_없다()
    {
        List<BingoLine> previous = new() { Line(BingoLineType.ROW, 0), Line(BingoLineType.ROW, 1) };

        Assert.AreEqual(0, BingoDiff.NewLines(previous, new List<BingoLine>()).Count);
    }

    [Test]
    public void 종류가_다르면_번호가_같아도_다른_줄이다()
    {
        List<BingoLine> previous = new() { Line(BingoLineType.ROW, 0) };

        List<BingoLine> result = BingoDiff.NewLines(previous, new List<BingoLine> { Line(BingoLineType.COLUMN, 0) });

        Assert.AreEqual(1, result.Count);
    }

    [Test]
    public void 이전이_null이면_모든_줄이_새_줄이다()
    {
        List<BingoLine> current = new() { Line(BingoLineType.ROW, 0), Line(BingoLineType.DIAGONAL, 0) };

        Assert.AreEqual(2, BingoDiff.NewLines(null, current).Count);
    }
}
