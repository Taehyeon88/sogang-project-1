using UnityEngine;

//적 데이터(허수아비). 등급과 표시(이름·스프라이트)를 정의한다. 체력·방어력은 스테이지 웨이브(WaveSpec)가, 드랍은 스테이지(StageSO)가 정한다. 색·크기는 스프라이트 이미지가 담당한다. 이동·공격은 하지 않는다.
[CreateAssetMenu(menuName = "Data/Enemy")]
public class EnemyDataSO : ScriptableObject
{
    [field: SerializeField, Tooltip("적 등급(일반·정예·보스). 보스 등급이면 웨이브 시작 전 보스 경고를 띄운다")] public EnemyTierType Tier { get; private set; }

    [Header("표시")]
    [field: SerializeField, Tooltip("적 머리 위(체력 바 위)에 표시되는 이름")] public string DisplayName { get; private set; }
    [field: SerializeField, Tooltip("적 몸체 스프라이트. 색·크기는 이미지가 담당하고, 비우면 프리팹 기본 스프라이트를 쓴다")] public Sprite Sprite { get; private set; }
}
