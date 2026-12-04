using System.Collections.Generic;
using UnityEngine;

//대기 패널(2차 창). 대기 슬롯 칸(등급 색·이름)과 휴지통 칸을 프리팹(TraySlotUI·TrashSlotUI)으로 만들어 2열로 보여 주고, 화면 좌표가 어느 칸 위인지 판정하며, 드래그 중 놓을 칸 강조·집은 슬롯 어둡게 표시를 그린다.
public class TrayPanelUI : MonoBehaviour
{
    public int SlotCount => slots.Count;
    public bool HasTrash => trash != null;
    public bool IsTrashOverlayVisible => trash != null && trash.IsOverlayVisible;
    public Color TrashOverlayColor => trash != null ? trash.OverlayColor : Color.clear;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;

    [Header("프리팹")]
    [SerializeField] private TraySlotUI slotPrefab;
    [SerializeField] private TraySlotUI trashPrefab;

    [Header("레이아웃")]
    [SerializeField] private float padding = 20f;
    [SerializeField] private float titleHeight = 50f;
    [SerializeField] private Vector2 cellSize = new Vector2(140f, 70f);
    [SerializeField] private float cellGap = 10f;
    [SerializeField] private int columns = 2;

    [Header("색")]
    [SerializeField] private Color emptySlotColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);

    [Header("드래그 강조")]
    [SerializeField] private Color validOverlayColor = new Color(0.2f, 0.9f, 0.3f, 0.5f);
    [SerializeField] private Color confirmOverlayColor = new Color(1f, 0.6f, 0.1f, 0.5f);
    [SerializeField] private Color invalidOverlayColor = new Color(0.95f, 0.2f, 0.2f, 0.5f);
    [SerializeField] private Color sourceDimColor = new Color(0f, 0f, 0f, 0.55f);

    private readonly List<TraySlotUI> slots = new();
    private TraySlotUI trash;
    private InventorySystem subscribedInventory;
    private DragDropSystem subscribedDrag;
    private DropTarget highlightTarget = DropTarget.None;
    private Color highlightColor;
    private int sourceSlot = -1;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedDrag = dragDrop;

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

    public void Render(IReadOnlyList<ItemInstance> items)
    {
        EnsureLayout(items.Count);

        for (int i = 0; i < items.Count; i++)
        {
            ItemInstance item = items[i];
            slots[i].SetContent(item != null ? GetItemColor(item) : emptySlotColor, item != null ? ItemVisuals.GetLabel(item) : string.Empty);
        }
    }

    //화면 좌표가 대기 슬롯 칸 또는 휴지통 칸 위인지 판정한다(패널이 꺼져 있으면 false)
    public bool TryGetTargetAtScreenPoint(Vector2 screenPoint, out DropTarget result)
    {
        result = DropTarget.None;
        if (!gameObject.activeInHierarchy) return false;

        Camera eventCamera = GetEventCamera();
        for (int i = 0; i < slots.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(slots[i].Rect, screenPoint, eventCamera)) continue;

            result = DropTarget.TraySlot(i);
            return true;
        }

        if (trash != null && RectTransformUtility.RectangleContainsScreenPoint(trash.Rect, screenPoint, eventCamera))
        {
            result = DropTarget.Trash;
            return true;
        }
        return false;
    }

    //대기 슬롯 칸의 화면 사각형(팝업 위치용). 범위 밖이면 빈 사각형
    public Rect GetSlotScreenRect(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count) return default(Rect);

        Vector3[] corners = new Vector3[4];
        slots[slotIndex].Rect.GetWorldCorners(corners);
        Camera eventCamera = GetEventCamera();
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }

    //놓을 칸 강조(대기 슬롯·휴지통만 의미 있음). 가능=초록, 확인 필요=주황, 불가=빨강
    public void SetDropHighlight(DropTarget dropTarget, bool valid, bool needsConfirm)
    {
        highlightTarget = dropTarget;
        highlightColor = !valid ? invalidOverlayColor : needsConfirm ? confirmOverlayColor : validOverlayColor;
        RefreshOverlays();
    }

    //드래그 중인 대기 슬롯을 어둡게 표시한다(-1이면 해제)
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

    public string GetSlotText(int index)
    {
        return slots[index].Label;
    }

    public Color GetSlotColor(int index)
    {
        return slots[index].BackgroundColor;
    }

    public bool IsSlotOverlayVisible(int index)
    {
        return slots[index].IsOverlayVisible;
    }

    public Color GetSlotOverlayColor(int index)
    {
        return slots[index].OverlayColor;
    }

    //Privates
    private void OnDropTargetChanged(DropTarget dropTarget, bool valid, bool needsConfirm)
    {
        SetDropHighlight(dropTarget, valid, needsConfirm);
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

    private void RefreshOverlays()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            bool highlighted = highlightTarget.Type == DropTargetType.TRAY_SLOT && highlightTarget.SlotIndex == i;
            bool dimmed = sourceSlot == i;
            slots[i].SetOverlay(highlighted || dimmed, highlighted ? highlightColor : sourceDimColor);
        }

        if (trash == null) return;

        trash.SetOverlay(highlightTarget.Type == DropTargetType.TRASH, highlightColor);
    }

    //슬롯 수만큼 칸 프리팹을 만들고(늘리기만 한다), 휴지통 칸은 마지막 슬롯 다음 자리에 한 번 만든다
    private void EnsureLayout(int slotCount)
    {
        while (slots.Count < slotCount)
        {
            TraySlotUI slot = Instantiate(slotPrefab, transform);
            PlaceCell(slot.Rect, slots.Count);
            slots.Add(slot);
        }

        if (trash == null)
        {
            trash = Instantiate(trashPrefab, transform);
            PlaceCell(trash.Rect, slotCount);
        }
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
