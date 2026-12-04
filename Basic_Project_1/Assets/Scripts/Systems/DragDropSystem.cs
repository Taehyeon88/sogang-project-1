using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//드래그 앤 드롭 시스템. 격자·대기 슬롯의 아이템을 집어 격자(배치·교체)·대기 슬롯·휴지통·강화 창 칸(대상·재료 지정, 아이템은 제자리)에 놓는 입력을 처리하고, 미리보기·놓을 곳 변화를 이벤트로 알린다. 취소(Esc 등)는 WindowSystem이 요청한다.
[DefaultExecutionOrder(-100)]
public class DragDropSystem : Singleton<DragDropSystem>
{
    public event Action<bool> OnDragStateChanged;
    public event Action<PlacementPreview> OnPreviewChanged;
    public event Action<DropTarget, bool, bool> OnDropTargetChanged;
    public bool IsDragging => session != null;
    public bool InputEnabled { get; private set; } = true;
    public bool IsConfirmOpen => popup != null && popup.IsOpen;
    public bool IsMenuOpen => itemMenu != null && itemMenu.IsOpen;
    public int SourceSlotIndex => session != null && session.Source == DragSourceType.TRAY ? session.SlotIndex : -1;

    [SerializeField] private InventorySystem inventory;
    [SerializeField] private GridUI gridUI;
    [SerializeField] private TrayPanelUI trayPanel;
    [SerializeField] private ConfirmPopupUI popup;
    [SerializeField] private ItemMenuUI itemMenu;
    [SerializeField] private EnhanceWindowUI enhanceWindow;
    [SerializeField] private EnhanceSystem enhance;

