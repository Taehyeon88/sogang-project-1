using System.Collections.Generic;
using UnityEngine;

//강화 규칙 데이터. 세대와 무관한 최대 강화 단계와 단계별 기본 성공률을 정의한다(재료 등급 보너스는 RarityTableSO, 비용·판매가·단계당 공격력은 GenerationSO).
[CreateAssetMenu(menuName = "Data/EnhanceRule")]
public class EnhanceRuleSO : ScriptableObject
{
    [field: SerializeField, Min(0), Tooltip("최대 강화 단계(+N). 이 단계에 도달하면 더 강화할 수 없다")] public int MaxLevel { get; private set; } = 9;

    [Header("기본 성공률 % (0번 = +0 → +1)")]
    [field: SerializeField, Tooltip("강화 단계별 기본 성공률(%). 0번 = +0 → +1. 재료 등급 보너스(%p)가 여기에 더해진다")] public List<float> SuccessRates { get; private set; } = new();
}
