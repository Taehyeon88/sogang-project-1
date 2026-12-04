using System.Collections.Generic;
using UnityEngine;

//세대 데이터. 스테이지 진행에 따른 아이템 성장 구간으로(어느 스테이지가 어느 세대를 드랍하는지는 StageSO가 정한다), 시작 레벨·레벨 상한과 무기 공격력 성장 곡선, 레벨별 필요 경험치를 정의한다.
[CreateAssetMenu(menuName = "Data/Generation")]
public class GenerationSO : ScriptableObject
{
    [Header("세대")]
    [field: SerializeField] public int Number { get; private set; } = 1;
    [field: SerializeField, Min(1)] public int StartLevel { get; private set; } = 1;
    [field: SerializeField, Min(1)] public int LevelCap { get; private set; } = 10;

    [Header("무기 공격력 곡선: 기준 + 1차 × d + 2차 × d² (d = 레벨 − 시작 레벨, 반올림)")]
    [field: SerializeField] public float BaseAttack { get; private set; } = 100f;
    [field: SerializeField] public float LinearCoef { get; private set; }
    [field: SerializeField] public float QuadCoef { get; private set; }

    [Header("레벨업 필요 경험치 (0번 = 시작 레벨 → 다음 레벨)")]
    [field: SerializeField] public List<int> ExpToNext { get; private set; } = new();

    [Header("강화 (0번 = +0 → +1 비용, 단계당 기본 공격력 % 단순 합산)")]
    [field: SerializeField] public List<int> EnhanceCosts { get; private set; } = new();
    [field: SerializeField] public float EnhanceAttackPercent { get; private set; } = 3.3f;

    [Header("판매가 (등급별, 0번 = +0. 레벨과 무관)")]
    [field: SerializeField] public List<SellPriceRow> SellPrices { get; private set; } = new();
}
