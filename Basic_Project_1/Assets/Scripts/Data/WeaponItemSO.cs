using System.Collections.Generic;
using UnityEngine;

//무기 아이템 데이터. 배치되면 생성할 직업과 세로/가로 방향별 공격 방식, 등급이 오를수록 열리는 추가 수치 줄, 세대별 외형을 정의한다.
[CreateAssetMenu(menuName = "Data/Item/Weapon")]
public class WeaponItemSO : ItemDataSO
{
    [Header("무기")]
    [field: SerializeField, Tooltip("이 무기를 격자에 놓으면 생성되는 유닛의 직업")] public UnitClassSO UnitClass { get; private set; }
    [field: SerializeField, Tooltip("무기를 세로(회전 0·2)로 놓았을 때의 공격 방식")] public AttackModeSO VerticalMode { get; private set; }
    [field: SerializeField, Tooltip("무기를 가로(회전 1·3)로 놓았을 때의 공격 방식")] public AttackModeSO HorizontalMode { get; private set; }
    [field: SerializeField, Tooltip("켜면 방향과 상관없이 세로 공격 방식(VerticalMode)만 쓴다")] public bool OrientationLocked { get; private set; }
    [field: SerializeField, Min(0), Tooltip("이 무기가 만드는 유닛 수의 상한(유물 표식으로 늘어나도 넘지 않는다). 노션 아이템 설계 5장의 부대원 상한")] public int MaxUnits { get; private set; } = 4;

    [Header("등급 추가 수치 (0번 = 희귀부터, 1번 = 에픽부터 열림)")]
    [field: SerializeField, Tooltip("등급이 오르면 열리는 추가 수치 줄. 0번 = 희귀부터, 1번 = 에픽부터 열린다")] public List<StatBuff> RarityLines { get; private set; } = new();

    [Header("세대별 외형")]
    [field: SerializeField, Tooltip("세대별 외형(아이콘) 목록")] public List<GenerationVariant> Variants { get; private set; } = new();
}
