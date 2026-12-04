using System.Collections.Generic;
using UnityEngine;

//유물 아이템 데이터. 룬 석판 모양과 주변 셀에 뿌리는 ±표식 목록을 정의한다. 표식이 닿은 무기의 유닛 수가 바뀐다.
//등급은 굴리지 않고 SO에 고정하며, 배치 조건(어기면 배치 불가)과 발동 조건(어기면 표식 무효)을 가진다.
[CreateAssetMenu(menuName = "Data/Item/Relic")]
public class RelicItemSO : ItemDataSO
{
    [Header("유물 (표식 위치는 유물 기준점 기준, 회전 적용)")]
    [field: SerializeField] public List<RelicMarker> Markers { get; private set; } = new();

    [Header("등급 (고정, 룬 색)")]
    [field: SerializeField] public RarityType Rarity { get; private set; } = RarityType.COMMON;
    [field: SerializeField] public List<Sprite> Runes { get; private set; } = new();

    [Header("조건")]
    [field: SerializeField] public bool RotationLocked { get; private set; }
    [field: SerializeField] public RelicPlacementType Placement { get; private set; }
    [field: SerializeField] public RelicConditionType Condition { get; private set; }
    [field: SerializeField] public bool ExcludeFromBingo { get; private set; }
}
