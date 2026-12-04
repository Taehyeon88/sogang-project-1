using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//통계 시스템. 웨이브가 클리어될 때마다 결과를 기록(최근 N개, 직전 대비 증감)하고, 직전 기록 이후 배치가 바뀌었는지 표시하며, F2 키로 오버레이 표시를 켜고 끈다. 표시는 StatsOverlayUI가 한다.
public class StatsSystem : Singleton<StatsSystem>
{
    public event Action OnRecordsChanged;
    public event Action<bool> OnVisibilityChanged;
    public bool OverlayVisible { get; private set; } = true;
    public IReadOnlyList<WaveRecord> Records => Log.Records;

    private const int DEFAULT_HISTORY = 5;

    [Header("참조")]
    [SerializeField] private BattleSystem battle;
    [SerializeField] private InventorySystem inventory;

    private WaveStatsLog log;
    private BattleSystem subscribedBattle;
    private InventorySystem subscribedInventory;
    private bool layoutChanged;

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
        }
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged += OnLayoutChanged;
    }

    private void OnDisable()
    {
        if (subscribedBattle != null)
        {
            subscribedBattle.OnWaveStarted -= OnWaveStarted;
            subscribedBattle.OnWaveCleared -= OnWaveCleared;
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
    }

    private void OnWaveCleared(WaveResult result)
    {
        Log.Add(result, layoutChanged);
        layoutChanged = false;
        OnRecordsChanged?.Invoke();
    }

    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        layoutChanged = true;
    }
}
