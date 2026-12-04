using System.Collections.Generic;
using UnityEngine;

//지원 아이템 데이터(예: 기수). 유닛을 만들지 않고 적용 범위 안의 무기에 % 버프를 준다. 등급이 오르면 버프에 %p가 더해진다.
[CreateAssetMenu(menuName = "Data/Item/Support")]
public class SupportItemSO : ItemDataSO
{
    [Header("지원")]
    [field: SerializeField] public SupportAreaType Area { get; private set; }
    [field: SerializeField] public List<StatBuff> Buffs { get; private set; } = new();

    [Header("등급 버프 가산 %p (0번 = 희귀부터, 1번 = 에픽부터 열림)")]
    [field: SerializeField] public List<StatBuff> RarityBuffBonus { get; private set; } = new();
}
