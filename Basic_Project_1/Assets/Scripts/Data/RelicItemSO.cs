using System.Collections.Generic;
using UnityEngine;

//유물 아이템 데이터. 주변 셀에 뿌리는 +1/−1 표식 목록을 정의한다. 표식이 닿은 무기의 유닛 수가 바뀐다.
[CreateAssetMenu(menuName = "Data/Item/Relic")]
public class RelicItemSO : ItemDataSO
{
    [Header("유물 (표식 위치는 유물 기준점 기준, 회전 적용)")]
    [field: SerializeField] public List<RelicMarker> Markers { get; private set; } = new();
}
