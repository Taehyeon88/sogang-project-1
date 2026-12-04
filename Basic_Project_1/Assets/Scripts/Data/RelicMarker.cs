using System;
using UnityEngine;

//유물 표식 한 칸. 유물 기준점으로부터의 상대 위치와 +1/−1 값을 가진다.
[Serializable]
public class RelicMarker
{
    [field: SerializeField, Tooltip("유물 기준점(0,0)에서의 상대 위치. 유물과 함께 회전한다")] public Vector2Int Offset { get; private set; }
    [field: SerializeField, Tooltip("표식이 닿은 무기의 유닛 수 증감(예: +1, −1)")] public int Value { get; private set; }

    public RelicMarker() { }

    public RelicMarker(Vector2Int offset, int value)
    {
        Offset = offset;
        Value = value;
    }
}
