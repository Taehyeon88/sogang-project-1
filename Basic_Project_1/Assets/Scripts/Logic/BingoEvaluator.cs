using System;
using System.Collections.Generic;
using UnityEngine;

//빙고 판정기. 가로·세로·대각선 중 모든 셀이 점유/잠김인 줄을 찾고(빙고 제외 유물 칸은 빈칸으로 본다), 줄 수에 맞는 전체 % 버프를 계산한다.
public static class BingoEvaluator
{
    //Publics
    public static BingoResult Evaluate(GridModel grid, BingoRuleSO rule)
    {
        List<BingoLine> lines = FindCompletedLines(grid);
        return new BingoResult(lines, GetBuffs(lines.Count, rule));
    }

    public static List<BingoLine> FindCompletedLines(GridModel grid)
    {
        List<BingoLine> result = new();

        for (int y = 0; y < grid.Height; y++)
        {
            List<Vector2Int> cells = new();
            for (int x = 0; x < grid.Width; x++) cells.Add(new Vector2Int(x, y));
            AddIfComplete(grid, result, BingoLineType.ROW, y, cells);
        }

        for (int x = 0; x < grid.Width; x++)
        {
            List<Vector2Int> cells = new();
            for (int y = 0; y < grid.Height; y++) cells.Add(new Vector2Int(x, y));
            AddIfComplete(grid, result, BingoLineType.COLUMN, x, cells);
        }

        if (grid.Width == grid.Height)
        {
            List<Vector2Int> main = new();
            List<Vector2Int> anti = new();
            for (int i = 0; i < grid.Width; i++)
            {
                main.Add(new Vector2Int(i, i));
                anti.Add(new Vector2Int(i, grid.Height - 1 - i));
            }
            AddIfComplete(grid, result, BingoLineType.DIAGONAL, 0, main);
            AddIfComplete(grid, result, BingoLineType.DIAGONAL, 1, anti);
        }

        return result;
    }

    public static IReadOnlyList<StatBuff> GetBuffs(int completedCount, BingoRuleSO rule)
    {
        List<StatBuff> empty = new();
        if (completedCount <= 0 || rule == null || rule.Tiers.Count == 0) return empty;

        List<BingoTier> tiers = new(rule.Tiers);
        tiers.Sort((a, b) => a.Lines.CompareTo(b.Lines));

        BingoTier chosen = null;
        foreach (BingoTier tier in tiers)
        {
            if (tier.Lines <= completedCount) chosen = tier;
        }
        if (chosen == null) return empty;

        Dictionary<StatType, float> sums = new();
        foreach (StatBuff buff in chosen.Buffs) AddPercent(sums, buff.Stat, buff.Percent);

        int topLines = tiers[tiers.Count - 1].Lines;
        if (completedCount > topLines)
        {
            int extraLines = completedCount - topLines;
            foreach (StatBuff buff in rule.ExtraLineBuffs) AddPercent(sums, buff.Stat, buff.Percent * extraLines);
        }

        List<StatBuff> result = new();
        foreach (StatType stat in Enum.GetValues(typeof(StatType)))
        {
            if (sums.TryGetValue(stat, out float percent)) result.Add(new StatBuff(stat, percent));
        }
        return result;
    }

    //Privates
    private static void AddIfComplete(GridModel grid, List<BingoLine> result, BingoLineType type, int index, List<Vector2Int> cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (!grid.IsOccupied(cell) && !grid.IsLocked(cell)) return;
            if (RelicRules.IsExcludedFromBingo(grid, cell)) return;
        }
        result.Add(new BingoLine(type, index, cells));
    }

    private static void AddPercent(Dictionary<StatType, float> sums, StatType stat, float percent)
    {
        sums.TryGetValue(stat, out float current);
        sums[stat] = current + percent;
    }
}
