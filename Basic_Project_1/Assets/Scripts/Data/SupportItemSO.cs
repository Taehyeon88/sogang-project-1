using System.Collections.Generic;
using UnityEngine;

//지원 아이템 데이터(예: 기수). 유닛을 만들지 않고 적용 범위 안의 무기에 % 버프를 준다.
[CreateAssetMenu(menuName = "Data/Item/Support")]
public class SupportItemSO : ItemDataSO
{
    [Header("지원")]
    [field: SerializeField] public SupportAreaType Area { get; private set; }
    [field: SerializeField] public List<StatBuff> Buffs { get; private set; } = new();
}
