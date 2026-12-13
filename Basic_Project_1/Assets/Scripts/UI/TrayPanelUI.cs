using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//창고 패널(2차 창, 코드 이름은 Tray). 창고 칸(등급 색·이름)을 프리팹(TraySlotUI)으로 만들어 한 화면 칸 수만큼 페이지로 나눠 보여 주고, 화면 좌표가 어느 칸 위인지 판정하며, 드래그 중 놓을 칸 강조·집은 슬롯 어둡게 표시를 그린다.
public class TrayPanelUI : MonoBehaviour
{
    public int SlotCount => visibleCount;
    public int Page { get; private set; }
    public int PageCount => items == null || items.Count == 0 ? 1 : (items.Count + PageSize - 1) / PageSize;
    public string PageMessage => pageText != null ? pageText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;

    [Header("프리팹")]
    [SerializeField] private TraySlotUI slotPrefab;

    [Header("레이아웃")]
    [SerializeField] private float padding = 20f;
    [SerializeField] private float titleHeight = 50f;
    [SerializeField] private Vector2 cellSize = new Vector2(140f, 140f);
    [SerializeField] private float cellGap = 10f;
    [SerializeField] private int columns = 2;

    [Header("페이지")]
    [SerializeField, Min(1)] private int slotsPerPage = 6;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Text pageText;

