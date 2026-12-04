using UnityEngine;

//전역 수치 데이터. 격자 크기, 대기 슬롯·인원 상한, 최소 피해·웨이브 대기·제한 시간, 드랍 천장 등 밸런스 수치를 한곳에 모은다.
[CreateAssetMenu(menuName = "Data/GameBalance")]
public class GameBalanceSO : ScriptableObject
{
    [Header("격자")]
    [field: SerializeField] public int GridWidth { get; private set; } = 8;
    [field: SerializeField] public int GridHeight { get; private set; } = 8;

    [Header("인벤토리")]
    [field: SerializeField] public int TrayCapacity { get; private set; } = 7;
    [field: SerializeField] public int TrayWarningCount { get; private set; } = 5;
    [field: SerializeField] public RarityType DiscardConfirmRarity { get; private set; } = RarityType.RARE;
    [field: SerializeField] public int MaxUnitsPerWeapon { get; private set; } = 4;

    [Header("전투")]
    [field: SerializeField] public int MinDamage { get; private set; } = 5;
    [field: SerializeField] public float WaveDelay { get; private set; } = 1f;
    [field: SerializeField] public float WaveTimeLimit { get; private set; } = 30f;
    [field: SerializeField] public float SpawnSpacing { get; private set; } = 1.2f;
    //유닛이 서는 원(사거리 지점 중심)의 지름. 모든 직업 공통
    [field: SerializeField] public float FormationDiameter { get; private set; } = 0.8f;
    //같은 직업 유닛끼리 띄우려는 최소 거리(원이 꽉 차면 가능한 만큼만)
    [field: SerializeField] public float FormationMinDistance { get; private set; } = 0.3f;
    //타깃과 최소한 이만큼 떨어져 선다(적보다 앞에 서지 않게)
    [field: SerializeField] public float MinStopDistance { get; private set; } = 0.3f;

    [Header("통계")]
    [field: SerializeField] public int StatsHistoryCount { get; private set; } = 5;

    [Header("팝업")]
    [field: SerializeField] public float PopupDelay { get; private set; } = 0.3f;

    [Header("드랍")]
    [field: SerializeField] public int PityThreshold { get; private set; } = 15;
    [field: SerializeField] public float CollectDuration { get; private set; } = 0.5f;
    [field: SerializeField] public int WeaponBoostMaxCount { get; private set; } = 2;
    [field: SerializeField] public float WeaponBoostMultiplier { get; private set; } = 2f;
    [field: SerializeField] public float RelicOverWeaponMultiplier { get; private set; } = 0.5f;
    [field: SerializeField] public float RepeatItemMultiplier { get; private set; } = 0.5f;
}
