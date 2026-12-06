using UnityEngine;

//유물 팝업 미니 격자의 한 칸. 미니 격자 안 좌표(왼쪽 아래 (0,0), y 위로 증가), 종류, 표식값, 효과가 닿는 중인지(비활성이면 회색)
public readonly struct PopupMiniCell
{
    public Vector2Int Position { get; }
    public PopupMiniCellType Type { get; }
    public int Value { get; }
    public bool Active { get; }

    public PopupMiniCell(Vector2Int position, PopupMiniCellType type, int value, bool active)
    {
        Position = position;
        Type = type;
        Value = value;
        Active = active;
    }
}
