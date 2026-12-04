using System;
using System.Collections.Generic;
using UnityEngine;

public class GridModel
{
    public int Width { get; private set; }
    public int Height { get; private set; }
    public IReadOnlyCollection<PlacedItem> Items => items.Values;

    private const int EMPTY = -1;

    private readonly int[,] cells;
    private readonly bool[,] locked;
    private readonly Dictionary<int, PlacedItem> items = new();

    public GridModel(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("격자 크기는 1 이상");

        Width = width;
        Height = height;
        cells = new int[width, height];
        locked = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                cells[x, y] = EMPTY;
            }
        }
    }

    //Publics
    public void SetLocked(Vector2Int cell)
    {
        if (!IsInside(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
        locked[cell.x, cell.y] = true;
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;
    }

    public bool IsLocked(Vector2Int cell)
    {
        return IsInside(cell) && locked[cell.x, cell.y];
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

    //data가 유물이면 배치 조건(회전 불가·맨 아래 줄)도 검사한다
    public PlaceCheckResult Check(ItemShape shape, Vector2Int position, int rotation, ItemDataSO data = null)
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
            if (locked[cell.x, cell.y]) return new PlaceCheckResult(PlaceCheckType.LOCKED);
        }

        if (!RelicRules.IsPlacementAllowed(data, occupied, rotation)) return new PlaceCheckResult(PlaceCheckType.RULE_BLOCKED);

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

    public bool CanPlace(ItemShape shape, Vector2Int position, int rotation, ItemDataSO data = null)
    {
        return Check(shape, position, rotation, data).Type == PlaceCheckType.VALID;
    }

    public bool CanReplace(ItemShape shape, Vector2Int position, int rotation, ItemDataSO data = null)
    {
        return Check(shape, position, rotation, data).Type == PlaceCheckType.REPLACE;
    }

    public bool Place(PlacedItem item)
    {
        if (items.ContainsKey(item.InstanceId)) return false;
        if (!CanPlace(item.Shape, item.Position, item.Rotation, item.Data)) return false;

        Put(item);
        return true;
    }

    public PlacedItem Replace(PlacedItem item)
    {
        if (items.ContainsKey(item.InstanceId)) return null;

        PlaceCheckResult result = Check(item.Shape, item.Position, item.Rotation, item.Data);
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
        GridModel copy = new(Width, Height);
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                copy.cells[x, y] = cells[x, y];
                copy.locked[x, y] = locked[x, y];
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
