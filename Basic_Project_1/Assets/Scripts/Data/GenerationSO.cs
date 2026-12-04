using System.Collections.Generic;
using UnityEngine;

//세대 데이터. 스테이지 진행에 따른 아이템 성장 구간으로(어느 스테이지가 어느 세대를 드랍하는지는 StageSO가 정한다), 시작 레벨·레벨 상한과 무기 공격력 성장 곡선, 레벨별 필요 경험치를 정의한다.
[CreateAssetMenu(menuName = "Data/Generation")]
public class GenerationSO : ScriptableObject
{
    [Header("세대")]
    [field: SerializeField, Tooltip("세대 번호. 팝업에 \"N세대\"로 표시된다")] public int Number { get; private set; } = 1;
    [field: SerializeField, Min(1), Tooltip("이 세대 아이템이 처음 얻을 때의 레벨")] public int StartLevel { get; private set; } = 1;
    [field: SerializeField, Min(1), Tooltip("이 세대 아이템의 최대 레벨")] public int LevelCap { get; private set; } = 10;

    [Header("무기 공격력 곡선: 기준 + 1차 × d + 2차 × d² (d = 레벨 − 시작 레벨, 반올림)")]
    [field: SerializeField, Tooltip("시작 레벨에서의 무기 공격력")] public float BaseAttack { get; private set; } = 100f;
    [field: SerializeField, Tooltip("공격력 곡선의 1차 계수. 공격력 = 기준 + 1차 × d + 2차 × d² (d = 레벨 − 시작 레벨)")] public float LinearCoef { get; private set; }
    [field: SerializeField, Tooltip("공격력 곡선의 2차 계수. 공격력 = 기준 + 1차 × d + 2차 × d² (d = 레벨 − 시작 레벨)")] public float QuadCoef { get; private set; }

    [Header("레벨업 필요 경험치 (0번 = 시작 레벨 → 다음 레벨)")]
    [field: SerializeField, Tooltip("레벨업에 필요한 경험치. 0번 = 시작 레벨 → 다음 레벨")] public List<int> ExpToNext { get; private set; } = new();

    [Header("강화 (0번 = +0 → +1 비용, 단계당 기본 공격력 % 단순 합산)")]
    [field: SerializeField, Tooltip("강화 비용(골드). 0번 = +0 → +1")] public List<int> EnhanceCosts { get; private set; } = new();
    [field: SerializeField, Tooltip("강화 단계 하나당 기본 공격력에 더해지는 %(단계 수만큼 단순 합산)")] public float EnhanceAttackPercent { get; private set; } = 3.3f;

    [Header("판매가 (등급별, 0번 = +0. 레벨과 무관)")]
    [field: SerializeField, Tooltip("등급별 판매가 표. 강화 단계에 따라 값이 달라지고 레벨과는 무관하다")] public List<SellPriceRow> SellPrices { get; private set; } = new();
}
