using System.Collections.Generic;
using UnityEngine;

//빙고 규칙 데이터. 줄 수 단계별 전체 버프와, 마지막 단계를 넘는 줄마다 추가되는 버프를 정의한다.
[CreateAssetMenu(menuName = "Data/BingoRule")]
public class BingoRuleSO : ScriptableObject
{
    [Header("줄 수 단계 (해당하는 가장 높은 단계 하나만 적용)")]
    [field: SerializeField] public List<BingoTier> Tiers { get; private set; } = new();

    [Header("마지막 단계를 넘는 줄 하나당 추가")]
    [field: SerializeField] public List<StatBuff> ExtraLineBuffs { get; private set; } = new();
}
