using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//부대 패널(2차 창). 무기(직업)별 색·이름·인원, 배치된 지원 아이템, 완성된 빙고 줄 수를 보여 주고, 드래그 중에는 인원 변화량을 줄 옆에 표시한다. 줄 위 마우스 판정과 호버 강조 바도 담당한다.
public class SquadPanelUI : MonoBehaviour
{
    public int RowCount => activeRows;
    public string SupportMessage => supportText != null ? supportText.text : string.Empty;
    public string BingoMessage => bingoText != null ? bingoText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private HighlightSystem highlightSystem;

    [Header("레이아웃")]
    [SerializeField] private float padding = 20f;
    [SerializeField] private float titleHeight = 50f;
    [SerializeField] private float rowHeight = 46f;
    [SerializeField] private float swatchSize = 26f;

    [Header("글자")]
    [SerializeField] private int titleFontSize = 30;
    [SerializeField] private int rowFontSize = 26;
    [SerializeField] private int footerFontSize = 22;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private string increaseColor = "#4cff6a";
    [SerializeField] private string decreaseColor = "#ff5a5a";
    [SerializeField] private Color highlightBarColor = new Color(1f, 0.95f, 0.2f, 0.28f);

    private readonly List<Image> highlightBars = new();
    private readonly List<int> rowWeaponIds = new();
    private readonly List<Image> swatches = new();
    private readonly List<Text> rowTexts = new();
    private readonly Dictionary<int, HeadcountChange> changes = new();
    private Text titleText;
    private Text supportText;
    private Text bingoText;
    private LayoutSnapshot lastSnapshot;
    private int activeRows;
    private InventorySystem subscribedInventory;
    private DragDropSystem subscribedDrag;
    private HighlightSystem subscribedHighlight;
    private int highlightedWeaponId = -1;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedDrag = dragDrop;
        subscribedHighlight = highlightSystem;
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged += Render;
        if (subscribedDrag != null) subscribedDrag.OnPreviewChanged += ShowPreview;
        if (subscribedHighlight != null) subscribedHighlight.OnHoverTargetChanged += OnHoverTargetChanged;

