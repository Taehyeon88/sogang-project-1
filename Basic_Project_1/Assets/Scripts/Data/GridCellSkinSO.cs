using UnityEngine;

//배치 격자 칸 바탕 타일 데이터. 밝은 칸·어두운 칸 각각 선 없는 칸·왼쪽 선 칸·왼쪽+위 선 칸 스프라이트를 정의한다. 임시 에셋이므로 스프라이트만 갈아끼우면 된다.
[CreateAssetMenu(menuName = "Data/GridCellSkin")]
public class GridCellSkinSO : ScriptableObject
{
    [Header("밝은 칸")]
    [field: SerializeField, Tooltip("선 없는 칸")] public Sprite LightInner { get; private set; }
    [field: SerializeField, Tooltip("왼쪽 선 칸(왼쪽 열). 윗줄은 시계 방향 90° 돌려 위쪽 선으로 쓴다")] public Sprite LightLeftEdge { get; private set; }
    [field: SerializeField, Tooltip("왼쪽+위 선 칸(왼쪽 위 칸)")] public Sprite LightCorner { get; private set; }

    [Header("어두운 칸")]
    [field: SerializeField, Tooltip("선 없는 칸")] public Sprite DarkInner { get; private set; }
    [field: SerializeField, Tooltip("왼쪽 선 칸(왼쪽 열). 윗줄은 시계 방향 90° 돌려 위쪽 선으로 쓴다")] public Sprite DarkLeftEdge { get; private set; }
    [field: SerializeField, Tooltip("왼쪽+위 선 칸(왼쪽 위 칸)")] public Sprite DarkCorner { get; private set; }
}
