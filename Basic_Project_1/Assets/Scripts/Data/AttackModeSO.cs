using UnityEngine;

//공격 방식 데이터. 한 번에 맞히는 대상 수, 피해 배율, 공속 배율을 정의한다(이름·형태는 연출용).
[CreateAssetMenu(menuName = "Data/AttackMode")]
public class AttackModeSO : ScriptableObject
{
    [field: SerializeField, Tooltip("팝업·배치 미리보기에 표시되는 공격 방식 이름")] public string DisplayName { get; private set; }
    [field: SerializeField, Tooltip("대상 선정 방식(단일·관통·휩쓸기·범위·다단 히트). 아직 전투 계산에서 쓰지 않는다")] public AttackModeType Type { get; private set; }

    [Header("피해")]
    [field: SerializeField, Tooltip("이 공격 방식의 피해 배율(1 = 100%). 공격력에 곱한다")] public float DamageMultiplier { get; private set; } = 1f;
    [field: SerializeField, Tooltip("이 공격 방식일 때 무기 공격 속도에 곱하는 배율(1 = 100%)")] public float AttackSpeedMultiplier { get; private set; } = 1f;

    [Header("대상·범위 (범위 수치는 0 = 해당 없음)")]
    [field: SerializeField, Tooltip("한 번 공격에 앞에서부터 맞히는 적 수(1 = 단일, 0 이하도 1로 본다). 첫 대상이 사거리 안이면 나머지는 거리와 상관없이 함께 맞는다")] public int MaxTargets { get; private set; }
    [field: SerializeField, Tooltip("공격 범위 반경(0 = 해당 없음). 아직 전투 계산에서 쓰지 않는다")] public float Radius { get; private set; }
    [field: SerializeField, Tooltip("부채꼴 공격의 각도(0 = 해당 없음). 아직 전투 계산에서 쓰지 않는다")] public float Angle { get; private set; }

    [Header("다단 히트")]
    [field: SerializeField, Tooltip("한 번 공격의 타격 횟수(다단 히트). 아직 전투 계산에서 쓰지 않는다")] public int HitCount { get; private set; } = 1;
    [field: SerializeField, Tooltip("다단 히트 사이 간격. 아직 전투 계산에서 쓰지 않는다")] public float HitInterval { get; private set; }

    [Header("연출")]
    [field: SerializeField, Tooltip("투사체 연출을 쓰는지. 아직 전투에서 쓰지 않는다")] public bool UseProjectile { get; private set; }
}
