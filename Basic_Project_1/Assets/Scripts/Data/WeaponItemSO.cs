using UnityEngine;

//무기 아이템 데이터. 배치되면 생성할 직업과 세로/가로 방향별 공격 방식을 연결한다.
[CreateAssetMenu(menuName = "Data/Item/Weapon")]
public class WeaponItemSO : ItemDataSO
{
    [Header("무기")]
    [field: SerializeField] public UnitClassSO UnitClass { get; private set; }
    [field: SerializeField] public AttackModeSO VerticalMode { get; private set; }
    [field: SerializeField] public AttackModeSO HorizontalMode { get; private set; }
    [field: SerializeField] public bool OrientationLocked { get; private set; }
    [field: SerializeField] public float GradeMultiplier { get; private set; } = 1f;
}
