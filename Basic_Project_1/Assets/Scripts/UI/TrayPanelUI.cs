using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//대기 패널(2차 창). 대기 슬롯 칸(등급 색·이름)과 휴지통 칸을 2열로 보여 주고, 화면 좌표가 어느 칸 위인지 판정하며, 드래그 중 놓을 칸 강조·집은 슬롯 어둡게 표시를 그린다.
public class TrayPanelUI : MonoBehaviour
{
    public int SlotCount => slotImages.Count;
    public bool HasTrash => trashImage != null;
    public bool IsTrashOverlayVisible => trashOverlay != null && trashOverlay.gameObject.activeSelf;
    public Color TrashOverlayColor => trashOverlay != null ? trashOverlay.color : Color.clear;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;

    [Header("레이아웃")]
    [SerializeField] private float padding = 20f;
    [SerializeField] private float titleHeight = 50f;
    [SerializeField] private Vector2 cellSize = new Vector2(140f, 70f);
    [SerializeField] private float cellGap = 10f;
    [SerializeField] private int columns = 2;

    [Header("글자·색")]
    [SerializeField] private int titleFontSize = 30;
    [SerializeField] private int cellFontSize = 22;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color emptySlotColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);
    [SerializeField] private Color trashColor = new Color(0.35f, 0.15f, 0.15f, 0.9f);

    [Header("드래그 강조")]
    [SerializeField] private Color validOverlayColor = new Color(0.2f, 0.9f, 0.3f, 0.5f);
    [SerializeField] private Color confirmOverlayColor = new Color(1f, 0.6f, 0.1f, 0.5f);
    [SerializeField] private Color invalidOverlayColor = new Color(0.95f, 0.2f, 0.2f, 0.5f);
    [SerializeField] private Color sourceDimColor = new Color(0f, 0f, 0f, 0.55f);

    private readonly List<Image> slotImages = new();
    private readonly List<Text> slotTexts = new();
    private readonly List<Image> slotOverlays = new();
    private Image trashImage;
    private Image trashOverlay;
    private Text titleText;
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

    public void Render(IReadOnlyList<ItemInstance> slots)
    {
        EnsureLayout(slots.Count);

        for (int i = 0; i < slots.Count; i++)
        {
            ItemInstance item = slots[i];
            slotImages[i].color = item != null ? GetItemColor(item) : emptySlotColor;
            slotTexts[i].text = item != null ? GetItemName(item.Data) : string.Empty;
        }
    }

    //화면 좌표가 대기 슬롯 칸 또는 휴지통 칸 위인지 판정한다(패널이 꺼져 있으면 false)
    public bool TryGetTargetAtScreenPoint(Vector2 screenPoint, out DropTarget result)
    {
        result = DropTarget.None;
        if (!gameObject.activeInHierarchy) return false;

        Camera eventCamera = GetEventCamera();
        for (int i = 0; i < slotImages.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)slotImages[i].transform, screenPoint, eventCamera)) continue;

            result = DropTarget.TraySlot(i);
            return true;
        }

        if (trashImage != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)trashImage.transform, screenPoint, eventCamera))
        {
            result = DropTarget.Trash;
            return true;
        }
        return false;
    }

    //대기 슬롯 칸의 화면 사각형(팝업 위치용). 범위 밖이면 빈 사각형
    public Rect GetSlotScreenRect(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slotImages.Count) return default(Rect);

        Vector3[] corners = new Vector3[4];
        ((RectTransform)slotImages[slotIndex].transform).GetWorldCorners(corners);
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
        return slotTexts[index].text;
    }

    public Color GetSlotColor(int index)
    {
        return slotImages[index].color;
    }

    public bool IsSlotOverlayVisible(int index)
    {
        return slotOverlays[index].gameObject.activeSelf;
    }

    public Color GetSlotOverlayColor(int index)
    {
        return slotOverlays[index].color;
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
        for (int i = 0; i < slotOverlays.Count; i++)
        {
            bool highlighted = highlightTarget.Type == DropTargetType.TRAY_SLOT && highlightTarget.SlotIndex == i;
            bool dimmed = sourceSlot == i;
            slotOverlays[i].gameObject.SetActive(highlighted || dimmed);
            if (highlighted) slotOverlays[i].color = highlightColor;
            else if (dimmed) slotOverlays[i].color = sourceDimColor;
        }

        if (trashOverlay == null) return;

        bool trashHighlighted = highlightTarget.Type == DropTargetType.TRASH;
        trashOverlay.gameObject.SetActive(trashHighlighted);
        if (trashHighlighted) trashOverlay.color = highlightColor;
    }

    private void EnsureLayout(int slotCount)
    {
        if (titleText == null)
        {
            titleText = CreateText("Title", transform, titleFontSize, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetTopLeft((RectTransform)titleText.transform, padding, padding, 300f, titleHeight);
            titleText.text = "대기";
        }

        while (slotImages.Count < slotCount)
        {
            int index = slotImages.Count;
            Image image = CreateCell("Slot", out Text label, out Image overlay);
            PlaceCell((RectTransform)image.transform, index);
            slotImages.Add(image);
            slotTexts.Add(label);
            slotOverlays.Add(overlay);
        }

        if (trashImage == null)
        {
            trashImage = CreateCell("Trash", out Text label, out trashOverlay);
            trashImage.color = trashColor;
            label.text = "휴지통";
            PlaceCell((RectTransform)trashImage.transform, slotCount);
        }
    }

    private Image CreateCell(string objectName, out Text label, out Image overlay)
    {
        GameObject cellObject = new(objectName, typeof(RectTransform), typeof(Image));
        cellObject.transform.SetParent(transform, false);

        Image image = cellObject.GetComponent<Image>();
        image.raycastTarget = false;

        overlay = CreateOverlay(cellObject.transform);
        label = CreateText("Label", cellObject.transform, cellFontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
        Stretch((RectTransform)label.transform);
        return image;
    }

    private Image CreateOverlay(Transform parent)
    {
        GameObject overlayObject = new("Overlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(parent, false);
        Stretch((RectTransform)overlayObject.transform);

        Image image = overlayObject.GetComponent<Image>();
        image.raycastTarget = false;
        overlayObject.SetActive(false);
        return image;
    }

    private void PlaceCell(RectTransform rect, int index)
    {
        int column = index % columns;
        int row = index / columns;
        float x = padding + column * (cellSize.x + cellGap);
        float y = padding + titleHeight + row * (cellSize.y + cellGap);
        SetTopLeft(rect, x, y, cellSize.x, cellSize.y);
    }

    private Text CreateText(string objectName, Transform parent, int fontSize, FontStyle style, TextAnchor anchor)
    {
        GameObject textObject = new(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = textColor;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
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
        RarityTableSO rarityTable = subscribedInventory != null ? subscribedInventory.RarityTable : null;
        return RarityLookup.GetColor(rarityTable, item.Rarity, Color.white);
    }

    private static string GetItemName(ItemDataSO item)
    {
        return string.IsNullOrEmpty(item.DisplayName) ? item.Id : item.DisplayName;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
