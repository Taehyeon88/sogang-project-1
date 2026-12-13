using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//부대 패널(2차 창). 무기(직업)별 색·이름·인원, 배치된 지원 아이템, 완성된 빙고 줄 수를 보여 주고(무기 줄은 SquadRowUI 프리팹, 제목·지원·빙고 글자는 창 프리팹의 자식), 드래그 중에는 인원 변화량을 줄 옆에 표시한다. 줄·'빙고 n줄' 글자 위 마우스 판정(호버 판정은 HighlightSystem이 한다)과 호버 강조 바도 담당한다.
public class SquadPanelUI : MonoBehaviour
{
    public int RowCount => activeRows;
    public string SupportMessage => supportText != null ? supportText.text : string.Empty;
    public string BingoMessage => bingoText != null ? bingoText.text : string.Empty;
    public string AvailableCellsMessage => availableCellsText != null ? availableCellsText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private HighlightSystem highlightSystem;

    [Header("부품")]
    [SerializeField] private SquadRowUI rowPrefab;
    [SerializeField] private Text supportText;
    [SerializeField] private Text bingoText;
    [SerializeField, Tooltip("사용 가능한 칸 줄(선택). 비우면 표시하지 않는다")] private Text availableCellsText;

    [Header("레이아웃")]
    [SerializeField] private float padding = 20f;
    [SerializeField] private float titleHeight = 50f;
    [SerializeField] private float rowHeight = 46f;

    [Header("변화량 색")]
    [SerializeField] private string increaseColor = "#4cff6a";
    [SerializeField] private string decreaseColor = "#ff5a5a";

    private readonly List<SquadRowUI> rows = new();
    private readonly List<int> rowWeaponIds = new();
    private readonly Dictionary<int, HeadcountChange> changes = new();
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
            RectTransform rowRect = rows[i].LabelRect;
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

    //화면 좌표가 '빙고 n줄' 글자 영역 위인지 판정한다(패널·글자가 꺼져 있으면 false). 사각형은 호버 대상용
    public bool TryGetBingoLabelAtScreenPoint(Vector2 screenPoint, out Rect screenRect)
    {
        screenRect = default(Rect);
        if (!gameObject.activeInHierarchy || bingoText == null || !bingoText.gameObject.activeInHierarchy) return false;

        Camera eventCamera = GetEventCamera();
        RectTransform labelRect = (RectTransform)bingoText.transform;
        if (!RectTransformUtility.RectangleContainsScreenPoint(labelRect, screenPoint, eventCamera)) return false;

        Vector3[] corners = new Vector3[4];
        labelRect.GetWorldCorners(corners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
        screenRect = Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
        return true;
    }

    //호버 강조: 해당 무기의 줄 뒤에 노란 바를 켠다(-1이면 모두 끔)
    public void SetHighlightedWeapon(int weaponId)
    {
        highlightedWeaponId = weaponId;
        RefreshHighlight();
    }

    public bool IsRowHighlighted(int index)
    {
        return index < rows.Count && rows[index].IsHighlighted;
    }

    public string GetRowText(int index)
    {
        return rows[index].Text;
    }

    public Color GetRowSwatchColor(int index)
    {
        return rows[index].SwatchColor;
    }

    //Privates
    //무기 수만큼 줄 프리팹을 만들고(늘리기만 한다), 남는 줄은 끈다
    private void RefreshRows()
    {
        IReadOnlyList<WeaponSynergy> weapons = lastSnapshot.Synergy.Weapons;
        while (rows.Count < weapons.Count) rows.Add(Instantiate(rowPrefab, transform));

        rowWeaponIds.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            bool active = i < weapons.Count;
            rows[i].gameObject.SetActive(active);
            if (!active) continue;

            rowWeaponIds.Add(weapons[i].Weapon.InstanceId);
            RectTransform rowRect = rows[i].Rect;
            UiBuilder.SetTopLeft(rowRect, padding - 6f, padding + titleHeight + i * rowHeight, rowRect.sizeDelta.x, rowHeight);

            WeaponSynergy weapon = weapons[i];
            rows[i].SetContent(GetClassColor(weapon.Weapon), BuildRowText(weapon));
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
        for (int i = 0; i < rows.Count; i++)
        {
            bool highlighted = i < rowWeaponIds.Count && highlightedWeaponId >= 0 && rowWeaponIds[i] == highlightedWeaponId;
            rows[i].SetHighlighted(highlighted);
        }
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
        UiBuilder.SetTopLeft((RectTransform)supportText.transform, padding, y, 400f, 60f);
        UiBuilder.SetTopLeft((RectTransform)bingoText.transform, padding, y + 64f, 400f, 36f);

        supportText.text = $"지원: {BuildSupportNames()}";
        bingoText.text = $"빙고 {lastSnapshot.Bingo.Count}줄";

        if (availableCellsText == null) return;

        GridModel grid = lastSnapshot.Grid;
        UiBuilder.SetTopLeft((RectTransform)availableCellsText.transform, padding, y + 104f, 400f, 36f);
        availableCellsText.text = $"사용 가능한 칸 {grid.UnlockedCount} / {grid.Width * grid.Height}";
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
}
