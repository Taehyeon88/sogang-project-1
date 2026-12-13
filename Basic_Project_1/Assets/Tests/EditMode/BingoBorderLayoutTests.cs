using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F24 BingoBorderLayout 검증. 가로·세로 줄은 줄 전체를 감싸는 사각형, 대각선 줄은 칸 중심을 따라 ±45° 기울인 사각형(두께 한 칸)으로 중심·크기·각도가 나오는지 8×8과 작은 격자에서 확인한다.
public class BingoBorderLayoutTests
{
    private const float cell = 80f;
    private const float pitch = 84f;
    private const float delta = 0.01f;

    private static Vector2 Center(Vector2Int c)
    {
        return new Vector2(c.x * pitch + cell * 0.5f, c.y * pitch + cell * 0.5f);
    }

    private static BingoLine Line(BingoLineType type, params Vector2Int[] cells)
    {
        return new BingoLine(type, 0, new List<Vector2Int>(cells));
    }

    private static Vector2Int[] Row(int y, int width)
    {
        Vector2Int[] cells = new Vector2Int[width];
        for (int x = 0; x < width; x++) cells[x] = new Vector2Int(x, y);
        return cells;
    }

    private static Vector2Int[] Main(int n)
    {
        Vector2Int[] cells = new Vector2Int[n];
        for (int i = 0; i < n; i++) cells[i] = new Vector2Int(i, i);
        return cells;
    }

    private static Vector2Int[] Anti(int n)
    {
        Vector2Int[] cells = new Vector2Int[n];
        for (int i = 0; i < n; i++) cells[i] = new Vector2Int(i, n - 1 - i);
        return cells;
    }

    [Test]
    public void 가로_줄은_줄_전체를_한_칸_두께로_감싼다()
    {
        BorderRect rect = BingoBorderLayout.Compute(Line(BingoLineType.ROW, Row(2, 8)), Center, cell);

        Assert.AreEqual(334f, rect.Center.x, delta);
        Assert.AreEqual(2 * pitch + 40f, rect.Center.y, delta);
        Assert.AreEqual(7 * pitch + cell, rect.Size.x, delta);
        Assert.AreEqual(cell, rect.Size.y, delta);
        Assert.AreEqual(0f, rect.AngleDegrees, delta);
    }

    [Test]
    public void 세로_줄은_줄_전체를_한_칸_폭으로_감싼다()
    {
        Vector2Int[] cells = new Vector2Int[8];
        for (int y = 0; y < 8; y++) cells[y] = new Vector2Int(3, y);

        BorderRect rect = BingoBorderLayout.Compute(Line(BingoLineType.COLUMN, cells), Center, cell);

        Assert.AreEqual(3 * pitch + 40f, rect.Center.x, delta);
        Assert.AreEqual(334f, rect.Center.y, delta);
        Assert.AreEqual(cell, rect.Size.x, delta);
        Assert.AreEqual(7 * pitch + cell, rect.Size.y, delta);
        Assert.AreEqual(0f, rect.AngleDegrees, delta);
    }

    [Test]
    public void 주_대각선은_45도로_기울고_길이는_중심_거리에_한_칸을_더한다()
    {
        BorderRect rect = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, Main(8)), Center, cell);

        Assert.AreEqual(334f, rect.Center.x, delta);
        Assert.AreEqual(334f, rect.Center.y, delta);
        Assert.AreEqual(7 * pitch * Mathf.Sqrt(2f) + cell, rect.Size.x, delta);
        Assert.AreEqual(cell, rect.Size.y, delta);
        Assert.AreEqual(45f, rect.AngleDegrees, delta);
    }

    [Test]
    public void 반대_대각선은_마이너스_45도다()
    {
        BorderRect rect = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, Anti(8)), Center, cell);

        Assert.AreEqual(334f, rect.Center.x, delta);
        Assert.AreEqual(334f, rect.Center.y, delta);
        Assert.AreEqual(7 * pitch * Mathf.Sqrt(2f) + cell, rect.Size.x, delta);
        Assert.AreEqual(-45f, rect.AngleDegrees, delta);
    }

    [Test]
    public void 줄_안_칸_순서가_뒤집혀도_결과가_같다()
    {
        Vector2Int[] reversed = Anti(8);
        System.Array.Reverse(reversed);

        BorderRect a = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, Anti(8)), Center, cell);
        BorderRect b = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, reversed), Center, cell);

        Assert.AreEqual(a.AngleDegrees, b.AngleDegrees, delta);
        Assert.AreEqual(a.Size.x, b.Size.x, delta);
        Assert.AreEqual(a.Center.x, b.Center.x, delta);
    }

    [Test]
    public void 작은_격자의_줄도_같은_규칙이다()
    {
        BorderRect row = BingoBorderLayout.Compute(Line(BingoLineType.ROW, Row(0, 4)), Center, cell);
        BorderRect diag = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, Main(4)), Center, cell);

        Assert.AreEqual(3 * pitch + cell, row.Size.x, delta);
        Assert.AreEqual(3 * pitch * 0.5f + 40f, row.Center.x, delta);
        Assert.AreEqual(3 * pitch * Mathf.Sqrt(2f) + cell, diag.Size.x, delta);
        Assert.AreEqual(3 * pitch * 0.5f + 40f, diag.Center.y, delta);
        Assert.AreEqual(45f, diag.AngleDegrees, delta);
    }

    [Test]
    public void 칸_하나짜리_줄과_빈_줄은_한_칸_크기_또는_빈_사각형이다()
    {
        BorderRect single = BingoBorderLayout.Compute(Line(BingoLineType.DIAGONAL, new Vector2Int(0, 0)), Center, cell);
        BorderRect empty = BingoBorderLayout.Compute(Line(BingoLineType.ROW), Center, cell);

        Assert.AreEqual(cell, single.Size.x, delta);
        Assert.AreEqual(0f, single.AngleDegrees, delta);
        Assert.AreEqual(Vector2.zero, empty.Size);
    }
}
