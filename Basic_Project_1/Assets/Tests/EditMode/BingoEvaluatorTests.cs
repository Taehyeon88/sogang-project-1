using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F04 빙고 검증. 18줄 판정, 잠긴 칸 취급, 비정사각형, 줄 수별 버프, 기획서 예시(12×1.25=15) 통합을 확인한다.
public class BingoEvaluatorTests
{
    private const float delta = 0.0001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private int nextId;

    [SetUp]
    public void SetUp()
    {
        nextId = 1000;
    }

    private static GridModel NewGrid()
    {
        return new GridModel(8, 8);
    }

    private static BingoRuleSO StandardRule()
    {
        return TestSoFactory.BingoRule(
            new[]
            {
                (1, new[] { (StatType.ATTACK, 5f) }),
                (2, new[] { (StatType.ATTACK, 10f) }),
                (3, new[] { (StatType.ATTACK, 15f), (StatType.ATTACK_SPEED, 5f) }),
                (4, new[] { (StatType.ATTACK, 20f), (StatType.ATTACK_SPEED, 10f) })
            },
            (StatType.ATTACK, 5f));
    }

    private void Fill(GridModel grid, IEnumerable<Vector2Int> cells)
    {
        ItemShape one = new(cell1);
        foreach (Vector2Int cell in cells)
        {
            if (grid.IsOccupied(cell)) continue;
            Assert.IsTrue(grid.Place(new PlacedItem(nextId++, one, cell, 0)));
        }
    }

    private static List<Vector2Int> Row(int y, int width = 8)
    {
        List<Vector2Int> cells = new();
        for (int x = 0; x < width; x++) cells.Add(new Vector2Int(x, y));
        return cells;
    }

    private static List<Vector2Int> Column(int x, int height = 8)
    {
        List<Vector2Int> cells = new();
        for (int y = 0; y < height; y++) cells.Add(new Vector2Int(x, y));
        return cells;
    }

    private static float PercentOf(IReadOnlyList<StatBuff> buffs, StatType stat)
    {
        foreach (StatBuff buff in buffs)
        {
            if (buff.Stat == stat) return buff.Percent;
        }
        return 0f;
    }

    //판정
    [Test]
    public void 빈_격자는_0줄이다()
    {
        Assert.AreEqual(0, BingoEvaluator.FindCompletedLines(NewGrid()).Count);
    }

    [Test]
    public void 가로_한_줄이_완성된다()
    {
        GridModel grid = NewGrid();
        Fill(grid, Row(3));

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid);

