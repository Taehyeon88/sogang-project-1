using System;
using UnityEngine;

//유물 표식 한 칸. 유물 기준점으로부터의 상대 위치와 +1/−1 값을 가진다.
[Serializable]
public class RelicMarker
{
    [field: SerializeField] public Vector2Int Offset { get; private set; }
    [field: SerializeField] public int Value { get; private set; }

    public RelicMarker() { }

    public RelicMarker(Vector2Int offset, int value)
    {
        Offset = offset;
        Value = value;
    }
}
