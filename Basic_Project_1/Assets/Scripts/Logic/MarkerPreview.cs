using UnityEngine;

//유물 표식 미리보기 한 칸. 표식이 떨어질 셀, +1/-1 값, 그 셀에 무기가 있는지(효과 여부)를 가진다.
public readonly struct MarkerPreview
{
    public Vector2Int Cell { get; }
    public int Value { get; }
    public bool HitsWeapon { get; }

    public MarkerPreview(Vector2Int cell, int value, bool hitsWeapon)
    {
        Cell = cell;
        Value = value;
        HitsWeapon = hitsWeapon;
    }
}