        Assert.AreEqual(1, lines.Count);
        Assert.AreEqual(BingoLineType.ROW, lines[0].Type);
        Assert.AreEqual(3, lines[0].Index);
        Assert.AreEqual(8, lines[0].Cells.Count);
    }

    [Test]
    public void 세로_한_줄이_완성된다()
    {
        GridModel grid = NewGrid();
        Fill(grid, Column(5));

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid);

        Assert.AreEqual(1, lines.Count);
        Assert.AreEqual(BingoLineType.COLUMN, lines[0].Type);
        Assert.AreEqual(5, lines[0].Index);
    }

    [Test]
    public void 두_대각선이_각각_완성된다()
    {
        GridModel main = NewGrid();
        GridModel anti = NewGrid();
        for (int i = 0; i < 8; i++)
        {
            Fill(main, new[] { new Vector2Int(i, i) });
            Fill(anti, new[] { new Vector2Int(i, 7 - i) });
        }

        List<BingoLine> mainLines = BingoEvaluator.FindCompletedLines(main);
        List<BingoLine> antiLines = BingoEvaluator.FindCompletedLines(anti);

        Assert.AreEqual(1, mainLines.Count);
        Assert.AreEqual(BingoLineType.DIAGONAL, mainLines[0].Type);
        Assert.AreEqual(0, mainLines[0].Index);
        Assert.AreEqual(1, antiLines.Count);
        Assert.AreEqual(BingoLineType.DIAGONAL, antiLines[0].Type);
        Assert.AreEqual(1, antiLines[0].Index);
    }

    [Test]
    public void 한_칸이라도_비면_완성되지_않는다()
    {
        GridModel grid = NewGrid();
        List<Vector2Int> row = Row(0);
        row.RemoveAt(4);
        Fill(grid, row);

        Assert.AreEqual(0, BingoEvaluator.FindCompletedLines(grid).Count);
    }

    [Test]
    public void 잠긴_칸은_채워진_것으로_본다()
    {
        GridModel grid = NewGrid();
        List<Vector2Int> row = Row(2);
        grid.SetLocked(row[0]);
        grid.SetLocked(row[7]);
        row.RemoveAt(7);
        row.RemoveAt(0);
        Fill(grid, row);

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid);

        Assert.AreEqual(1, lines.Count);
        Assert.AreEqual(BingoLineType.ROW, lines[0].Type);
    }

    [Test]
    public void 교차한_가로와_세로는_각각_센다()
    {
        GridModel grid = NewGrid();
        Fill(grid, Row(0));
        Fill(grid, Column(0));

        Assert.AreEqual(2, BingoEvaluator.FindCompletedLines(grid).Count);
    }

    [Test]
    public void 격자를_가득_채우면_18줄이다()
    {
        GridModel grid = NewGrid();
        for (int y = 0; y < 8; y++) Fill(grid, Row(y));

        Assert.AreEqual(18, BingoEvaluator.FindCompletedLines(grid).Count);
    }

    [Test]
    public void 비정사각형은_대각선_없이_가로_세로만_센다()
    {
        GridModel grid = new(4, 3);
        for (int y = 0; y < 3; y++) Fill(grid, Row(y, 4));

        List<BingoLine> lines = BingoEvaluator.FindCompletedLines(grid);

        Assert.AreEqual(7, lines.Count);
        foreach (BingoLine line in lines) Assert.AreNotEqual(BingoLineType.DIAGONAL, line.Type);
    }

    [Test]
    public void 아이템_종류와_상관없이_점유면_채워진_것이다()
    {
        GridModel grid = NewGrid();
        grid.Place(new PlacedItem(1, new ItemShape(square2), new Vector2Int(0, 0), 0));
        Fill(grid, Row(0));

        Assert.AreEqual(1, BingoEvaluator.FindCompletedLines(grid).Count);
    }

    //버프
    [Test]
    public void 줄_수별_버프가_기획서_초안과_같다()
    {
        BingoRuleSO rule = StandardRule();

        Assert.AreEqual(0, BingoEvaluator.GetBuffs(0, rule).Count);

        Assert.AreEqual(5f, PercentOf(BingoEvaluator.GetBuffs(1, rule), StatType.ATTACK), delta);
        Assert.AreEqual(10f, PercentOf(BingoEvaluator.GetBuffs(2, rule), StatType.ATTACK), delta);

        IReadOnlyList<StatBuff> three = BingoEvaluator.GetBuffs(3, rule);
        Assert.AreEqual(15f, PercentOf(three, StatType.ATTACK), delta);
        Assert.AreEqual(5f, PercentOf(three, StatType.ATTACK_SPEED), delta);

        IReadOnlyList<StatBuff> four = BingoEvaluator.GetBuffs(4, rule);
        Assert.AreEqual(20f, PercentOf(four, StatType.ATTACK), delta);
        Assert.AreEqual(10f, PercentOf(four, StatType.ATTACK_SPEED), delta);
    }

    [Test]
    public void 다섯_줄_이상은_초과_줄당_공격력이_더해진다()
    {
        BingoRuleSO rule = StandardRule();

        IReadOnlyList<StatBuff> five = BingoEvaluator.GetBuffs(5, rule);
        IReadOnlyList<StatBuff> seven = BingoEvaluator.GetBuffs(7, rule);

        Assert.AreEqual(25f, PercentOf(five, StatType.ATTACK), delta);
        Assert.AreEqual(10f, PercentOf(five, StatType.ATTACK_SPEED), delta);
        Assert.AreEqual(35f, PercentOf(seven, StatType.ATTACK), delta);
        Assert.AreEqual(10f, PercentOf(seven, StatType.ATTACK_SPEED), delta);
    }

    [Test]
    public void 단계가_정렬되지_않아도_같은_결과다()
    {
        BingoRuleSO shuffled = TestSoFactory.BingoRule(
            new[]
            {
                (3, new[] { (StatType.ATTACK, 15f), (StatType.ATTACK_SPEED, 5f) }),
                (1, new[] { (StatType.ATTACK, 5f) }),
                (4, new[] { (StatType.ATTACK, 20f), (StatType.ATTACK_SPEED, 10f) }),
                (2, new[] { (StatType.ATTACK, 10f) })
            },
            (StatType.ATTACK, 5f));

        Assert.AreEqual(10f, PercentOf(BingoEvaluator.GetBuffs(2, shuffled), StatType.ATTACK), delta);
        Assert.AreEqual(25f, PercentOf(BingoEvaluator.GetBuffs(5, shuffled), StatType.ATTACK), delta);
    }

    [Test]
    public void 규칙이_비어_있거나_없으면_버프가_없다()
    {
        BingoRuleSO empty = TestSoFactory.BingoRule(new (int, (StatType, float)[])[0]);

        Assert.AreEqual(0, BingoEvaluator.GetBuffs(3, empty).Count);
        Assert.AreEqual(0, BingoEvaluator.GetBuffs(3, null).Count);
    }

    [Test]
    public void 첫_단계_줄_수보다_적으면_버프가_없다()
    {
        BingoRuleSO rule = TestSoFactory.BingoRule(
            new[] { (2, new[] { (StatType.ATTACK, 10f) }) });

        Assert.AreEqual(0, BingoEvaluator.GetBuffs(1, rule).Count);
    }

    //통합
    [Test]
    public void 빙고_두_줄과_기수를_합산하면_기획서_예시_15가_된다()
    {
        GridModel grid = NewGrid();
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        grid.Place(new PlacedItem(1, new ItemShape(bow.ShapeCells), new Vector2Int(3, 3), 0, bow));
        grid.Place(new PlacedItem(2, new ItemShape(banner.ShapeCells), new Vector2Int(2, 3), 0, banner));
        Fill(grid, Row(0));
        Fill(grid, Row(1));

        BingoResult bingo = BingoEvaluator.Evaluate(grid, StandardRule());
        WeaponSynergy result = SynergyResolver.Resolve(grid, 4, bingo.Buffs).Get(1);

        Assert.AreEqual(2, bingo.Count);
        Assert.AreEqual(15f, result.FinalStats.Attack, delta);
    }
}
