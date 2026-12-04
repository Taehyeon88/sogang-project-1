using UnityEngine;

//적 데이터(허수아비). 등급·드랍 테이블, 체력·방어력과 표시(이름·스프라이트)를 정의한다. 색·크기는 스프라이트 이미지가 담당한다. 이동·공격은 하지 않는다.
[CreateAssetMenu(menuName = "Data/Enemy")]
public class EnemyDataSO : ScriptableObject
{
    [Header("등급·드랍")]
    [field: SerializeField] public EnemyTierType Tier { get; private set; }
    [field: SerializeField] public DropTableSO DropTable { get; private set; }

    [Header("표시")]
    [field: SerializeField] public string DisplayName { get; private set; }
    [field: SerializeField] public Sprite Sprite { get; private set; }

    [Header("스탯")]
    [field: SerializeField] public float MaxHP { get; private set; }
    [field: SerializeField] public float Defense { get; private set; }
}
