using System.Collections.Generic;
using UnityEngine;

//세대 데이터. 스테이지 진행에 따른 아이템 성장 구간으로, 시작 레벨·레벨 상한·등장 스테이지 범위와 무기 공격력 성장 곡선, 레벨별 필요 경험치를 정의한다.
[CreateAssetMenu(menuName = "Data/Generation")]
public class GenerationSO : ScriptableObject
{
    [Header("세대")]
    [field: SerializeField] public int Number { get; private set; } = 1;
    [field: SerializeField, Min(1)] public int StartLevel { get; private set; } = 1;
    [field: SerializeField, Min(1)] public int LevelCap { get; private set; } = 10;
    [field: SerializeField] public int StageMin { get; private set; } = 1;
    [field: SerializeField] public int StageMax { get; private set; } = 2;

    [Header("무기 공격력 곡선: 기준 + 1차 × d + 2차 × d² (d = 레벨 − 시작 레벨, 반올림)")]
    [field: SerializeField] public float BaseAttack { get; private set; } = 100f;
    [field: SerializeField] public float LinearCoef { get; private set; }
    [field: SerializeField] public float QuadCoef { get; private set; }

    [Header("레벨업 필요 경험치 (0번 = 시작 레벨 → 다음 레벨)")]
    [field: SerializeField] public List<int> ExpToNext { get; private set; } = new();
}
