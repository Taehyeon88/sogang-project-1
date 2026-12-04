using System;
using UnityEngine;

//격자에 놓인 아이템 한 개. 고유 ID, 모양, 위치, 회전, (선택) 아이템 개체를 가진 불변 객체. 개체의 레벨·경험치는 바뀔 수 있지만 같은 개체를 계속 가리킨다.
public class PlacedItem
{
    public int InstanceId { get; private set; }
    public ItemShape Shape { get; private set; }
    public Vector2Int Position { get; private set; }
    public int Rotation { get; private set; }
    public ItemInstance Item { get; private set; }
    public ItemDataSO Data => Item?.Data;

    //아이템 SO만으로 만든다(세대 없음·일반 등급 개체, ID는 instanceId)
    public PlacedItem(int instanceId, ItemShape shape, Vector2Int position, int rotation, ItemDataSO data = null)
        : this(instanceId, shape, position, rotation, data != null ? new ItemInstance(instanceId, data) : null)
    {
    }

    public PlacedItem(int instanceId, ItemShape shape, Vector2Int position, int rotation, ItemInstance item)
    {
        InstanceId = instanceId;
        Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        Position = position;
        Rotation = ItemShape.NormalizeRotation(rotation);
        Item = item;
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
