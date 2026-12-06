using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//통계 시스템. 웨이브가 클리어·실패할 때마다 결과를 스테이지-웨이브 번호와 함께 기록(최근 N개, 직전 클리어 대비 증감)하고, 직전 기록 이후 배치가 바뀌었는지 표시하며, F2 키로 오버레이 표시를 켜고 끈다. 표시는 StatsOverlayUI가 한다.
public class StatsSystem : Singleton<StatsSystem>
{
    public event Action OnRecordsChanged;
    public event Action<bool> OnVisibilityChanged;
    public bool OverlayVisible { get; private set; } = true;
    public IReadOnlyList<WaveRecord> Records => Log.Records;
    public int CurrentStageNumber { get; private set; }
    public int CurrentStageWave { get; private set; }

    private const int DEFAULT_HISTORY = 5;

    [Header("참조")]
    [SerializeField] private BattleSystem battle;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private StageSystem stage;

    private WaveStatsLog log;
    private BattleSystem subscribedBattle;
    private InventorySystem subscribedInventory;
    private bool layoutChanged;
    //웨이브 누적 번호 -> (스테이지 번호, 스테이지 안 웨이브 번호). 실패 처리 중 StageSystem이 새 웨이브를 먼저 시작해도 실패한 웨이브의 번호를 찾도록 누적 번호를 키로 둔다
    private readonly Dictionary<int, (int stage, int wave)> startedNumbers = new();

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private WaveStatsLog Log
    {
        get
        {
            log ??= new WaveStatsLog(Balance != null ? Mathf.Max(1, Balance.StatsHistoryCount) : DEFAULT_HISTORY);
            return log;
        }
    }

    private void OnEnable()
    {
        subscribedBattle = battle;
        subscribedInventory = inventory;
        if (subscribedBattle != null)
        {
            subscribedBattle.OnWaveStarted += OnWaveStarted;
            subscribedBattle.OnWaveCleared += OnWaveCleared;
            subscribedBattle.OnWaveFailed += OnWaveFailed;
        }
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged += OnLayoutChanged;
    }

    private void OnDisable()
    {
        if (subscribedBattle != null)
        {
            subscribedBattle.OnWaveStarted -= OnWaveStarted;
            subscribedBattle.OnWaveCleared -= OnWaveCleared;
            subscribedBattle.OnWaveFailed -= OnWaveFailed;
        }
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
        subscribedBattle = null;
        subscribedInventory = null;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f2Key.wasPressedThisFrame) ToggleOverlay();
    }

    //Publics
    public void ToggleOverlay()
    {
        OverlayVisible = !OverlayVisible;
        OnVisibilityChanged?.Invoke(OverlayVisible);
    }

    //Privates
    //기록이 하나도 없을 때의 웨이브 시작은 첫 웨이브이므로, 그 전의 초기 배치는 "변경"으로 치지 않는다
    private void OnWaveStarted(int waveIndex)
    {
        if (Log.Count == 0) layoutChanged = false;

        StageSO current = stage != null ? stage.CurrentStage : null;
        CurrentStageNumber = current != null ? current.Number : 0;
        CurrentStageWave = current != null ? stage.WaveNumber : 0;
        startedNumbers[waveIndex] = (CurrentStageNumber, CurrentStageWave);
    }

    private void OnWaveCleared(WaveResult result)
    {
        Record(result, false);
    }

    private void OnWaveFailed(WaveResult result)
    {
        Record(result, true);
    }

    private void Record(WaveResult result, bool failed)
    {
        (int stageNumber, int stageWave) = startedNumbers.TryGetValue(result.WaveIndex, out (int stage, int wave) numbers) ? numbers : (0, 0);

        //끝난 웨이브와 그 이전에 시작만 하고 끝나지 않은 웨이브의 번호는 더 쓰지 않는다
        List<int> stale = new();
        foreach (int key in startedNumbers.Keys)
        {
            if (key <= result.WaveIndex) stale.Add(key);
        }
        foreach (int key in stale) startedNumbers.Remove(key);

        Log.Add(result, layoutChanged, stageNumber, stageWave, failed);
        layoutChanged = false;
        OnRecordsChanged?.Invoke();
    }

    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        layoutChanged = true;
    }
}
