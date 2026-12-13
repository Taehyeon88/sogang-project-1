using UnityEngine;

//전역 수치 데이터. 격자 크기·초기 잠긴 테두리, 대기 슬롯·인원 상한, 최소 피해·웨이브 대기·제한 시간, 드랍 천장 등 밸런스 수치를 한곳에 모은다.
[CreateAssetMenu(menuName = "Data/GameBalance")]
public class GameBalanceSO : ScriptableObject
{
    [Header("격자")]
    [field: SerializeField, Tooltip("격자 가로 칸 수")] public int GridWidth { get; private set; } = 8;
    [field: SerializeField, Tooltip("격자 세로 칸 수")] public int GridHeight { get; private set; } = 8;
    [field: SerializeField, Min(0), Tooltip("처음에 잠겨 있는 바깥 테두리 두께(칸). 0이면 모두 열림, 1이면 10×10의 바깥 한 줄 36칸이 잠겨 열린 칸은 8×8")] public int LockedBorder { get; private set; }
    [field: SerializeField, Min(0), Tooltip("칸 해금 비용(유물 조각)의 첫 값. 해금 비용 = 첫 비용 + 증가량 × 지금까지 해금한 횟수")] public int UnlockFirstCost { get; private set; }
    [field: SerializeField, Min(0), Tooltip("칸을 한 번 해금할 때마다 다음 해금 비용에 더해지는 유물 조각 수")] public int UnlockCostStep { get; private set; }

    [Header("칸 해금")]
    [field: SerializeField, Min(0), Tooltip("첫 칸을 해금하는 데 드는 유물 조각 수. 비용 = 첫 비용 + 증가폭 × 지금까지 해금한 횟수")] public int CellUnlockBaseCost { get; private set; } = 50;
    [field: SerializeField, Min(0), Tooltip("칸을 하나 해금할 때마다 다음 비용이 늘어나는 유물 조각 수")] public int CellUnlockCostStep { get; private set; } = 70;

    [Header("인벤토리")]
    [field: SerializeField, Tooltip("창고(대기 슬롯) 칸 수. 유물과 격자에 자동 배치하지 못한 아이템이 여기 들어가고, 가득 차면 새로 얻은 아이템은 들어오지 않고 사라진다")] public int TrayCapacity { get; private set; } = 18;
    [field: SerializeField, Tooltip("창고가 이 개수 이상 차면 전투 창의 창고 배지가 경고색(주황)으로 바뀐다")] public int TrayWarningCount { get; private set; } = 5;

    [Header("전투")]
    [field: SerializeField, Tooltip("한 번 공격의 최소 피해. (공격력 × 배율 × 치명타 − 방어력)이 이보다 작으면 이 값을 준다")] public int MinDamage { get; private set; } = 10;
    [field: SerializeField, Tooltip("웨이브 클리어부터 다음 웨이브가 시작되기까지의 전체 시간(초). 드랍 표시·회수 연출 시간이 이 안에 포함되며, 그 둘이 더 길면 회수가 끝난 뒤 바로 시작한다")] public float WaveDelay { get; private set; } = 1f;
    [field: SerializeField, Tooltip("웨이브 제한 시간(초). 이 시간 안에 적을 모두 잡지 못하면 웨이브 실패")] public float WaveTimeLimit { get; private set; } = 30f;
    [field: SerializeField, Tooltip("투사체(화살)가 발사돼 대상에 닿기까지 걸리는 시간(초). 투사체 공격의 피해는 닿을 때 들어간다")] public float ProjectileFlightTime { get; private set; } = 0.35f;
    [field: SerializeField, Tooltip("적을 대각선으로 세울 때 적 사이의 가로 간격(월드 단위, 1 = 100px)")] public float SpawnSpacing { get; private set; } = 1.2f;
    [field: SerializeField, Tooltip("적을 대각선으로 세울 때 적 사이의 세로 간격(월드 단위). 오른쪽 적일수록 이만큼 위(뒤)에 서고, 줄 전체는 바닥선을 가운데로 둔다. 0 = 한 줄")] public float SpawnStepY { get; private set; } = 0.25f;
    [field: SerializeField, Tooltip("유닛이 서는 타원(사거리 지점 중심)의 가로 지름(월드 단위). 모든 직업 공통")] public float FormationDiameter { get; private set; } = 0.8f;
    [field: SerializeField, Tooltip("유닛이 서는 타원(사거리 지점 중심)의 세로 지름(월드 단위). 가로 지름은 FormationDiameter. 위아래로 엇갈려 겹친 유닛을 구분한다")] public float FormationHeight { get; private set; } = 0.6f;
    [field: SerializeField, Tooltip("모든 유닛끼리 띄우려는 최소 높이 차(dy, 월드 단위). 가로 거리는 보지 않는다. 타원이 꽉 차면 가능한 만큼만 띄운다")] public float FormationMinDistance { get; private set; } = 0.3f;
    [field: SerializeField, Tooltip("유닛이 타깃과 최소한 이만큼 떨어져 선다(월드 단위). 적보다 앞에 서지 않게 한다")] public float MinStopDistance { get; private set; } = 0.3f;

