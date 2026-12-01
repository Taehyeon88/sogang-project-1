using UnityEngine;

//자동 배치가 찾은 위치와 회전.
public readonly struct AutoPlacement
{
    public Vector2Int Position { get; }
    public int Rotation { get; }

    public AutoPlacement(Vector2Int position, int rotation)
    {
        Position = position;
        Rotation = rotation;
    }
}
