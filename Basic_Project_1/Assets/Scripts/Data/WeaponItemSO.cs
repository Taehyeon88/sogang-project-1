using System.Collections.Generic;
using UnityEngine;

//무기 아이템 데이터. 배치되면 생성할 직업과 세로/가로 방향별 공격 방식, 등급이 오를수록 열리는 추가 수치 줄, 세대별 외형을 정의한다.
[CreateAssetMenu(menuName = "Data/Item/Weapon")]
public class WeaponItemSO : ItemDataSO
{
    [Header("무기")]
    [field: SerializeField] public UnitClassSO UnitClass { get; private set; }
    [field: SerializeField] public AttackModeSO VerticalMode { get; private set; }
    [field: SerializeField] public AttackModeSO HorizontalMode { get; private set; }
    [field: SerializeField] public bool OrientationLocked { get; private set; }

    [Header("등급 추가 수치 (0번 = 희귀부터, 1번 = 에픽부터 열림)")]
    [field: SerializeField] public List<StatBuff> RarityLines { get; private set; } = new();

    [Header("세대별 외형")]
    [field: SerializeField] public List<GenerationVariant> Variants { get; private set; } = new();
}
