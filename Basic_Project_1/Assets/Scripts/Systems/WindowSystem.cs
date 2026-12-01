using System;
using UnityEngine;
using UnityEngine.InputSystem;

//창 시스템. 인벤토리 창(1차)과 부대 패널(2차)의 열림·닫힘, 패널 상태 복원, 일시정지(Time.timeScale)를 관리하고 I/Esc 키를 처리한다.
public class WindowSystem : Singleton<WindowSystem>
{
    public event Action<bool> OnInventoryWindowToggled;
    public bool IsInventoryOpen { get; private set; }
    public bool SquadOpen { get; private set; } = true;
    public bool TrayOpen { get; private set; } = true;

    [SerializeField] private InventoryWindowUI inventoryWindow;
    [SerializeField] private SquadPanelUI squadPanel;
    [SerializeField] private TrayPanelUI trayPanel;
    [SerializeField] private DragDropSystem dragDrop;

    private bool paused;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (cannotInitialize) return;
        ApplyClosedVisuals();
    }

    private void Update()
    {
        ReadKeys();
    }

    private void OnDisable()
    {
        Resume();
    }

    //Publics
    public void OpenInventory()
    {
        if (IsInventoryOpen) return;

        IsInventoryOpen = true;
        Pause();
        if (inventoryWindow != null) inventoryWindow.SetVisible(true);
        if (squadPanel != null) squadPanel.SetVisible(SquadOpen);
        if (trayPanel != null) trayPanel.SetVisible(TrayOpen);
        if (dragDrop != null) dragDrop.SetInputEnabled(true);
        OnInventoryWindowToggled?.Invoke(true);
    }

    //창을 닫는다. 진행 중인 드래그는 취소하고, 패널은 숨기되 열림 상태 값은 보존한다
    public void CloseInventory()
    {
        if (!IsInventoryOpen) return;

        if (dragDrop != null)
        {
            dragDrop.Cancel();
            dragDrop.SetInputEnabled(false);
        }
        IsInventoryOpen = false;
        if (squadPanel != null) squadPanel.SetVisible(false);
        if (trayPanel != null) trayPanel.SetVisible(false);
        if (inventoryWindow != null) inventoryWindow.SetVisible(false);
        Resume();
        OnInventoryWindowToggled?.Invoke(false);
    }

    public void ToggleInventory()
    {
        if (IsInventoryOpen) CloseInventory();
        else OpenInventory();
    }

    //부대 패널 열기/닫기. 인벤토리 창이 열려 있을 때만 동작한다
    public void ToggleSquadPanel()
    {
        if (!IsInventoryOpen) return;

        SquadOpen = !SquadOpen;
        if (squadPanel != null) squadPanel.SetVisible(SquadOpen);
    }

    //대기 패널 열기/닫기. 인벤토리 창이 열려 있을 때만 동작한다
    public void ToggleTrayPanel()
    {
        if (!IsInventoryOpen) return;

        TrayOpen = !TrayOpen;
        if (trayPanel != null) trayPanel.SetVisible(TrayOpen);
    }

    //I 키: 열림/닫힘 토글. 드래그 중이면 드래그를 취소한 뒤 닫는다(기획서 11.1)
    public void OnToggleKey()
    {
        ToggleInventory();
    }

    //Esc 키: 확인 팝업이 열려 있으면 팝업만 취소, 드래그 중이면 드래그만 취소하고 창은 유지, 그 외에는 창을 닫는다
    public void OnEscapeKey()
    {
        if (!IsInventoryOpen) return;

        if (dragDrop != null && dragDrop.IsConfirmOpen) dragDrop.CancelConfirm();
        else if (dragDrop != null && dragDrop.IsDragging) dragDrop.Cancel();
        else CloseInventory();
    }

    //Privates
    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.iKey.wasPressedThisFrame) OnToggleKey();
        if (keyboard.escapeKey.wasPressedThisFrame) OnEscapeKey();
    }

    private void ApplyClosedVisuals()
    {
        if (inventoryWindow != null) inventoryWindow.SetVisible(false);
        if (squadPanel != null) squadPanel.SetVisible(false);
        if (trayPanel != null) trayPanel.SetVisible(false);
        if (dragDrop != null) dragDrop.SetInputEnabled(false);
    }

    private void Pause()
    {
        if (paused) return;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        paused = true;
    }

    private void Resume()
    {
        if (!paused) return;

        Time.timeScale = previousTimeScale;
        paused = false;
    }
}
