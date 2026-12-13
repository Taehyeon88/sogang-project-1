using System;
using System.Collections.Generic;
using UnityEngine;

//스테이지 시스템. 현재 스테이지와 판(웨이브 묶음) 진행을 소유한다. 웨이브를 BattleSystem에 요청하고, 클리어되면 골드·경험치를 지급하고 드랍을 굴리며, 클리어부터 WaveDelay가 지나고 회수도 끝났으면 다음 웨이브로, 마지막 웨이브까지 끝나면 판 클리어로 다음 스테이지로 넘어간다(마지막 스테이지는 처음부터 다시 돈다). 마지막 웨이브를 클리어하는 순간 OnStageCleared를 알린다. 제한 시간을 넘기면 판 실패로 OnStageFailed를 알리고 FAILED 상태에서 FailRestartDelay초 기다린 뒤 같은 스테이지를 첫 웨이브부터 다시 시작한다. 스테이지 고정(F19)이 켜져 있으면 판 클리어 뒤에도 다음 스테이지로 가지 않고 같은 스테이지를 처음부터 다시 돈다(저장하지 않는 런타임 토글).
public class StageSystem : Singleton<StageSystem>
{
    public event Action OnProgressChanged;
    public event Action OnBossWarning;
    public event Action OnStageCleared;
    public event Action OnStageFailed;
    public StageSO CurrentStage => StageIndex >= 0 && StageIndex < stages.Count ? stages[StageIndex] : null;
    public int StageIndex { get; private set; }
    public int StageCount => stages.Count;
    public int WaveNumber { get; private set; }
    public int WaveCount => CurrentStage != null ? CurrentStage.Waves.Count : 0;
    public WaveStateType State { get; private set; }
    public int HighestClearedIndex { get; private set; } = -1;
    public bool CanGoNext => StageIndex <= HighestClearedIndex && StageIndex + 1 < stages.Count;
    public bool CanGoPrevious => StageIndex > 0;
    public bool IsStageLocked { get; private set; }
    public float RemainingTime => battle != null ? Mathf.Max(0f, battle.TimeLimit - battle.WaveElapsed) : 0f;

    [Header("참조")]
    [SerializeField] private BattleSystem battle;
    [SerializeField] private LootSystem loot;
    [SerializeField] private GrowthSystem growth;
    [SerializeField] private GoldSystem gold;

    [Header("스테이지 (순서대로)")]
    [SerializeField] private List<StageSO> stages = new();

    private float gapTimer;
    private bool bossWarned;
    private BattleSystem subscribedBattle;
    private LootSystem subscribedLoot;

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private void OnEnable()
    {
        subscribedBattle = battle;
        subscribedLoot = loot;
        if (subscribedBattle != null)
        {
            subscribedBattle.OnWaveCleared += OnWaveCleared;
            subscribedBattle.OnWaveFailed += OnWaveFailed;
        }
        if (subscribedLoot != null) subscribedLoot.OnCollectFinished += OnCollectFinished;
    }

    private void OnDisable()
    {
        if (subscribedBattle != null)
        {
            subscribedBattle.OnWaveCleared -= OnWaveCleared;
            subscribedBattle.OnWaveFailed -= OnWaveFailed;
        }
        if (subscribedLoot != null) subscribedLoot.OnCollectFinished -= OnCollectFinished;
        subscribedBattle = null;
        subscribedLoot = null;
    }