        if (subscribedInventory != null && subscribedInventory.Current != null) Render(subscribedInventory.Current);
    }

    private void OnDisable()
    {
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged -= Render;
        if (subscribedDrag != null) subscribedDrag.OnPreviewChanged -= ShowPreview;
        if (subscribedHighlight != null) subscribedHighlight.OnHoverTargetChanged -= OnHoverTargetChanged;
        subscribedInventory = null;
        subscribedDrag = null;
        subscribedHighlight = null;
    }

    //Publics
    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    public void Render(LayoutSnapshot snapshot)
    {
        lastSnapshot = snapshot;
        EnsureLayout();
        RefreshRows();
        RefreshFooter();
    }

    //드래그 미리보기를 받아 인원이 바뀌는 줄에 변화량을 표시한다(불가 위치·종료 시에는 지운다)
    public void ShowPreview(PlacementPreview preview)
    {
        changes.Clear();
        if (preview != null && preview.CanDrop)
        {
            foreach (HeadcountChange change in preview.HeadcountChanges)
            {
                changes[change.Weapon.InstanceId] = change;
            }
        }

        if (lastSnapshot == null) return;
        EnsureLayout();
        RefreshRows();
    }

    //화면 좌표가 어느 무기 줄 위인지 판정한다(패널이 꺼져 있거나 줄 밖이면 false). 사각형은 팝업 위치용
    public bool TryGetWeaponAtScreenPoint(Vector2 screenPoint, out int weaponId, out Rect screenRect)
    {
        weaponId = -1;
        screenRect = default(Rect);
        if (!gameObject.activeInHierarchy) return false;

        Camera eventCamera = GetEventCamera();
        for (int i = 0; i < activeRows; i++)
        {
            RectTransform rowRect = (RectTransform)rowTexts[i].transform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rowRect, screenPoint, eventCamera)) continue;

            Vector3[] corners = new Vector3[4];
            rowRect.GetWorldCorners(corners);
            Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
            Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
            screenRect = Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
            weaponId = rowWeaponIds[i];
            return true;
        }
        return false;
    }

    //호버 강조: 해당 무기의 줄 뒤에 노란 바를 켠다(-1이면 모두 끔)
    public void SetHighlightedWeapon(int weaponId)
    {
        highlightedWeaponId = weaponId;
        RefreshHighlight();
    }

    public bool IsRowHighlighted(int index)
    {
        return index < highlightBars.Count && highlightBars[index].gameObject.activeSelf;
    }

    public string GetRowText(int index)
    {
        return rowTexts[index].text;
    }

    public Color GetRowSwatchColor(int index)
    {
        return swatches[index].color;
    }

    //Privates
    private void EnsureLayout()
    {
        if (titleText != null) return;

        titleText = CreateText("Title", titleFontSize, FontStyle.Bold);
        SetTopLeft((RectTransform)titleText.transform, padding, padding, 400f, titleHeight);
        titleText.text = "부대";

        supportText = CreateText("Support", footerFontSize, FontStyle.Normal);
        bingoText = CreateText("Bingo", footerFontSize, FontStyle.Normal);
    }

    private void RefreshRows()
    {
        IReadOnlyList<WeaponSynergy> weapons = lastSnapshot.Synergy.Weapons;
        while (rowTexts.Count < weapons.Count)
        {
            highlightBars.Add(CreateHighlightBar());
            swatches.Add(CreateSwatch());
            rowTexts.Add(CreateText("Row", rowFontSize, FontStyle.Normal));
        }

        rowWeaponIds.Clear();
        for (int i = 0; i < rowTexts.Count; i++)
        {
            bool active = i < weapons.Count;
            swatches[i].gameObject.SetActive(active);
            rowTexts[i].gameObject.SetActive(active);
            if (!active) continue;

            rowWeaponIds.Add(weapons[i].Weapon.InstanceId);
            float y = padding + titleHeight + i * rowHeight;
            SetTopLeft((RectTransform)highlightBars[i].transform, padding - 6f, y, 400f, rowHeight);
            SetTopLeft((RectTransform)swatches[i].transform, padding, y + (rowHeight - swatchSize) * 0.5f, swatchSize, swatchSize);
            SetTopLeft((RectTransform)rowTexts[i].transform, padding + swatchSize + 12f, y, 360f, rowHeight);

            WeaponSynergy weapon = weapons[i];
            swatches[i].color = GetClassColor(weapon.Weapon);
            rowTexts[i].text = BuildRowText(weapon);
        }
        activeRows = weapons.Count;
        RefreshHighlight();
    }

    private void OnHoverTargetChanged(HoverTarget target)
    {
        SetHighlightedWeapon(target.HighlightId);
    }

    private void RefreshHighlight()
    {
        for (int i = 0; i < highlightBars.Count; i++)
        {
            bool highlighted = i < rowWeaponIds.Count && highlightedWeaponId >= 0 && rowWeaponIds[i] == highlightedWeaponId;
            highlightBars[i].gameObject.SetActive(highlighted);
        }
    }

    private Image CreateHighlightBar()
    {
        GameObject barObject = new("HighlightBar", typeof(RectTransform), typeof(Image));
        barObject.transform.SetParent(transform, false);

        Image image = barObject.GetComponent<Image>();
        image.color = highlightBarColor;
        image.raycastTarget = false;
        barObject.SetActive(false);
        return image;
    }

    private Camera GetEventCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    private void RefreshFooter()
    {
        float y = padding + titleHeight + activeRows * rowHeight + 12f;
        SetTopLeft((RectTransform)supportText.transform, padding, y, 400f, 60f);
        SetTopLeft((RectTransform)bingoText.transform, padding, y + 64f, 400f, 36f);

        supportText.text = $"지원: {BuildSupportNames()}";
        bingoText.text = $"빙고 {lastSnapshot.Bingo.Count}줄";
    }

    private string BuildRowText(WeaponSynergy weapon)
    {
        StringBuilder builder = new();
        builder.Append(GetClassName(weapon.Weapon)).Append(" ×").Append(weapon.Headcount);

        if (changes.TryGetValue(weapon.Weapon.InstanceId, out HeadcountChange change))
        {
            string color = change.Delta > 0 ? increaseColor : decreaseColor;
            string delta = change.Delta > 0 ? $"+{change.Delta}" : change.Delta.ToString();
            builder.Append($" <color={color}>→ ×{change.After} ({delta})</color>");
        }
        return builder.ToString();
    }

    private string BuildSupportNames()
    {
        List<string> names = new();
        foreach (PlacedItem item in lastSnapshot.Grid.Items)
        {
            if (item.Data is SupportItemSO) names.Add(GetItemName(item));
        }
        return names.Count > 0 ? string.Join(", ", names) : "없음";
    }

    private static string GetItemName(PlacedItem item)
    {
        if (item.Data == null) return "?";
        return string.IsNullOrEmpty(item.Data.DisplayName) ? item.Data.Id : item.Data.DisplayName;
    }

    private static string GetClassName(PlacedItem weapon)
    {
        WeaponItemSO data = weapon.Data as WeaponItemSO;
        if (data != null && data.UnitClass != null && !string.IsNullOrEmpty(data.UnitClass.ClassName))
        {
            return data.UnitClass.ClassName;
        }
        return GetItemName(weapon);
    }

    private static Color GetClassColor(PlacedItem weapon)
    {
        WeaponItemSO data = weapon.Data as WeaponItemSO;
        return data != null && data.UnitClass != null ? data.UnitClass.BodyColor : Color.white;
    }

    private Text CreateText(string objectName, int fontSize, FontStyle style)
    {
        GameObject textObject = new(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(transform, false);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = textColor;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = true;
        text.raycastTarget = false;
        return text;
    }

    private Image CreateSwatch()
    {
        GameObject swatchObject = new("Swatch", typeof(RectTransform), typeof(Image));
        swatchObject.transform.SetParent(transform, false);

        Image image = swatchObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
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
