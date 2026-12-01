using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemShape
{
    private readonly Vector2Int[] baseCells;

    public IReadOnlyList<Vector2Int> BaseCells => baseCells;

    public ItemShape(IEnumerable<Vector2Int> cells)
    {
        if (cells == null) throw new ArgumentNullException(nameof(cells));

        baseCells = new List<Vector2Int>(cells).ToArray();
        if (baseCells.Length == 0) throw new ArgumentException("모양이 비어 있음");

        HashSet<Vector2Int> seen = new();
        foreach (Vector2Int cell in baseCells)
        {
            if (!seen.Add(cell)) throw new ArgumentException($"중복 셀: {cell}");
        }
    }

    //Publics
    public Vector2Int[] GetCells(int rotation)
    {
        int turns = NormalizeRotation(rotation);
        Vector2Int[] result = new Vector2Int[baseCells.Length];

        int minX = int.MaxValue;
        int minY = int.MaxValue;
        for (int i = 0; i < baseCells.Length; i++)
        {
            Vector2Int cell = Rotate(baseCells[i], turns);
            result[i] = cell;
            if (cell.x < minX) minX = cell.x;
            if (cell.y < minY) minY = cell.y;
        }

        for (int i = 0; i < result.Length; i++)
        {
            result[i] = new Vector2Int(result[i].x - minX, result[i].y - minY);
        }
        return result;
    }

    public Vector2Int GetSize(int rotation)
    {
        Vector2Int[] cells = GetCells(rotation);
        int maxX = 0;
        int maxY = 0;
        foreach (Vector2Int cell in cells)
        {
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y > maxY) maxY = cell.y;
        }
        return new Vector2Int(maxX + 1, maxY + 1);
    }

    public static int NormalizeRotation(int rotation)
    {
        return ((rotation % 4) + 4) % 4;
    }

    //Privates
    private static Vector2Int Rotate(Vector2Int cell, int turns)
    {
        for (int i = 0; i < turns; i++)
        {
            cell = new Vector2Int(cell.y, -cell.x);
        }
        return cell;
    }
}
