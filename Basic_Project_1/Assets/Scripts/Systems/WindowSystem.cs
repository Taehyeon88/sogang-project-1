using System;
using UnityEngine;
using UnityEngine.InputSystem;

//창 시스템. 인벤토리 창(1차)과 부대 패널(2차)의 열림·닫힘, 패널 상태 복원을 관리하고 I/Esc 키를 처리한다. 창을 열어도 전투는 멈추지 않는다.
//강화 창이 열려 있는 동안은 부대 패널을 숨긴다(열림 상태값 SquadOpen은 보존, 강화 창이 닫히면 복원).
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
    [SerializeField] private ItemMenuSystem itemMenu;
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField] private CellUnlockSystem cellUnlock;

    private EnhanceSystem subscribedEnhance;

    private void OnEnable()
    {
        subscribedEnhance = enhance;
        if (subscribedEnhance != null) subscribedEnhance.OnStateChanged += ApplySquadVisible;
    }

    private void OnDisable()
    {
        if (subscribedEnhance != null) subscribedEnhance.OnStateChanged -= ApplySquadVisible;
        subscribedEnhance = null;
    }

    private void Start()
    {
        if (cannotInitialize) return;
        ApplyClosedVisuals();
    }

    private void Update()
    {
        ReadKeys();
    }

    //Publics
    public void OpenInventory()
    {
        if (IsInventoryOpen) return;

        IsInventoryOpen = true;
        if (inventoryWindow != null) inventoryWindow.SetVisible(true);
        ApplySquadVisible();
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
            dragDrop.Cancel(false);
            dragDrop.SetInputEnabled(false);
        }
        if (cellUnlock != null) cellUnlock.ClosePopup();
        IsInventoryOpen = false;
        if (squadPanel != null) squadPanel.SetVisible(false);
        if (trayPanel != null) trayPanel.SetVisible(false);
        if (inventoryWindow != null) inventoryWindow.SetVisible(false);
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
        ApplySquadVisible();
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

    //Esc 키: 칸 해금 팝업 → 확인 팝업 → 드래그 → 아이템 메뉴 → 강화 창 순으로 열려 있는 것 하나만 닫고, 아무것도 없으면 창을 닫는다
    public void OnEscapeKey()
    {
        if (!IsInventoryOpen) return;

        if (cellUnlock != null && cellUnlock.IsPopupOpen) cellUnlock.ClosePopup();
        else if (dragDrop != null && dragDrop.IsConfirmOpen) dragDrop.CancelConfirm();
        else if (dragDrop != null && dragDrop.IsDragging) dragDrop.Cancel();
        else if (itemMenu != null && itemMenu.IsOpen) itemMenu.Close();
        else if (enhance != null && enhance.IsOpen) enhance.Close();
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

    //부대 패널은 인벤토리 창이 열려 있고 열림 상태이며 강화 창이 닫혀 있을 때만 보인다(강화 창이 그 자리를 덮는다)
    private void ApplySquadVisible()
    {
        if (squadPanel == null) return;

        squadPanel.SetVisible(IsInventoryOpen && SquadOpen && !(enhance != null && enhance.IsOpen));
    }

    private void ApplyClosedVisuals()
    {
        if (inventoryWindow != null) inventoryWindow.SetVisible(false);
        if (squadPanel != null) squadPanel.SetVisible(false);
        if (trayPanel != null) trayPanel.SetVisible(false);
        if (dragDrop != null) dragDrop.SetInputEnabled(false);
    }
}
