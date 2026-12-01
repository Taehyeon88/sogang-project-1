using UnityEngine;

//직업 데이터. 무기에서 생성되는 유닛의 기본 스탯과 표시(색·스프라이트)를 정의한다.
[CreateAssetMenu(menuName = "Data/UnitClass")]
public class UnitClassSO : ScriptableObject
{
    [Header("표시")]
    [field: SerializeField] public string ClassName { get; private set; }
    [field: SerializeField] public Color BodyColor { get; private set; } = Color.white;
    [field: SerializeField] public Sprite Sprite { get; private set; }

    [Header("스탯")]
    [field: SerializeField] public float Attack { get; private set; }
    [field: SerializeField] public float MaxHP { get; private set; }
    [field: SerializeField] public float Defense { get; private set; }
    [field: SerializeField] public float AttackSpeed { get; private set; }
    [field: SerializeField] public float AttackRange { get; private set; }
    [field: SerializeField] public float MoveSpeed { get; private set; }

    [Header("공격 방식")]
    [field: SerializeField] public AttackModeSO DefaultAttackMode { get; private set; }
}
