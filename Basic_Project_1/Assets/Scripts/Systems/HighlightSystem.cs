using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//강조 시스템. 인벤토리 창이 열려 있는 동안 마우스가 올라간 대상(부대 줄·빙고 글자·대기 슬롯·격자 아이템·전투 유닛)을 판정해 이벤트로 알리고, 레이아웃이 바뀔 때 새로 완성된 빙고 줄도 알린다. 실제 강조 표시는 구독자가 그린다.
public class HighlightSystem : Singleton<HighlightSystem>
{
    public event Action<HoverTarget> OnHoverTargetChanged;
    public event Action<IReadOnlyList<BingoLine>> OnBingoCompleted;
    public HoverTarget Current { get; private set; } = HoverTarget.None;

    //호버 판정을 해도 되는 상태인지: 창이 열려 있고, 드래그·확인 팝업·설정 창이 없음
    public bool CanHover
    {
        get
        {
            if (suppressed || window == null || !window.IsInventoryOpen) return false;
            if (settingsWindow != null && settingsWindow.IsOpen) return false;
            return dragDrop == null || (!dragDrop.IsDragging && !dragDrop.IsConfirmOpen);
        }
    }

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private WindowSystem window;
    [SerializeField] private GridUI gridUI;
    [SerializeField] private TrayPanelUI trayPanel;
    [SerializeField] private SquadPanelUI squadPanel;
    [SerializeField] private SquadSystem squad;
    [SerializeField] private SettingsWindowUI settingsWindow;
    [SerializeField] private Camera worldCamera;

    private InventorySystem subscribedInventory;
    private DragDropSystem subscribedDrag;
    private WindowSystem subscribedWindow;
    private IReadOnlyList<BingoLine> previousLines;
    private bool hasBaseline;
    private bool suppressed;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedDrag = dragDrop;
        subscribedWindow = window;
        hasBaseline = false;

        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged += OnLayoutChanged;
            if (subscribedInventory.Current != null) OnLayoutChanged(subscribedInventory.Current);
        }
        if (subscribedDrag != null) subscribedDrag.OnDragStateChanged += OnDragStateChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnWindowToggled;
    }

    private void OnDisable()
    {
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
        if (subscribedDrag != null) subscribedDrag.OnDragStateChanged -= OnDragStateChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnWindowToggled;
        subscribedInventory = null;
        subscribedDrag = null;
        subscribedWindow = null;
    }

    private void Update()
    {
        if (!CanHover)
        {
            SetHover(HoverTarget.None);
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        SetHover(Resolve(mouse.position.ReadValue()));
    }

    //Publics
    //호버 대상을 바꾼다. 같은 대상이면 화면 사각형만 갱신하고 이벤트는 발행하지 않는다
    public void SetHover(HoverTarget target)
    {
        bool changed = !target.IsSameTarget(Current);
        Current = target;
        if (changed) OnHoverTargetChanged?.Invoke(target);
    }

    //판정을 잠시 끈다(테스트·특수 상태용). 켜면 대상 없음으로 돌아간다
    public void Suppress(bool value)
    {
        suppressed = value;
        if (value) SetHover(HoverTarget.None);
    }

    //화면 좌표가 가리키는 대상을 우선순위(부대 줄 → 빙고 글자 → 대기 슬롯 → 격자 아이템 → 유닛)로 판정한다
    public HoverTarget Resolve(Vector2 screenPoint)
    {
        if (squadPanel != null && squadPanel.TryGetWeaponAtScreenPoint(screenPoint, out int weaponId, out Rect rowRect))
        {
            return HoverTarget.SquadRow(weaponId, rowRect);
        }

        if (squadPanel != null && squadPanel.TryGetBingoLabelAtScreenPoint(screenPoint, out Rect labelRect))
        {
            return HoverTarget.BingoLabel(labelRect);
        }

        if (trayPanel != null && trayPanel.TryGetTargetAtScreenPoint(screenPoint, out DropTarget over))
        {
            return ResolveTray(over);
        }

        if (gridUI != null && inventory != null && inventory.Current != null
            && gridUI.TryGetCellAtScreenPoint(screenPoint, out Vector2Int cell))
        {
            PlacedItem item = inventory.Current.Grid.GetItemAt(cell);
            if (item != null) return HoverTarget.GridItem(item.InstanceId, gridUI.GetItemScreenRect(item));
        }

        return ResolveUnit(screenPoint);
    }

    //Privates
    private HoverTarget ResolveTray(DropTarget over)
    {
        if (over.Type != DropTargetType.TRAY_SLOT || inventory.TrayItems == null) return HoverTarget.None;

        IReadOnlyList<ItemInstance> items = inventory.TrayItems;
        if (over.SlotIndex >= items.Count || items[over.SlotIndex] == null) return HoverTarget.None;
        return HoverTarget.TrayItem(over.SlotIndex, trayPanel.GetSlotScreenRect(over.SlotIndex));
    }

    private HoverTarget ResolveUnit(Vector2 screenPoint)
    {
        Camera camera = worldCamera != null ? worldCamera : Camera.main;
        if (squad == null || camera == null) return HoverTarget.None;

        //겹친 곳이면 가장 앞(가장 아래에 선) 유닛
        Vector3 world = camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -camera.transform.position.z));
        UnitView front = null;
        foreach (UnitView unit in squad.Units)
        {
            if (unit.SourceWeaponId < 0 || !unit.ContainsWorldPoint(world)) continue;
            if (front == null || unit.transform.position.y < front.transform.position.y) front = unit;
        }
        return front != null ? HoverTarget.Unit(front.SourceWeaponId, front.GetScreenRect(camera)) : HoverTarget.None;
    }

    //첫 스냅샷은 기준값으로만 저장하고, 이후에는 새로 완성된 줄이 있을 때만 알린다
    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        IReadOnlyList<BingoLine> lines = snapshot.Bingo.Lines;
        if (!hasBaseline)
        {
            previousLines = lines;
            hasBaseline = true;
            return;
        }

        List<BingoLine> newLines = BingoDiff.NewLines(previousLines, lines);
        previousLines = lines;
        if (newLines.Count > 0) OnBingoCompleted?.Invoke(newLines);
    }

    private void OnDragStateChanged(bool dragging)
    {
        if (dragging) SetHover(HoverTarget.None);
    }

    private void OnWindowToggled(bool open)
    {
        if (!open) SetHover(HoverTarget.None);
    }
}