    private DragSession session;
    private DropTarget target;
    private InventorySystem subscribedInventory;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged += OnLayoutChanged;
    }

    private void OnDisable()
    {
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
        subscribedInventory = null;
    }

    private void Update()
    {
        ReadInput();
    }

    //Publics
    //격자 위 아이템 집기
    public bool BeginDrag(Vector2Int cell)
    {
        if (IsDragging || inventory == null) return false;

        LayoutSnapshot snapshot = inventory.Current;
        if (snapshot == null) return false;

        PlacedItem item = snapshot.Grid.GetItemAt(cell);
        if (item == null) return false;

        session = new DragSession(snapshot, item.InstanceId, cell);
        target = DropTarget.Grid(cell);
        OnDragStateChanged?.Invoke(true);
        RaiseTarget();
        return true;
    }

    //대기 슬롯의 아이템 집기
    public bool BeginDragFromTray(int slotIndex)
    {
        if (IsDragging || inventory == null) return false;

        LayoutSnapshot snapshot = inventory.Current;
        IReadOnlyList<ItemInstance> items = inventory.TrayItems;
        if (snapshot == null || items == null || slotIndex < 0 || slotIndex >= items.Count) return false;

        ItemInstance item = items[slotIndex];
        if (item == null || item.Data.ShapeCells.Count == 0) return false;

        session = new DragSession(snapshot, item, slotIndex);
        target = DropTarget.TraySlot(slotIndex);
        OnDragStateChanged?.Invoke(true);
        RaiseTarget();
        return true;
    }

    public void MoveCursor(Vector2Int cell)
    {
        SetTarget(DropTarget.Grid(cell));
    }

    public void MoveToTraySlot(int slotIndex)
    {
        SetTarget(DropTarget.TraySlot(slotIndex));
    }

    public void MoveToTrash()
    {
        SetTarget(DropTarget.Trash);
    }

    public void MoveToEnhanceTarget()
    {
        SetTarget(DropTarget.EnhanceTarget);
    }

    public void MoveToEnhanceMaterial()
    {
        SetTarget(DropTarget.EnhanceMaterial);
    }

    public void MoveToNone()
    {
        SetTarget(DropTarget.None);
    }

    public void Rotate()
    {
        if (!IsDragging) return;

        session.Rotate();
        RaiseTarget();
    }

    //놓기. 놓은 곳에 맞춰 이동·교체·대기 이동·버리기를 요청한다. 실제로 상태가 바뀌었으면 true(희귀 아이템을 휴지통에 놓으면 확인 팝업만 열고 false)
    public bool Confirm()
    {
        if (!IsDragging) return false;

        DragSession finished = session;
        DropTarget dropped = target;
        EndDrag();

        switch (dropped.Type)
        {
            case DropTargetType.GRID: return ConfirmGrid(finished, dropped.Cell);
            case DropTargetType.TRAY_SLOT: return ConfirmTray(finished);
            case DropTargetType.TRASH: return ConfirmTrash(finished);
            case DropTargetType.ENHANCE_TARGET: return ConfirmEnhanceSlot(finished, true);
            case DropTargetType.ENHANCE_MATERIAL: return ConfirmEnhanceSlot(finished, false);
            default: return false;
        }
    }

    //드래그와 열려 있는 확인 팝업을 모두 취소한다
    public void Cancel()
    {
        CancelConfirm();
        if (!IsDragging) return;

        EndDrag();
    }

    public void CancelConfirm()
    {
        if (popup != null) popup.Cancel();
    }

    //마우스·키보드 입력 읽기 켜기/끄기(인벤토리 창이 열려 있을 때만 켠다). 공개 메서드(BeginDrag 등)는 영향받지 않는다
    public void SetInputEnabled(bool enabled)
    {
        InputEnabled = enabled;
    }

    //Privates
    //드래그 중 격자가 바뀌면(회수·성장 등, 창이 열려도 전투가 계속되므로) 잡은 셀·회전을 유지한 채 새 격자로 미리보기를 다시 낸다.
    //드롭 확정은 EndDrag 뒤에 인벤토리를 바꾸므로 여기서 반응하지 않는다
    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        if (!IsDragging) return;

        DragSession rebased = session.Rebase(snapshot);
        if (rebased == null || !IsSameTrayItem(rebased))
        {
            Cancel();
            return;
        }

        session = rebased;
        RaiseTarget();
    }

    //대기 출신이면 잡은 슬롯에 여전히 같은 아이템이 있어야 한다
    private bool IsSameTrayItem(DragSession dragSession)
    {
        if (dragSession.Source != DragSourceType.TRAY) return true;

        IReadOnlyList<ItemInstance> items = inventory.TrayItems;
        return items != null && dragSession.SlotIndex < items.Count && items[dragSession.SlotIndex] == dragSession.Original.Item;
    }

    private void ReadInput()
    {
        if (!InputEnabled || IsConfirmOpen || IsMenuOpen) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || gridUI == null) return;

        Keyboard keyboard = Keyboard.current;
        Vector2 point = mouse.position.ReadValue();

        if (!IsDragging)
        {
            if (mouse.leftButton.wasPressedThisFrame) BeginDragAt(point);
            return;
        }

        bool rotatePressed = mouse.rightButton.wasPressedThisFrame || (keyboard != null && keyboard.rKey.wasPressedThisFrame);
        if (rotatePressed) Rotate();

        SetTarget(ResolveTarget(point));
        if (mouse.leftButton.wasReleasedThisFrame) Confirm();
    }

    //누른 위치가 강화 창이면 무시하고, 대기 패널이면 대기 슬롯 아이템을 집고(휴지통·빈 칸이면 무시), 아니면 격자 셀을 집는다
    private void BeginDragAt(Vector2 point)
    {
        if (enhanceWindow != null && enhanceWindow.ContainsScreenPoint(point)) return;

        if (trayPanel != null && trayPanel.TryGetTargetAtScreenPoint(point, out DropTarget over))
        {
            if (over.Type == DropTargetType.TRAY_SLOT) BeginDragFromTray(over.SlotIndex);
            return;
        }

        BeginDrag(gridUI.ScreenPointToCell(point));
    }

    private DropTarget ResolveTarget(Vector2 point)
    {
        if (enhanceWindow != null && enhanceWindow.TryGetSlotAtScreenPoint(point, out DropTarget slot)) return slot;
        if (trayPanel != null && trayPanel.TryGetTargetAtScreenPoint(point, out DropTarget over)) return over;
        return DropTarget.Grid(gridUI.ScreenPointToCell(point));
    }

    private void SetTarget(DropTarget next)
    {
        if (!IsDragging) return;
        if (next.Type == target.Type && next.Cell == target.Cell && next.SlotIndex == target.SlotIndex) return;

        target = next;
        RaiseTarget();
    }

    //놓을 곳이 격자면 미리보기를, 대기 슬롯·휴지통·없음이면 오버레이를 숨기고 대상 강조를 알린다
    private void RaiseTarget()
    {
        bool valid = false;
        bool needsConfirm = false;

        if (target.Type == DropTargetType.GRID)
        {
            OnPreviewChanged?.Invoke(PreviewAt(session, target.Cell));
        }
        else
        {
            OnPreviewChanged?.Invoke(null);
            valid = IsTargetValid(out needsConfirm);
        }

        OnDropTargetChanged?.Invoke(target, valid, needsConfirm);
    }

    private bool IsTargetValid(out bool needsConfirm)
    {
        needsConfirm = false;
        switch (target.Type)
        {
            case DropTargetType.TRAY_SLOT:
                return session.Source == DragSourceType.GRID && inventory.TrayHasRoom;
            case DropTargetType.TRASH:
                needsConfirm = RequiresDiscardConfirm(session.Original.Item);
                return true;
            case DropTargetType.ENHANCE_TARGET:
            case DropTargetType.ENHANCE_MATERIAL:
                return enhance != null && EnhanceCalculator.CanEnhance(session.Original.Item);
            default:
                return false;
        }
    }

    private bool ConfirmGrid(DragSession finished, Vector2Int cell)
    {
        PlacementPreview preview = PreviewAt(finished, cell);
        if (!preview.CanDrop) return false;

        PlacedItem candidate = preview.Candidate;
        if (finished.Source == DragSourceType.TRAY)
        {
            return inventory.PlaceFromTray(finished.SlotIndex, candidate.Position, candidate.Rotation);
        }

        if (preview.IsReplace) return inventory.TryReplace(candidate.InstanceId, candidate.Position, candidate.Rotation);
        return inventory.TryMove(candidate.InstanceId, candidate.Position, candidate.Rotation);
    }

    //격자 아이템만 대기 슬롯으로 되돌릴 수 있다(대기 → 대기는 취소)
    private bool ConfirmTray(DragSession finished)
    {
        if (finished.Source != DragSourceType.GRID) return false;

        return inventory.MoveToTray(finished.Original.InstanceId);
    }

    private bool ConfirmTrash(DragSession finished)
    {
        ItemInstance item = finished.Original.Item;
        int instanceId = finished.Original.InstanceId;
        int slotIndex = finished.SlotIndex;
        bool fromGrid = finished.Source == DragSourceType.GRID;

        Func<bool> discard = () => fromGrid ? inventory.DiscardFromGrid(instanceId) : inventory.DiscardFromTray(slotIndex);
        if (popup == null || !RequiresDiscardConfirm(item)) return discard();

        popup.Show(ToastMessages.DiscardConfirm(item.Data), () => discard());
        return false;
    }

    //강화 창 칸에 놓으면 아이템은 제자리에 두고 대상·재료 지정만 요청한다
    private bool ConfirmEnhanceSlot(DragSession finished, bool isTarget)
    {
        ItemInstance item = finished.Original.Item;
        if (enhance == null || !EnhanceCalculator.CanEnhance(item)) return false;

        if (isTarget) enhance.SetTarget(item);
        else enhance.SetMaterial(item);
        return true;
    }

    //실제 격자와 같은 규칙(빙고·인원 상한·희귀도)으로 격자 미리보기를 만든다
    private PlacementPreview PreviewAt(DragSession dragSession, Vector2Int cell)
    {
        DataSystem data = DataSystem.Instance;
        return dragSession.Preview(cell, data.BingoRule, data.Balance.MaxUnitsPerWeapon, data.RarityTable, inventory.TrayHasRoom);
    }

    //휴지통에 버릴 때 확인 팝업이 필요한 등급인지(GameBalanceSO.DiscardConfirmRarity 이상)
    private static bool RequiresDiscardConfirm(ItemInstance item)
    {
        return item != null && item.Rarity >= DataSystem.Instance.Balance.DiscardConfirmRarity;
    }

    private void EndDrag()
    {
        session = null;
        target = DropTarget.None;
        OnPreviewChanged?.Invoke(null);
        OnDropTargetChanged?.Invoke(DropTarget.None, false, false);
        OnDragStateChanged?.Invoke(false);
    }
}
