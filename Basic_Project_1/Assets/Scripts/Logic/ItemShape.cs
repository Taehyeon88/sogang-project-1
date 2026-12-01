using System;
using System.Collections.Generic;
using UnityEngine;

//아이템 모양. 회전 0(세로) 기준 상대 셀 목록을 들고, 회전·정규화된 셀과 좌표 변환을 제공하는 불변 클래스.
public class ItemShape
{
    public IReadOnlyList<Vector2Int> BaseCells => baseCells;

    private readonly Vector2Int[] baseCells;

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
    public static int NormalizeRotation(int rotation)
    {
        return ((rotation % 4) + 4) % 4;
    }

    public Vector2Int[] GetCells(int rotation)
    {
        Vector2Int[] result = new Vector2Int[baseCells.Length];
        for (int i = 0; i < baseCells.Length; i++)
        {
            result[i] = TransformCell(baseCells[i], rotation);
        }
        return result;
    }

    //모양의 로컬 좌표 한 점(예: 유물 표식 오프셋)을 모양과 같은 회전·정규화 이동으로 변환
    public Vector2Int TransformCell(Vector2Int localCell, int rotation)
    {
        int turns = NormalizeRotation(rotation);
        return Rotate(localCell, turns) - GetMinCorner(turns);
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

    //Privates
    private static Vector2Int Rotate(Vector2Int cell, int turns)
    {
        for (int i = 0; i < turns; i++)
        {
            cell = new Vector2Int(cell.y, -cell.x);
        }
        return cell;
    }

    private Vector2Int GetMinCorner(int turns)
    {
        int minX = int.MaxValue;
        int minY = int.MaxValue;
        foreach (Vector2Int baseCell in baseCells)
        {
            Vector2Int cell = Rotate(baseCell, turns);
            if (cell.x < minX) minX = cell.x;
            if (cell.y < minY) minY = cell.y;
        }
        return new Vector2Int(minX, minY);
    }
}
