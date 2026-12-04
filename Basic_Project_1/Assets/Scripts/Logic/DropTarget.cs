using UnityEngine;

//드래그 커서가 가리키는 놓을 곳. 종류와 (격자일 때) 셀, (대기 슬롯일 때) 슬롯 번호를 담는다.
public readonly struct DropTarget
{
    public static DropTarget None => new DropTarget(DropTargetType.NONE, default, -1);
    public static DropTarget Trash => new DropTarget(DropTargetType.TRASH, default, -1);
    public static DropTarget EnhanceTarget => new DropTarget(DropTargetType.ENHANCE_TARGET, default, -1);
    public static DropTarget EnhanceMaterial => new DropTarget(DropTargetType.ENHANCE_MATERIAL, default, -1);

    public DropTargetType Type { get; }
    public Vector2Int Cell { get; }
    public int SlotIndex { get; }

    private DropTarget(DropTargetType type, Vector2Int cell, int slotIndex)
    {
        Type = type;
        Cell = cell;
        SlotIndex = slotIndex;
    }

    //Publics
    public static DropTarget Grid(Vector2Int cell)
    {
        return new DropTarget(DropTargetType.GRID, cell, -1);
    }

    public static DropTarget TraySlot(int slotIndex)
    {
        return new DropTarget(DropTargetType.TRAY_SLOT, default, slotIndex);
    }
}
