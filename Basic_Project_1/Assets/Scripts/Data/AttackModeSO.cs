using UnityEngine;

//공격 방식 데이터. 대상 선정 방식(단일/관통/부채꼴 등)과 피해 배율·범위 수치를 정의한다.
[CreateAssetMenu(menuName = "Data/AttackMode")]
public class AttackModeSO : ScriptableObject
{
    [field: SerializeField] public string DisplayName { get; private set; }
    [field: SerializeField] public AttackModeType Type { get; private set; }

    [Header("피해")]
    [field: SerializeField] public float DamageMultiplier { get; private set; } = 1f;

    [Header("범위 (0 = 무제한/해당 없음)")]
    [field: SerializeField] public int MaxTargets { get; private set; }
    [field: SerializeField] public float Radius { get; private set; }
    [field: SerializeField] public float Angle { get; private set; }

    [Header("다단 히트")]
    [field: SerializeField] public int HitCount { get; private set; } = 1;
    [field: SerializeField] public float HitInterval { get; private set; }

    [Header("연출")]
    [field: SerializeField] public bool UseProjectile { get; private set; }
}