    [Header("통계")]
    [field: SerializeField, Tooltip("웨이브 통계 오버레이가 보관하는 최근 웨이브 기록 수")] public int StatsHistoryCount { get; private set; } = 5;

    [Header("팝업")]
    [field: SerializeField, Tooltip("아이템에 마우스를 올린 뒤 팝업이 뜨기까지의 지연(초)")] public float PopupDelay { get; private set; } = 0.3f;

    [Header("드랍")]
    [field: SerializeField, Tooltip("희귀 미만 아이템이 이 횟수만큼 연속으로 나오면, 다음 드랍은 희귀 이상만 나온다(천장)")] public int PityThreshold { get; private set; } = 15;
    [field: SerializeField, Min(0), Tooltip("웨이브가 끝난 뒤 드랍 아이콘이 바닥에 머무는 시간(초). 이 시간이 지나면 아이템을 획득하고 회수 연출이 시작된다")] public float DropShowDuration { get; private set; } = 3f;
    [field: SerializeField, Min(0f), Tooltip("보스 웨이브 시작 몇 초 전부터 경고를 띄울지(초). 웨이브 사이 간격(WaveDelay) 안에서 센다")] public float BossWarningLead { get; private set; } = 2f;
    [field: SerializeField, Min(0f), Tooltip("판 실패 후 같은 스테이지를 처음부터 다시 시작하기까지 기다리는 시간(초)")] public float FailRestartDelay { get; private set; } = 2f;
    [field: SerializeField, Tooltip("회수 연출(점이 드랍 자리에서 도착 칸으로 날아가는 시간, 초). 드랍 표시가 끝난 뒤부터 센다")] public float CollectDuration { get; private set; } = 0.5f;
    [field: SerializeField, Tooltip("보유 무기 수가 이 값 이하이면 드랍 종류 중 무기 가중치에 WeaponBoostMultiplier를 곱한다")] public int WeaponBoostMaxCount { get; private set; } = 2;
    [field: SerializeField, Tooltip("보유 무기가 적을 때(WeaponBoostMaxCount 이하) 무기 드랍 가중치에 곱하는 배율")] public float WeaponBoostMultiplier { get; private set; } = 2f;
    [field: SerializeField, Tooltip("보유 유물 수가 무기 수 이상이면 유물 드랍 가중치에 곱하는 배율")] public float RelicOverWeaponMultiplier { get; private set; } = 0.5f;
    [field: SerializeField, Tooltip("직전에 드랍된 아이템과 같은 아이템의 선택 가중치에 곱하는 배율(같은 아이템 연속 드랍 완화)")] public float RepeatItemMultiplier { get; private set; } = 0.5f;
}
