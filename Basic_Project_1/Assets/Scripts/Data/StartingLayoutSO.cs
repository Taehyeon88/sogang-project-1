using System.Collections.Generic;
using UnityEngine;

//시작 배치 데이터. 게임 시작 시 격자의 잠긴 칸과 미리 놓아 둘 아이템 목록을 정의한다(임시 시작 아이템 지급용).
[CreateAssetMenu(menuName = "Data/StartingLayout")]
public class StartingLayoutSO : ScriptableObject
{
    [Header("잠긴 칸")]
    [field: SerializeField, Tooltip("게임 시작 시 잠가 두는 격자 칸 좌표 목록(아이템을 놓을 수 없음)")] public List<Vector2Int> LockedCells { get; private set; } = new();

    [Header("시작 배치")]
    [field: SerializeField, Tooltip("게임 시작 시 격자에 미리 놓아 두는 아이템 목록")] public List<StartingPlacement> Placements { get; private set; } = new();
}
