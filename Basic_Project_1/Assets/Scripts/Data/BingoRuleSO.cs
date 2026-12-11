using System.Collections.Generic;
using UnityEngine;

//빙고 규칙 데이터. 줄 수 단계별 전체 버프와, 마지막 단계를 넘는 줄마다 추가되는 버프를 정의한다.
[CreateAssetMenu(menuName = "Data/BingoRule")]
public class BingoRuleSO : ScriptableObject
{
    [Header("잠긴 칸")]
    [field: SerializeField, Min(0), Tooltip("한 줄에 잠긴 칸이 이 수보다 많으면 그 줄은 빙고 줄로 쓰지 않는다. 줄은 열린 칸만으로 이루어진다(잠긴 칸 0개 = 10칸 빙고, 1개 = 9칸, 2개 = 8칸)")] public int MaxLockedPerLine { get; private set; } = 2;

    [Header("줄 수 단계 (해당하는 가장 높은 단계 하나만 적용)")]
    [field: SerializeField, Tooltip("완성된 빙고 줄 수 단계 목록. 해당하는 가장 높은 단계 하나의 버프만 모든 무기에 적용된다")] public List<BingoTier> Tiers { get; private set; } = new();

    [Header("마지막 단계를 넘는 줄 하나당 추가")]
    [field: SerializeField, Tooltip("마지막 단계의 줄 수를 넘는 줄 하나마다 추가로 더해지는 버프")] public List<StatBuff> ExtraLineBuffs { get; private set; } = new();
}
