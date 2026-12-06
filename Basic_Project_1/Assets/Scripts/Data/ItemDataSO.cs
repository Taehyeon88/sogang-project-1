using System.Collections.Generic;
using UnityEngine;

//아이템 공통 데이터(추상). 무기·유물·지원 아이템이 공유하는 이름·모양·아이콘을 정의한다. 등급·세대·레벨은 개체(ItemInstance)가 가진다.
public abstract class ItemDataSO : ScriptableObject
{
    [Header("기본 정보")]
    [field: SerializeField, Tooltip("아이템 고유 ID. 표시 이름이 비어 있으면 대신 표시된다")] public string Id { get; private set; }
    [field: SerializeField, Tooltip("화면에 표시되는 아이템 이름")] public string DisplayName { get; private set; }
    [field: SerializeField, TextArea, Tooltip("아이템 팝업 아래쪽에 표시되는 설명 문구")] public string Description { get; private set; }

    [Header("모양 (회전 0 = 세로 기준)")]
    [field: SerializeField, Tooltip("아이템이 차지하는 칸 목록. 회전 0(세로) 기준, (0,0) = 왼쪽 아래 칸, x는 오른쪽, y는 위쪽")] public List<Vector2Int> ShapeCells { get; private set; } = new();

    [Header("표시")]
    [field: SerializeField, Tooltip("아이템 아이콘. 무기는 세대별 외형(Variants)에 맞는 아이콘이 있으면 그것을 먼저 쓴다")] public Sprite Icon { get; private set; }
    [field: SerializeField, Tooltip("등급별 아이콘 목록(격자용·한 칸용). 개체 등급과 같은 항목이 있으면 Icon 대신 그것을 쓴다")] public List<RarityIcon> RarityIcons { get; private set; } = new();
}
