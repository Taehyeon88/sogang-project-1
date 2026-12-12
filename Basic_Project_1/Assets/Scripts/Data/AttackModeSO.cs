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

    [Header("연출")]
    [field: SerializeField, Range(0f, 1f), Tooltip("공격 연출 중 피해가 들어가는(투사체는 발사되는) 시점 비율. 0 = 공격 시작 즉시, 0.5 = 연출 시간의 절반이 지났을 때. Spine 공격 애니메이션의 타격 순간에 맞춘다")] public float HitTimeRatio { get; private set; }
    [field: SerializeField, Tooltip("이 공격 방식으로 공격할 때 재생할 Spine 애니메이션 이름. 비우거나 스켈레톤에 없으면 UnitView 기본 공격 애니메이션을 재생한다")] public string SpineAnimation { get; private set; }
}