    [Header("색")]
    [SerializeField] private Color emptySlotColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);

    [Header("드래그 강조")]
    [SerializeField] private Color validOverlayColor = new Color(0.2f, 0.9f, 0.3f, 0.5f);
    [SerializeField] private Color invalidOverlayColor = new Color(0.95f, 0.2f, 0.2f, 0.5f);
    [SerializeField] private Color sourceDimColor = new Color(0f, 0f, 0f, 0.55f);

    private readonly List<TraySlotUI> slots = new();
    private IReadOnlyList<ItemInstance> items;
    private InventorySystem subscribedInventory;
    private DragDropSystem subscribedDrag;
    private DropTarget highlightTarget = DropTarget.None;
    private Color highlightColor;
    private int sourceSlot = -1;
    private int visibleCount;
    private readonly HashSet<int> hiddenSlots = new();

    private int PageSize => Mathf.Max(1, slotsPerPage);

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedDrag = dragDrop;

        if (prevButton != null) prevButton.onClick.AddListener(PrevPage);
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);

        if (subscribedInventory != null)
        {
            subscribedInventory.OnTrayChanged += Render;
            if (subscribedInventory.TrayItems != null) Render(subscribedInventory.TrayItems);
        }

        if (subscribedDrag != null)
        {
            subscribedDrag.OnDropTargetChanged += OnDropTargetChanged;
            subscribedDrag.OnDragStateChanged += OnDragStateChanged;
        }
    }

    private void OnDisable()
    {
        if (prevButton != null) prevButton.onClick.RemoveListener(PrevPage);
        if (nextButton != null) nextButton.onClick.RemoveListener(NextPage);

        if (subscribedInventory != null) subscribedInventory.OnTrayChanged -= Render;
        if (subscribedDrag != null)
        {
            subscribedDrag.OnDropTargetChanged -= OnDropTargetChanged;
            subscribedDrag.OnDragStateChanged -= OnDragStateChanged;
        }
        subscribedInventory = null;
        subscribedDrag = null;
        ClearHighlights();
    }

    //Publics
    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    public void Render(IReadOnlyList<ItemInstance> trayItems)
    {
        items = trayItems;
        RenderPage();
    }

    //회수 연출 중 창고 칸의 아이템을 도착할 때까지 비어 보이게 숨긴다(다시 그려도 유지)
    public void SetSlotHidden(int slotIndex, bool hidden)
    {
        bool changed = hidden ? hiddenSlots.Add(slotIndex) : hiddenSlots.Remove(slotIndex);
        if (changed) RenderPage();
    }

    public void NextPage()
    {
        SetPage(Page + 1);
    }

    public void PrevPage()
    {
        SetPage(Page - 1);
    }

    //페이지를 바꾼다(범위를 벗어나면 첫·마지막 페이지로 맞춘다)
    public void SetPage(int page)
    {
        Page = page;
        RenderPage();
    }

    //화면 좌표가 지금 페이지의 창고 칸 위인지 판정한다(패널이 꺼져 있으면 false). 슬롯 번호는 전체 기준
    public bool TryGetTargetAtScreenPoint(Vector2 screenPoint, out DropTarget result)
    {
        result = DropTarget.None;
        if (!gameObject.activeInHierarchy) return false;

        Camera eventCamera = GetEventCamera();
        for (int i = 0; i < visibleCount; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(slots[i].Rect, screenPoint, eventCamera)) continue;

            result = DropTarget.TraySlot(Page * PageSize + i);
            return true;
        }
        return false;
    }

    //창고 칸의 화면 사각형(팝업 위치용). 범위 밖이거나 지금 페이지에 없으면 빈 사각형
    public Rect GetSlotScreenRect(int slotIndex)
    {
        TraySlotUI slot = FindVisibleSlot(slotIndex);
        if (slot == null) return default(Rect);

        Vector3[] corners = new Vector3[4];
        slot.Rect.GetWorldCorners(corners);
        Camera eventCamera = GetEventCamera();
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }

    //놓을 칸 강조(창고 칸만 의미 있음). 가능=초록, 불가=빨강
    public void SetDropHighlight(DropTarget dropTarget, bool valid)
    {
        highlightTarget = dropTarget;
        highlightColor = valid ? validOverlayColor : invalidOverlayColor;
        RefreshOverlays();
    }

    //드래그 중인 창고 칸을 어둡게 표시한다(-1이면 해제)
    public void SetSourceDim(int slotIndex)
    {
        sourceSlot = slotIndex;
        RefreshOverlays();
    }

    public void ClearHighlights()
    {
        highlightTarget = DropTarget.None;
        sourceSlot = -1;
        RefreshOverlays();
    }

    //아래 조회는 전체 기준 슬롯 번호를 받으며, 지금 페이지에 보이는 칸이어야 한다
    public string GetSlotText(int slotIndex)
    {
        return FindVisibleSlot(slotIndex).Label;
    }

    public Color GetSlotColor(int slotIndex)
    {
        return FindVisibleSlot(slotIndex).BackgroundColor;
    }

    public bool IsSlotOverlayVisible(int slotIndex)
    {
        return FindVisibleSlot(slotIndex).IsOverlayVisible;
    }

    public Color GetSlotOverlayColor(int slotIndex)
    {
        return FindVisibleSlot(slotIndex).OverlayColor;
    }

    //Privates
    private void OnDropTargetChanged(DropTarget dropTarget, bool valid)
    {
        SetDropHighlight(dropTarget, valid);
    }

    private void OnDragStateChanged(bool dragging)
    {
        if (dragging)
        {
            SetSourceDim(subscribedDrag != null ? subscribedDrag.SourceSlotIndex : -1);
            return;
        }
        ClearHighlights();
    }

    //지금 페이지의 칸만 그린다. 마지막 페이지에서 남는 칸은 숨긴다
    private void RenderPage()
    {
        if (items == null) return;

        Page = Mathf.Clamp(Page, 0, PageCount - 1);
        int first = Page * PageSize;
        visibleCount = Mathf.Min(PageSize, items.Count - first);
        EnsureLayout(visibleCount);

        for (int i = 0; i < slots.Count; i++)
        {
            bool visible = i < visibleCount;
            slots[i].gameObject.SetActive(visible);
            if (!visible) continue;

            ItemInstance item = hiddenSlots.Contains(first + i) ? null : items[first + i];
            Sprite sprite = item != null ? ItemVisuals.GetSlotIcon(item.Data, item.Generation, item.Rarity) : null;
            slots[i].SetContent(item != null ? GetItemColor(item) : emptySlotColor, item != null ? ItemVisuals.GetLabel(item) : string.Empty, sprite, emptySlotColor);
        }

        if (pageText != null) pageText.text = $"{Page + 1} / {PageCount}";
        if (prevButton != null) prevButton.interactable = Page > 0;
        if (nextButton != null) nextButton.interactable = Page < PageCount - 1;
        RefreshOverlays();
    }

    private void RefreshOverlays()
    {
        int first = Page * PageSize;
        for (int i = 0; i < visibleCount; i++)
        {
            int slotIndex = first + i;
            bool highlighted = highlightTarget.Type == DropTargetType.TRAY_SLOT && highlightTarget.SlotIndex == slotIndex;
            bool dimmed = sourceSlot == slotIndex;
            slots[i].SetOverlay(highlighted || dimmed, highlighted ? highlightColor : sourceDimColor);
        }
    }

    //필요한 칸 수만큼 칸 프리팹을 만든다(늘리기만 한다)
    private void EnsureLayout(int count)
    {
        while (slots.Count < count)
        {
            TraySlotUI slot = Instantiate(slotPrefab, transform);
            PlaceCell(slot.Rect, slots.Count);
            slots.Add(slot);
        }
    }

    //전체 기준 슬롯 번호 → 지금 페이지에 보이는 칸(없으면 null)
    private TraySlotUI FindVisibleSlot(int slotIndex)
    {
        int local = slotIndex - Page * PageSize;
        return local >= 0 && local < visibleCount ? slots[local] : null;
    }

    private void PlaceCell(RectTransform rect, int index)
    {
        int column = index % columns;
        int row = index / columns;
        float x = padding + column * (cellSize.x + cellGap);
        float y = padding + titleHeight + row * (cellSize.y + cellGap);
        UiBuilder.SetTopLeft(rect, x, y, cellSize.x, cellSize.y);
    }

    private Camera GetEventCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    //등급 색(등급 표가 없으면 흰색)
    private Color GetItemColor(ItemInstance item)
    {
        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        return RarityLookup.GetColor(rarityTable, item.Rarity, Color.white);
    }
}
