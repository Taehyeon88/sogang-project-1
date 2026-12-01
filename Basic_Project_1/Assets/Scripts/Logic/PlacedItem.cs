using System;
using UnityEngine;

//격자에 놓인 아이템 한 개. 고유 ID, 모양, 위치, 회전, (선택) 아이템 SO를 가진 불변 객체.
public class PlacedItem
{
    public int InstanceId { get; private set; }
    public ItemShape Shape { get; private set; }
    public Vector2Int Position { get; private set; }
    public int Rotation { get; private set; }
    public ItemDataSO Data { get; private set; }

    public PlacedItem(int instanceId, ItemShape shape, Vector2Int position, int rotation, ItemDataSO data = null)
    {
        InstanceId = instanceId;
        Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        Position = position;
        Rotation = ItemShape.NormalizeRotation(rotation);
        Data = data;
    }

    //Publics
    public Vector2Int[] GetOccupiedCells()
    {
        Vector2Int[] cells = Shape.GetCells(Rotation);
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] += Position;
        }
        return cells;
    }
}
