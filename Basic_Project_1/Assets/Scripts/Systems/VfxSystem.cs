using UnityEngine;

//전투 이펙트 시스템(F24). 유닛 소환·적 피격(치명타 구분)·적 처치·스테이지 클리어·실패 이벤트를 받아 VfxLibrarySO의 해당 이펙트를 VfxCreator로 재생한다. 소환은 새 유닛 위치, 피격은 맞은 적 몸통 가운데, 처치는 쓰러진 적 위치, 클리어는 전투 중심, 실패는 선두 유닛 위치(없으면 전투 중심)에 띄운다. 라이브러리에서 비워 둔 항목은 조용히 넘어간다.
public class VfxSystem : Singleton<VfxSystem>
{
    [Header("데이터")]
    [SerializeField] private VfxLibrarySO library;

    [Header("참조")]
    [SerializeField] private VfxCreator creator;
    [SerializeField] private BattleSystem battle;
    [SerializeField] private SquadSystem squad;
    [SerializeField] private StageSystem stage;

    [Header("위치")]
    [SerializeField, Tooltip("스테이지 클리어 이펙트를 띄울 전투 중심 위치(씬 오브젝트)")] private Transform battleCenter;

    private BattleSystem subscribedBattle;
    private SquadSystem subscribedSquad;
    private StageSystem subscribedStage;

    private void OnEnable()
    {
        subscribedBattle = battle;
        subscribedSquad = squad;
        subscribedStage = stage;

        if (subscribedBattle != null)
        {
            subscribedBattle.OnEnemyKilled += OnEnemyKilled;
            subscribedBattle.OnEnemyHit += OnEnemyHit;
        }
        if (subscribedSquad != null) subscribedSquad.OnUnitSpawned += OnUnitSpawned;
        if (subscribedStage != null)
        {
            subscribedStage.OnStageCleared += OnStageCleared;
            subscribedStage.OnStageFailed += OnStageFailed;
        }
    }

    private void OnDisable()
    {
        if (subscribedBattle != null)
        {
            subscribedBattle.OnEnemyKilled -= OnEnemyKilled;
            subscribedBattle.OnEnemyHit -= OnEnemyHit;
        }
        if (subscribedSquad != null) subscribedSquad.OnUnitSpawned -= OnUnitSpawned;
        if (subscribedStage != null)
        {
            subscribedStage.OnStageCleared -= OnStageCleared;
            subscribedStage.OnStageFailed -= OnStageFailed;
        }
        subscribedBattle = null;
        subscribedSquad = null;
        subscribedStage = null;
    }

    //Privates
    private void OnUnitSpawned(UnitView unit)
    {
        if (library != null && unit != null) Play(library.UnitSummon, unit.transform.position);
    }

    private void OnEnemyKilled(EnemyView enemy)
    {
        if (library != null && enemy != null) Play(library.EnemyDeath, enemy.transform.position);
    }

    private void OnEnemyHit(EnemyView enemy, bool isCrit)
    {
        if (library != null && enemy != null) Play(isCrit ? library.EnemyCritHit : library.EnemyHit, enemy.BodyCenter);
    }

    private void OnStageCleared()
    {
        if (library != null && battleCenter != null) Play(library.StageClear, battleCenter.position);
    }

    private void OnStageFailed()
    {
        if (library == null) return;

        if (squad != null && squad.Units.Count > 0) Play(library.StageFail, squad.Units[0].transform.position);
        else if (battleCenter != null) Play(library.StageFail, battleCenter.position);
    }

    private void Play(VfxCue cue, Vector3 position)
    {
        if (creator != null) creator.Play(cue, position);
    }
}
