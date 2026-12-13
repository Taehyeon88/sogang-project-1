using UnityEngine;

//전투·스테이지 이벤트에 붙는 이펙트 모음. 사건별로 어떤 이펙트(VfxCue)를 띄울지만 든다(재생은 VfxSystem). 비워 둔 항목은 재생하지 않는다.
[CreateAssetMenu(menuName = "Data/VfxLibrary")]
public class VfxLibrarySO : ScriptableObject
{
    [field: SerializeField, Tooltip("유닛이 새로 소환될 때, 그 유닛 위치에서 재생")] public VfxCue UnitSummon { get; private set; }
    [field: SerializeField, Tooltip("적이 쓰러질 때, 그 적 위치에서 재생")] public VfxCue EnemyDeath { get; private set; }
    [field: SerializeField, Tooltip("적이 공격을 맞을 때(치명타 제외), 그 적 몸통 가운데에서 재생")] public VfxCue EnemyHit { get; private set; }
    [field: SerializeField, Tooltip("적이 치명타를 맞을 때, 그 적 몸통 가운데에서 재생")] public VfxCue EnemyCritHit { get; private set; }
    [field: SerializeField, Tooltip("마지막 웨이브를 클리어한 순간(판 클리어), 전투 중심 위치에서 재생")] public VfxCue StageClear { get; private set; }
    [field: SerializeField, Tooltip("판 실패 후 다시 시작을 기다리는 동안, 선두 유닛 위치에서 재생(없으면 전투 중심). 머리 위에 띄우려면 Offset을 쓴다")] public VfxCue StageFail { get; private set; }
}
