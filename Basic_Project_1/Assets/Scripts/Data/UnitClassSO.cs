using Spine.Unity;
using UnityEngine;

//직업 데이터. 무기에서 생성되는 유닛의 기본 스탯(세대가 있는 무기는 공격력을 세대 곡선으로 대체)과 표시(색·스프라이트)를 정의한다.
[CreateAssetMenu(menuName = "Data/UnitClass")]
public class UnitClassSO : ScriptableObject
{
    [Header("표시")]
    [field: SerializeField, Tooltip("직업 이름. 부대 패널에 표시된다(전투 화면의 아군 머리 위 이름·체력 바는 UnitView 프리팹에서 꺼 둠)")] public string ClassName { get; private set; }
    [field: SerializeField, Tooltip("부대 패널에서 이 직업 줄 앞에 표시되는 색. Spine 몸체 틴트에도 쓰인다(강도는 UnitView)")] public Color BodyColor { get; private set; } = Color.white;
    [field: SerializeField, Tooltip("유닛 몸체 스프라이트. 비우면 프리팹 기본 스프라이트를 쓴다")] public Sprite Sprite { get; private set; }
    [field: SerializeField, Tooltip("이동 중 반복 재생하는 프레임. 비우면 Sprite를 그대로 쓴다")] public Sprite[] WalkFrames { get; private set; }
    [field: SerializeField, Tooltip("공격할 때 한 번 재생하는 프레임. 비우면 Sprite를 그대로 쓴다")] public Sprite[] AttackFrames { get; private set; }
    [field: SerializeField, Tooltip("Spine 스켈레톤. 지정하면 Sprite·WalkFrames·AttackFrames 대신 Spine 애니메이션(idle·walk·attack)으로 그린다. 비우면 스프라이트 방식")] public SkeletonDataAsset Skeleton { get; private set; }
    [field: SerializeField, Tooltip("Spine 스켈레톤 크기 배율(SkeletonData 임포트 배율 0.01 적용 뒤의 크기에 곱함, 1 = 높이 240 → 2.4). Skeleton을 지정했을 때만 쓴다. 0.6 = 캐릭터 높이 약 1.35(다른 직업 스프라이트와 비슷)")] public float SkeletonScale { get; private set; } = 0.6f;

    [Header("스탯")]
    [field: SerializeField, Tooltip("기본 공격력. 세대가 있는 무기는 세대 공격력 곡선 값으로 대체된다")] public float Attack { get; private set; }
    [field: SerializeField, Tooltip("세대 공격력 곡선 값에 곱하는 무기별 배율(1 = 100%, 검 기준). 세대가 없는 무기에는 쓰지 않는다")] public float AttackMultiplier { get; private set; } = 1f;
    [field: SerializeField, Tooltip("최대 체력")] public float MaxHP { get; private set; }
    [field: SerializeField, Tooltip("방어력. 받는 피해에서 그대로 뺀다(최소 피해 보장)")] public float Defense { get; private set; }
    [field: SerializeField, Tooltip("초당 공격 횟수. 공격 간격 = 1 ÷ 공격 속도(초)")] public float AttackSpeed { get; private set; }
    [field: SerializeField, Tooltip("사거리(월드 단위, 1 = 100px). 타깃과 이 거리 안이면 공격한다")] public float AttackRange { get; private set; }
    [field: SerializeField, Tooltip("이동 속도(월드 단위/초)")] public float MoveSpeed { get; private set; }

    [Header("치명타 (%: 확률 0~100, 피해는 치명타 때 더해지는 피해 비율)")]
    [field: SerializeField, Tooltip("치명타 확률(%, 0~100)")] public float CritChance { get; private set; }
    [field: SerializeField, Tooltip("치명타 때 더해지는 피해 비율(%). 100 = 치명타 피해 2배")] public float CritDamage { get; private set; } = 100f;

    [Header("공격 방식")]
    [field: SerializeField, Tooltip("무기가 방향별 공격 방식을 정하지 않았을 때 쓰는 기본 공격 방식")] public AttackModeSO DefaultAttackMode { get; private set; }
}
