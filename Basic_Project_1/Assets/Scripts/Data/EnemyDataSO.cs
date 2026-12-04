using UnityEngine;

//적 데이터(허수아비). 등급과 표시(이름·스프라이트)를 정의한다. 체력·방어력은 스테이지 웨이브(WaveSpec)가, 드랍은 스테이지(StageSO)가 정한다. 색·크기는 스프라이트 이미지가 담당한다. 이동·공격은 하지 않는다.
[CreateAssetMenu(menuName = "Data/Enemy")]
public class EnemyDataSO : ScriptableObject
{
    [field: SerializeField] public EnemyTierType Tier { get; private set; }

    [Header("표시")]
    [field: SerializeField] public string DisplayName { get; private set; }
    [field: SerializeField] public Sprite Sprite { get; private set; }
}
