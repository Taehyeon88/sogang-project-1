using System.Collections.Generic;
using UnityEngine;

//시작 배치 데이터. 게임 시작 시 격자에 미리 놓아 둘 아이템 목록을 정의한다(시작 장비 지급용).
[CreateAssetMenu(menuName = "Data/StartingLayout")]
public class StartingLayoutSO : ScriptableObject
{
    [Header("시작 배치")]
    [field: SerializeField, Tooltip("게임 시작 시 격자에 미리 놓아 두는 아이템 목록")] public List<StartingPlacement> Placements { get; private set; } = new();
}
