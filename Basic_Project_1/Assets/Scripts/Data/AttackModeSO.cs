using UnityEngine;

//공격 방식 데이터. 대상 선정 방식(단일/관통/부채꼴 등)과 피해 배율·범위 수치를 정의한다.
[CreateAssetMenu(menuName = "Data/AttackMode")]
public class AttackModeSO : ScriptableObject
{
    [field: SerializeField, Tooltip("팝업·배치 미리보기에 표시되는 공격 방식 이름")] public string DisplayName { get; private set; }
    [field: SerializeField, Tooltip("대상 선정 방식(단일·관통·휩쓸기·범위·다단 히트). 아직 전투 계산에서 쓰지 않는다")] public AttackModeType Type { get; private set; }

    [Header("피해")]
    [field: SerializeField, Tooltip("이 공격 방식의 피해 배율(1 = 100%). 공격력에 곱한다")] public float DamageMultiplier { get; private set; } = 1f;

    [Header("범위 (0 = 무제한/해당 없음)")]
    [field: SerializeField, Tooltip("한 번에 맞히는 최대 대상 수(0 = 무제한). 아직 전투 계산에서 쓰지 않는다")] public int MaxTargets { get; private set; }
    [field: SerializeField, Tooltip("공격 범위 반경(0 = 해당 없음). 아직 전투 계산에서 쓰지 않는다")] public float Radius { get; private set; }
    [field: SerializeField, Tooltip("부채꼴 공격의 각도(0 = 해당 없음). 아직 전투 계산에서 쓰지 않는다")] public float Angle { get; private set; }

    [Header("다단 히트")]
    [field: SerializeField, Tooltip("한 번 공격의 타격 횟수(다단 히트). 아직 전투 계산에서 쓰지 않는다")] public int HitCount { get; private set; } = 1;
    [field: SerializeField, Tooltip("다단 히트 사이 간격. 아직 전투 계산에서 쓰지 않는다")] public float HitInterval { get; private set; }

    [Header("연출")]
    [field: SerializeField, Tooltip("투사체 연출을 쓰는지. 아직 전투에서 쓰지 않는다")] public bool UseProjectile { get; private set; }
}