    private void Start()
    {
        if (cannotInitialize) return;
        StartStage(0);
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //스테이지를 첫 웨이브부터 시작한다. 회수 중이던 드랍은 획득 없이 정리한다
    public void StartStage(int index)
    {
        if (battle == null || Balance == null || index < 0 || index >= stages.Count || stages[index] == null
            || stages[index].Waves.Count == 0)
        {
            Debug.LogError($"[StageSystem] 스테이지를 시작할 수 없음(참조·스테이지 목록 확인): {index}");
            return;
        }

        StageIndex = index;
        WaveNumber = 1;
        if (loot != null) loot.Clear();
        StartCurrentWave();
    }

    //한 번이라도 클리어한 스테이지에서만 다음 스테이지로 갈 수 있다
    public void GoNext()
    {
        if (CanGoNext) StartStage(StageIndex + 1);
    }

    public void GoPrevious()
    {
        if (CanGoPrevious) StartStage(StageIndex - 1);
    }

    //스테이지 고정: 켜면 판 클리어 뒤에도 같은 스테이지를 처음부터 다시 돈다
    public void SetStageLocked(bool locked)
    {
        if (IsStageLocked == locked) return;

        IsStageLocked = locked;
        Debug.Log(locked ? "[Stage] 스테이지 고정 켜짐" : "[Stage] 스테이지 고정 꺼짐");
        OnProgressChanged?.Invoke();
    }

    public void ToggleStageLock() => SetStageLocked(!IsStageLocked);

    //웨이브 클리어부터 다음 웨이브까지의 간격(WaveDelay)을 진행한다. 회수 중에도 흐르고, 다음 웨이브는 회수가 끝난 뒤(NEXT)에만 시작한다. 판 실패 뒤에는 FailRestartDelay만 세고 끝나면 같은 스테이지를 다시 시작한다
    public void Tick(float dt)
    {
        if (State == WaveStateType.FAILED)
        {
            gapTimer -= dt;
            if (gapTimer <= 0f) StartStage(StageIndex);
            return;
        }

        if (State != WaveStateType.COLLECT && State != WaveStateType.NEXT) return;

        gapTimer -= dt;
        CheckBossWarning();
        if (State == WaveStateType.NEXT && gapTimer <= 0f) AdvanceWave();
    }

    //Privates
    private void StartCurrentWave()
    {
        State = WaveStateType.ENGAGE;
        battle.StartWave(CurrentStage.Waves[WaveNumber - 1]);
        OnProgressChanged?.Invoke();
    }

    //다음 웨이브가 보스이면 간격이 BossWarningLead 이하로 남았을 때 경고를 간격당 한 번 알린다
    private void CheckBossWarning()
    {
        if (bossWarned || WaveNumber >= WaveCount) return;
        if (!WaveRules.IsBoss(CurrentStage.Waves[WaveNumber]) || gapTimer > Balance.BossWarningLead) return;

        bossWarned = true;
        OnBossWarning?.Invoke();
    }

    //마지막 웨이브였으면 판 클리어: 최고 기록을 갱신하고 다음 스테이지로 넘어간다(마지막 스테이지이거나 스테이지 고정이면 같은 스테이지를 처음부터 다시 돈다)
    private void AdvanceWave()
    {
        if (WaveNumber < WaveCount)
        {
            WaveNumber++;
            StartCurrentWave();
            return;
        }

        HighestClearedIndex = Mathf.Max(HighestClearedIndex, StageIndex);
        Debug.Log($"[Stage] {CurrentStage.Number}스테이지 판 클리어");
        StartStage(!IsStageLocked && StageIndex + 1 < stages.Count ? StageIndex + 1 : StageIndex);
    }

    //웨이브 클리어 보상: 골드·경험치는 확정, 드랍은 굴림. 회수가 끝나면(드랍이 없으면 바로) NEXT로 가고, 클리어부터 WaveDelay가 지났을 때 다음 웨이브가 시작된다
    private void OnWaveCleared(WaveResult result)
    {
        if (State != WaveStateType.ENGAGE) return;

        StageSO stage = CurrentStage;
        if (gold != null) gold.Add(stage.WaveGold);
        if (growth != null) growth.GrantExp(stage.WaveExp);

        State = WaveStateType.COLLECT;
        gapTimer = Balance.WaveDelay;
        bossWarned = false;
        OnProgressChanged?.Invoke();
        if (WaveNumber == WaveCount) OnStageCleared?.Invoke();
        CheckBossWarning();

        if (loot != null) loot.DropWave(stage.DropTable, stage.DropGeneration, battle.LastKillPosition, stage.DropChanceBonus);
        else OnCollectFinished();
    }

    private void OnCollectFinished()
    {
        if (State != WaveStateType.COLLECT) return;

        State = WaveStateType.NEXT;
        OnProgressChanged?.Invoke();
    }

    //판 실패: 이미 받은 보상은 남기고 FailRestartDelay초 뒤(Tick) 같은 스테이지를 첫 웨이브부터 다시 돈다
    private void OnWaveFailed(WaveResult result)
    {
        if (State != WaveStateType.ENGAGE) return;

        Debug.Log($"[Stage] {CurrentStage.Number}스테이지 판 실패 — {Balance.FailRestartDelay:F1}초 뒤 처음부터 다시");
        State = WaveStateType.FAILED;
        gapTimer = Balance.FailRestartDelay;
        OnProgressChanged?.Invoke();
        OnStageFailed?.Invoke();
    }
}
