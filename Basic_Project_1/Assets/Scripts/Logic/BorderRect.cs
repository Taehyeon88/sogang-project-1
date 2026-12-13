using UnityEngine;

//빙고 줄 테두리 사각형 하나. 격자 좌표계의 중심, 가로·세로 크기(회전 전), 회전 각도(도, 반시계)를 담는다.
public readonly struct BorderRect
{
    public Vector2 Center { get; }
    public Vector2 Size { get; }
    public float AngleDegrees { get; }

    public BorderRect(Vector2 center, Vector2 size, float angleDegrees)
    {
        Center = center;
        Size = size;
        AngleDegrees = angleDegrees;
    }
}
