using System;
using System.Collections.Generic;
using UnityEngine;

public class GridModel
{
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int UnlockedCount { get; private set; }
    public IReadOnlyCollection<PlacedItem> Items => items.Values;

    private const int EMPTY = -1;

    private readonly int[,] cells;
    private readonly bool[,] unlocked;
    private readonly Dictionary<int, PlacedItem> items = new();

    //모든 칸이 열린 격자
    public GridModel(int width, int height) : this(width, height, null) { }

    //isUnlocked가 칸마다 열림 여부를 정한다(null이면 모두 열림)
    public GridModel(int width, int height, Func<Vector2Int, bool> isUnlocked)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("격자 크기는 1 이상");

        Width = width;
        Height = height;
        cells = new int[width, height];
        unlocked = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                cells[x, y] = EMPTY;
                unlocked[x, y] = isUnlocked == null || isUnlocked(new Vector2Int(x, y));
                if (unlocked[x, y]) UnlockedCount++;
            }
        }
    }

    //Publics
    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;
    }

    //격자 안이고 열린 칸. 격자 밖은 false
    public bool IsUnlocked(Vector2Int cell)
    {
        return IsInside(cell) && unlocked[cell.x, cell.y];
    }

    //격자 안이면서 잠긴 칸
    public bool IsLocked(Vector2Int cell)
    {
        return IsInside(cell) && !unlocked[cell.x, cell.y];
    }

    //잠긴 칸을 연다. 격자 안의 잠긴 칸이면 열고 true, 이미 열렸거나 격자 밖이면 false
    public bool Unlock(Vector2Int cell)
    {
        if (!IsLocked(cell)) return false;

        unlocked[cell.x, cell.y] = true;
        UnlockedCount++;
        return true;
    }

    public bool IsOccupied(Vector2Int cell)
    {
        return IsInside(cell) && cells[cell.x, cell.y] != EMPTY;
    }

    public PlacedItem GetItemAt(Vector2Int cell)
    {
        if (!IsOccupied(cell)) return null;
        return items[cells[cell.x, cell.y]];
    }

    public PlaceCheckResult Check(ItemShape shape, Vector2Int position, int rotation)
    {
        Vector2Int[] occupied = shape.GetCells(rotation);
        for (int i = 0; i < occupied.Length; i++)
        {
            occupied[i] += position;
        }

        foreach (Vector2Int cell in occupied)
        {
            if (!IsInside(cell)) return new PlaceCheckResult(PlaceCheckType.OUT_OF_BOUNDS);
        }

        foreach (Vector2Int cell in occupied)
        {
            if (!unlocked[cell.x, cell.y]) return new PlaceCheckResult(PlaceCheckType.LOCKED);
        }

        PlacedItem overlapped = null;
        foreach (Vector2Int cell in occupied)
        {
            int id = cells[cell.x, cell.y];
            if (id == EMPTY) continue;

            PlacedItem other = items[id];
            if (overlapped == null) overlapped = other;
            else if (overlapped != other) return new PlaceCheckResult(PlaceCheckType.OVERLAP);
        }

        if (overlapped != null) return new PlaceCheckResult(PlaceCheckType.REPLACE, overlapped);
        return new PlaceCheckResult(PlaceCheckType.VALID);
    }

    public bool CanPlace(ItemShape shape, Vector2Int position, int rotation)
    {
        return Check(shape, position, rotation).Type == PlaceCheckType.VALID;
    }

    public bool CanReplace(ItemShape shape, Vector2Int position, int rotation)
    {
        return Check(shape, position, rotation).Type == PlaceCheckType.REPLACE;
    }

    public bool Place(PlacedItem item)
    {
        if (items.ContainsKey(item.InstanceId)) return false;
        if (!CanPlace(item.Shape, item.Position, item.Rotation)) return false;

        Put(item);
        return true;
    }

    public PlacedItem Replace(PlacedItem item)
    {
        if (items.ContainsKey(item.InstanceId)) return null;

        PlaceCheckResult result = Check(item.Shape, item.Position, item.Rotation);
        if (result.Type != PlaceCheckType.REPLACE) return null;

        PlacedItem removed = Remove(result.Overlapped.InstanceId);
        Put(item);
        return removed;
    }

    public PlacedItem Remove(int instanceId)
    {
        if (!items.TryGetValue(instanceId, out PlacedItem item)) return null;

        foreach (Vector2Int cell in item.GetOccupiedCells())
        {
            cells[cell.x, cell.y] = EMPTY;
        }
        items.Remove(instanceId);
        return item;
    }

    public GridModel Clone()
    {
        GridModel copy = new(Width, Height, cell => unlocked[cell.x, cell.y]);
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                copy.cells[x, y] = cells[x, y];
            }
        }
        foreach (KeyValuePair<int, PlacedItem> pair in items)
        {
            copy.items.Add(pair.Key, pair.Value);
        }
        return copy;
    }

    //Privates
    private void Put(PlacedItem item)
    {
        foreach (Vector2Int cell in item.GetOccupiedCells())
        {
            cells[cell.x, cell.y] = item.InstanceId;
        }
        items.Add(item.InstanceId, item);
    }
}
