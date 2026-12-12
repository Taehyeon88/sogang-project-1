using UnityEngine;

//공격 방식 데이터. 한 번에 맞히는 대상 수, 피해 배율, 공속 배율을 정의한다(이름·형태·Spine 애니메이션은 연출용).
[CreateAssetMenu(menuName = "Data/AttackMode")]
public class AttackModeSO : ScriptableObject
{
    [field: SerializeField, Tooltip("팝업·배치 미리보기에 표시되는 공격 방식 이름")] public string DisplayName { get; private set; }
    [field: SerializeField, Tooltip("공격 형태(단일·관통·휩쓸기·범위·다단 히트). 연출용이며 전투 계산에는 쓰지 않는다")] public AttackModeType Type { get; private set; }

    [Header("피해")]
    [field: SerializeField, Tooltip("이 공격 방식의 피해 배율(1 = 100%). 공격력에 곱한다")] public float DamageMultiplier { get; private set; } = 1f;
    [field: SerializeField, Tooltip("이 공격 방식일 때 무기 공격 속도에 곱하는 배율(1 = 100%)")] public float AttackSpeedMultiplier { get; private set; } = 1f;

    [Header("대상")]
    [field: SerializeField, Tooltip("한 번 공격에 앞에서부터 맞히는 적 수(1 = 단일, 0 이하도 1로 본다). 첫 대상이 사거리 안이면 나머지는 거리와 상관없이 함께 맞는다")] public int MaxTargets { get; private set; }

    [Header("투사체")]
    [field: SerializeField, Tooltip("투사체(화살)를 쏘는 공격인지. 켜면 대상마다 투사체가 포물선으로 날아가고 피해는 닿을 때 들어간다")] public bool UseProjectile { get; private set; }
    [field: SerializeField, Tooltip("날릴 투사체 프리팹(회전 도끼 등). 비우면 ProjectileCreator의 기본 투사체(화살)")] public ProjectileView ProjectilePrefab { get; private set; }
    [field: SerializeField, Tooltip("타격 순서별로 투사체가 나가는 Spine 뼈 이름(0번 = 첫 타격). 타격 수보다 적으면 마지막 이름을 쓰고, 비우거나 스켈레톤에 없으면 UnitView 기본 뼈(화살)")] public string[] ProjectileBones { get; private set; }
    [field: SerializeField, Tooltip("타격 순서별로 발사 뒤 숨길 Spine 슬롯 이름(애니메이션 속 무기가 투사체와 겹쳐 보이지 않게). 애니메이션이 그 슬롯을 스스로 비울 때까지 숨긴다. 타격 수보다 적으면 마지막 이름, 비우면 UnitView 기본 슬롯(화살)")] public string[] ProjectileSlots { get; private set; }

    [Header("연출")]
    [field: SerializeField, Range(0f, 1f), Tooltip("공격 연출 중 피해가 들어가는(투사체는 발사되는) 시점 비율. 0 = 공격 시작 즉시, 0.5 = 연출 시간의 절반이 지났을 때. Spine 공격 애니메이션의 타격 순간에 맞춘다")] public float HitTimeRatio { get; private set; }
    [field: SerializeField, Tooltip("Spine 공격 애니메이션 속 타격 이벤트 이름들. 스켈레톤 애니메이션에 이 이벤트가 있으면 HitTimeRatio 대신 이벤트 시점에 피해가 들어간다. 이벤트가 2개 이상이면 이벤트마다 대상을 하나씩 앞에서부터 나눠 때리고(마지막 이벤트가 남은 대상까지), 타격 간격이 공격 간격 ÷ 개수로 일정하도록 구간별 재생 속도를 바꾼다")] public string[] HitEvents { get; private set; }
    [field: SerializeField, Tooltip("이 공격 방식으로 공격할 때 재생할 Spine 애니메이션 이름. 비우거나 스켈레톤에 없으면 UnitView 기본 공격 애니메이션을 재생한다")] public string SpineAnimation { get; private set; }
}
