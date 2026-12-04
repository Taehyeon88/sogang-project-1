using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//팝업 시스템. 호버 대상 위에 PopupDelay(unscaled) 동안 머물면 아이템 팝업을 띄우고, 우클릭하면 그 팝업을 고정해 두 아이템을 비교할 수 있게 한다. 레이아웃이 바뀌면 내용을 다시 만들고, 드래그·창 닫힘에서는 숨긴다.
public class PopupSystem : Singleton<PopupSystem>
{
    public bool IsHoverPopupVisible => hoverShown;
    public bool IsPinned => pinnedPopup != null && pinnedPopup.IsVisible;
    public HoverTarget PinnedTarget => pinnedTarget;

    [Header("참조")]
    [SerializeField] private HighlightSystem highlight;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private WindowSystem window;
    [SerializeField] private ItemPopupUI hoverPopup;
    [SerializeField] private ItemPopupUI pinnedPopup;

    private HighlightSystem subscribedHighlight;
    private InventorySystem subscribedInventory;
    private DragDropSystem subscribedDrag;
    private WindowSystem subscribedWindow;
    private HoverTarget hovered = HoverTarget.None;
    private HoverTarget pinnedTarget = HoverTarget.None;
    private bool hoverShown;
    private bool hoverPinned;
    private float hoverTimer;

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private void OnEnable()
    {
        subscribedHighlight = highlight;
        subscribedInventory = inventory;
        subscribedDrag = dragDrop;
        subscribedWindow = window;

        if (subscribedHighlight != null) subscribedHighlight.OnHoverTargetChanged += OnHoverTargetChanged;
        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged += OnLayoutChanged;
            subscribedInventory.OnTrayChanged += OnTrayChanged;
        }
        if (subscribedDrag != null) subscribedDrag.OnDragStateChanged += OnDragStateChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnWindowToggled;
    }

    private void OnDisable()
    {
        if (subscribedHighlight != null) subscribedHighlight.OnHoverTargetChanged -= OnHoverTargetChanged;
        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
            subscribedInventory.OnTrayChanged -= OnTrayChanged;
        }
        if (subscribedDrag != null) subscribedDrag.OnDragStateChanged -= OnDragStateChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnWindowToggled;
        subscribedHighlight = null;
        subscribedInventory = null;
        subscribedDrag = null;
        subscribedWindow = null;
    }

    private void Update()
    {
        Tick(Time.unscaledDeltaTime);

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame && highlight != null && highlight.CanHover) OnRightClick();
    }

    //Publics
    //시간을 흘려 호버 지연이 지나면 팝업을 띄운다
    public void Tick(float deltaTime)
    {
        if (hovered.IsNone || hoverShown || hoverPinned) return;

        hoverTimer += deltaTime;
        float delay = Balance != null ? Balance.PopupDelay : 0f;
        if (hoverTimer >= delay) ShowHover();
    }

    //우클릭: 호버 팝업이 떠 있으면 그 팝업을 고정(이전 고정은 대체), 떠 있지 않으면 고정을 해제한다
    public void OnRightClick()
    {
        if (!hoverShown)
        {
            ClearPinned();
            return;
        }

        PopupContent content = Build(hovered);
        if (content == null) return;

        pinnedTarget = hovered;
        pinnedPopup.Show(content, hovered.ScreenRect, true);
        HideHoverPopup();
        hoverPinned = true;
    }

    //Privates
    private void OnHoverTargetChanged(HoverTarget target)
    {
        hovered = target;
        hoverTimer = 0f;
        hoverPinned = false;
        HideHoverPopup();
    }

    private void ShowHover()
    {
        PopupContent content = Build(hovered);
        if (content == null) return;

        hoverPopup.Show(content, hovered.ScreenRect, false);
        hoverShown = true;
    }

    private void HideHoverPopup()
    {
        hoverShown = false;
        if (hoverPopup != null) hoverPopup.Hide();
    }

    private void ClearPinned()
    {
        pinnedTarget = HoverTarget.None;
        if (pinnedPopup != null) pinnedPopup.Hide();
    }

    //대상의 팝업 내용. 격자 아이템·유닛·부대 줄은 원본 무기/아이템, 대기 슬롯은 슬롯의 아이템
    private PopupContent Build(HoverTarget target)
    {
        switch (target.Type)
        {
            case HoverTargetType.GRID_ITEM:
            case HoverTargetType.UNIT:
            case HoverTargetType.SQUAD_ROW:
                return inventory != null && inventory.Current != null
                    ? PopupContentBuilder.ForPlaced(inventory.Current, target.InstanceId, DataSystem.Instance.RarityTable)
                    : null;
            case HoverTargetType.TRAY_ITEM:
                IReadOnlyList<ItemInstance> items = inventory != null ? inventory.TrayItems : null;
                return items != null && target.SlotIndex < items.Count
                    ? PopupContentBuilder.ForTray(items[target.SlotIndex], DataSystem.Instance.RarityTable)
                    : null;
            default:
                return null;
        }
    }

    //열려 있는 팝업(호버·고정)의 내용을 다시 만든다. 대상 아이템이 사라지면 닫는다
    private void Refresh()
    {
        if (hoverShown)
        {
            PopupContent content = Build(hovered);
            if (content == null) HideHoverPopup();
            else hoverPopup.Show(content, hovered.ScreenRect, false);
        }

        if (!pinnedTarget.IsNone)
        {
            PopupContent content = Build(pinnedTarget);
            if (content == null) ClearPinned();
            else pinnedPopup.Show(content, pinnedTarget.ScreenRect, true);
        }
    }

    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        Refresh();
    }

    private void OnTrayChanged(IReadOnlyList<ItemInstance> slots)
    {
        Refresh();
    }

    //드래그가 시작되면 호버 팝업을 숨긴다(고정은 유지)
    private void OnDragStateChanged(bool dragging)
    {
        if (dragging) HideHoverPopup();
    }

    private void OnWindowToggled(bool open)
    {
        if (open) return;

        hovered = HoverTarget.None;
        hoverTimer = 0f;
        hoverPinned = false;
        HideHoverPopup();
        ClearPinned();
    }
}
