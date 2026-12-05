using System.Collections.Generic;
using UnityEngine;

//유물 아이템 데이터. 룬 석판 모양과 주변 셀에 뿌리는 ±표식 목록을 정의한다. 표식이 닿은 무기의 유닛 수가 바뀐다.
//등급은 굴리지 않고 SO에 고정하며, 회전·위치·발동 조건(어겨도 배치는 되고 표식만 무효)을 가진다.
[CreateAssetMenu(menuName = "Data/Item/Relic")]
public class RelicItemSO : ItemDataSO
{
    [Header("유물 (표식 위치는 유물 기준점 기준, 회전 적용)")]
    [field: SerializeField, Tooltip("유물이 주변 칸에 뿌리는 ± 표식 목록. 위치는 유물 기준점 기준이며 회전이 적용된다. 표식이 닿은 무기의 유닛 수가 바뀐다")] public List<RelicMarker> Markers { get; private set; } = new();

    [Header("등급 (고정, 룬 색)")]
    [field: SerializeField, Tooltip("유물 등급. 드랍 때 굴리지 않고 이 값으로 고정된다")] public RarityType Rarity { get; private set; } = RarityType.COMMON;
    [field: SerializeField, Tooltip("석판에 얹는 룬 목록(1~3개). Tools/유물 석판 굽기가 모양 석판 위에 합성해 Icon을 만든다. 게임 화면은 합성된 Icon만 쓴다")] public List<RelicRune> Runes { get; private set; } = new();

    [Header("조건")]
    [field: SerializeField, Tooltip("켜면 회전했을 때 표식이 무효가 된다(회전 0에서만 발동). 배치와 회전은 막지 않는다")] public bool RotationLocked { get; private set; }
    [field: SerializeField, Tooltip("위치 조건. 어겨도 배치는 되고 표식이 무효가 된다(BOTTOM_ROW = 격자 맨 아래 줄에 닿아야 함)")] public RelicPlacementType Placement { get; private set; }
    [field: SerializeField, Tooltip("발동 조건. 어기면 표식이 무효가 된다(TOUCH_WALL = 벽에 닿아야 함, AVOID_WALL = 벽에 닿으면 안 됨, ISOLATED = 주변 8칸에 다른 유물이 없어야 함). 벽 = 격자 가장자리")] public RelicConditionType Condition { get; private set; }
    [field: SerializeField, Tooltip("켜면 이 유물이 놓인 칸은 빙고 판정에서 빈칸으로 본다")] public bool ExcludeFromBingo { get; private set; }
}
