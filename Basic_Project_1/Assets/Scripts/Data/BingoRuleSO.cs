using System.Collections.Generic;
using UnityEngine;

//빙고 규칙 데이터. 줄 수 단계별 전체 버프와, 마지막 단계를 넘는 줄마다 추가되는 버프를 정의한다.
[CreateAssetMenu(menuName = "Data/BingoRule")]
public class BingoRuleSO : ScriptableObject
{
    [Header("줄 수 단계 (해당하는 가장 높은 단계 하나만 적용)")]
    [field: SerializeField, Tooltip("완성된 빙고 줄 수 단계 목록. 해당하는 가장 높은 단계 하나의 버프만 모든 무기에 적용된다")] public List<BingoTier> Tiers { get; private set; } = new();

    [Header("마지막 단계를 넘는 줄 하나당 추가")]
    [field: SerializeField, Tooltip("마지막 단계의 줄 수를 넘는 줄 하나마다 추가로 더해지는 버프")] public List<StatBuff> ExtraLineBuffs { get; private set; } = new();
}
