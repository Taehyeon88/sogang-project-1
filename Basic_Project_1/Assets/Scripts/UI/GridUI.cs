using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//격자 화면. 레이아웃 스냅샷을 받아 8×8 셀(빈칸/등급 색 아이템 칸)과 아이템 이름 라벨을 Canvas에 그린다. 아이콘이 있는 아이템은 칸 색·라벨 대신 모양 전체를 덮는 아이콘 한 장을 그린다. 0명이 된 무기는 흑백으로, 조건을 어겨 효과가 꺼진 유물은 깜빡이게 표시한다. 계산 없이 표시만 한다.
public class GridUI : MonoBehaviour
{
    public int LabelCount => labels.Count;
    public float CellSize => cellSize;
    public int BlinkingCellCount => blinkCells.Count;
    public int ActiveIconCount { get; private set; }

    [Header("크기")]
    [SerializeField] private float cellSize = 80f;
    [SerializeField] private float spacing = 4f;

    [Header("색")]
    [SerializeField] private Color emptyColor = new Color(0.18f, 0.18f, 0.2f, 1f);
    [SerializeField] private Color defaultItemColor = Color.white;
    [SerializeField, Tooltip("칸 외곽선 색. 칸 수를 구분할 수 있게 칸 색보다 밝게")] private Color outlineColor = new Color(0.6f, 0.6f, 0.65f, 1f);
    [SerializeField, Tooltip("칸 외곽선 두께(px). 0이면 외곽선 없음")] private float outlineWidth = 2f;
    [SerializeField] private Color labelColor = Color.black;
    [SerializeField, Tooltip("인원 0명인 무기의 아이콘에 곱하는 색")] private Color zeroHeadcountIconTint = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("라벨")]
    [SerializeField] private int labelFontSize = 22;
    [SerializeField] private int labelMinFontSize = 10;
    [SerializeField, Tooltip("런타임에 만드는 글자에 쓸 폰트. 비우면 내장 폰트")] private Font labelFont;

    [Header("효과 꺼진 유물 깜빡임")]
    [SerializeField] private float blinkInterval = 0.5f;
    [SerializeField, Range(0f, 1f)] private float blinkDim = 0.6f;

    private Image[,] cells;
    private readonly List<Text> labels = new();
    private readonly List<(Vector2Int cell, Color color)> blinkCells = new();
    private readonly List<Image> icons = new();
    private readonly List<(Image icon, Color color)> blinkIcons = new();
    private Transform iconRoot;
    private bool blinkDimmed;
    private InventorySystem subscribed;

    private void OnEnable()
    {
        subscribed = InventorySystem.Instance;
        if (subscribed == null) return;

        subscribed.OnLayoutChanged += Render;
        if (subscribed.Current != null) Render(subscribed.Current);
    }

    private void OnDisable()
    {
        if (subscribed != null) subscribed.OnLayoutChanged -= Render;
        subscribed = null;
    }

    private void Update()
    {
        if ((blinkCells.Count == 0 && blinkIcons.Count == 0) || blinkInterval <= 0f) return;

        SetBlinkDimmed(Mathf.FloorToInt(Time.unscaledTime / blinkInterval) % 2 == 1);
    }

    //Publics
    public void Initialize(int width, int height)
    {
        ClearChildren();

        cells = new Image[width, height];
        float pitch = cellSize + spacing;
        RectTransform root = (RectTransform)transform;
        root.sizeDelta = new Vector2(width * pitch - spacing, height * pitch - spacing);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject cellObject = new($"Cell_{x}_{y}", typeof(RectTransform), typeof(Image));
                cellObject.transform.SetParent(transform, false);

                RectTransform rect = (RectTransform)cellObject.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.zero;
                rect.sizeDelta = new Vector2(cellSize, cellSize);
                rect.anchoredPosition = CellToAnchoredPosition(new Vector2Int(x, y));

                cells[x, y] = cellObject.GetComponent<Image>();
                cells[x, y].color = emptyColor;

                if (outlineWidth > 0f)
                {
                    Outline outline = cellObject.AddComponent<Outline>();
                    outline.effectColor = outlineColor;
                    outline.effectDistance = new Vector2(outlineWidth, outlineWidth);
                    outline.useGraphicAlpha = false;
                }
            }
        }
    }

    public void Render(LayoutSnapshot snapshot)
    {
        GridModel grid = snapshot.Grid;
        if (cells == null || cells.GetLength(0) != grid.Width || cells.GetLength(1) != grid.Height)
        {
            Initialize(grid.Width, grid.Height);
        }

        ClearLabels();
        blinkCells.Clear();
        blinkIcons.Clear();
        ActiveIconCount = 0;

        for (int x = 0; x < grid.Width; x++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                cells[x, y].color = emptyColor;
            }
        }

        foreach (PlacedItem item in grid.Items)
        {
            bool blinking = !RelicRules.IsActive(grid, item);
            Sprite sprite = ItemVisuals.GetIcon(item.Data, item.Item?.Generation, item.Item?.Rarity ?? RarityType.COMMON);
            if (sprite != null)
            {
                ShowIcon(snapshot, item, sprite, blinking);
                continue;
            }

            Color color = GetDisplayColor(snapshot, item);
            foreach (Vector2Int cell in item.GetOccupiedCells())
            {
                cells[cell.x, cell.y].color = color;
                if (blinking) blinkCells.Add((cell, color));
            }
            CreateLabel(item);
        }

        for (int i = ActiveIconCount; i < icons.Count; i++) icons[i].gameObject.SetActive(false);
        ApplyBlink();
    }

    //아이콘 한 장을 아이템 모양에 맞춘다. 크기는 회전 0 기준 칸 수(1칸 = 칸 크기 + 간격), 위치는 회전한 모양이 차지하는 사각 영역의 중심, 회전은 시계 방향 90°씩
    public void PlaceItemIcon(RectTransform rect, ItemShape shape, Vector2Int position, int rotation)
    {
        float pitch = cellSize + spacing;
        Vector2 baseSize = shape.GetSize(0);
        Vector2 rotatedSize = shape.GetSize(rotation);

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = baseSize * pitch;
        rect.anchoredPosition = CellToAnchoredPosition(position) + (rotatedSize * pitch - new Vector2(spacing, spacing)) / 2f;
        rect.localRotation = Quaternion.Euler(0f, 0f, -90f * ItemShape.NormalizeRotation(rotation));
    }

    public Image GetIconImage(int index)
    {
        return icons[index];
    }

    //깜빡임 단계를 바꾼다(true = 어두운 단계). Update가 unscaled time으로 번갈아 부른다
    public void SetBlinkDimmed(bool dimmed)
    {
        if (blinkDimmed == dimmed) return;

        blinkDimmed = dimmed;
        ApplyBlink();
    }

    //셀의 왼쪽 아래 모서리 위치(GridUI 기준 anchoredPosition). (0,0)이 왼쪽 아래, y는 위로 증가
    public Vector2 CellToAnchoredPosition(Vector2Int cell)
    {
        float pitch = cellSize + spacing;
        return new Vector2(cell.x * pitch, cell.y * pitch);
    }

    public Image GetCellImage(Vector2Int cell)
    {
        return cells[cell.x, cell.y];
    }

    public bool IsInside(Vector2Int cell)
    {
        return cells != null && cell.x >= 0 && cell.x < cells.GetLength(0) && cell.y >= 0 && cell.y < cells.GetLength(1);
    }

    //화면 좌표 → 셀 좌표. 격자 밖이면 범위 밖 셀 좌표(음수·초과)를 그대로 돌려준다(고스트가 격자 밖에 걸칠 때 필요)
    public Vector2Int ScreenPointToCell(Vector2 screenPoint)
    {
        RectTransform root = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, GetEventCamera(), out Vector2 local);

        Vector2 fromBottomLeft = local + Vector2.Scale(root.rect.size, root.pivot);
        float pitch = cellSize + spacing;
        return new Vector2Int(Mathf.FloorToInt(fromBottomLeft.x / pitch), Mathf.FloorToInt(fromBottomLeft.y / pitch));
    }

    public bool TryGetCellAtScreenPoint(Vector2 screenPoint, out Vector2Int cell)
    {
        cell = ScreenPointToCell(screenPoint);
        return IsInside(cell);
    }

    //아이템 칸 색 = 등급 색(등급 표가 없으면 기본 아이템 색)
    public Color GetItemColor(PlacedItem item)
    {
        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        return item.Item != null ? RarityLookup.GetColor(rarityTable, item.Item.Rarity, defaultItemColor) : defaultItemColor;
    }

    //아이템이 차지한 셀 전체를 감싸는 화면 사각형(팝업 위치용)
    public Rect GetItemScreenRect(PlacedItem item)
    {
        RectTransform root = (RectTransform)transform;
        Vector2 origin = Vector2.Scale(root.rect.size, root.pivot);
        Camera eventCamera = GetEventCamera();
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);

        foreach (Vector2Int cell in item.GetOccupiedCells())
        {
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 offset = new((corner & 1) * cellSize, ((corner >> 1) & 1) * cellSize);
                Vector2 local = CellToAnchoredPosition(cell) + offset - origin;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(eventCamera, root.TransformPoint(local));
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    //Privates
    private Camera GetEventCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    //격자에 그리는 색 = 등급 색. 인원이 0명인 무기는 색을 빼고 흑백으로 그린다
    private Color GetDisplayColor(LayoutSnapshot snapshot, PlacedItem item)
    {
        Color color = GetItemColor(item);
        WeaponSynergy synergy = snapshot.Synergy != null ? snapshot.Synergy.Get(item.InstanceId) : null;
        if (synergy == null || synergy.Headcount > 0) return color;

        float gray = color.grayscale;
        return new Color(gray, gray, gray, color.a);
    }

    private void ApplyBlink()
    {
        foreach ((Vector2Int cell, Color color) in blinkCells)
        {
            cells[cell.x, cell.y].color = blinkDimmed ? Color.Lerp(color, emptyColor, blinkDim) : color;
        }
        foreach ((Image icon, Color color) in blinkIcons)
        {
            icon.color = blinkDimmed ? Color.Lerp(color, emptyColor, blinkDim) : color;
        }
    }

    //아이콘이 있는 아이템: 칸은 빈칸 색으로 두고 아이콘 한 장을 모양에 맞춰 올린다. 인원 0명인 무기는 어둡게 물들인다
    private void ShowIcon(LayoutSnapshot snapshot, PlacedItem item, Sprite sprite, bool blinking)
    {
        if (ActiveIconCount == icons.Count) icons.Add(CreateIcon());

        Image icon = icons[ActiveIconCount];
        ActiveIconCount++;

        WeaponSynergy synergy = snapshot.Synergy != null ? snapshot.Synergy.Get(item.InstanceId) : null;
        Color color = synergy != null && synergy.Headcount <= 0 ? zeroHeadcountIconTint : Color.white;

        icon.gameObject.SetActive(true);
        icon.sprite = sprite;
        icon.color = color;
        PlaceItemIcon((RectTransform)icon.transform, item.Shape, item.Position, item.Rotation);
        if (blinking) blinkIcons.Add((icon, color));
    }

    //아이콘 루트는 처음 필요할 때 셀 뒤(위)에 만든다
    private Image CreateIcon()
    {
        if (iconRoot == null)
        {
            GameObject rootObject = new("Icons", typeof(RectTransform));
            rootObject.transform.SetParent(transform, false);

            RectTransform rootRect = (RectTransform)rootObject.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            iconRoot = rootObject.transform;
        }

        GameObject iconObject = new("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(iconRoot, false);

        Image icon = iconObject.GetComponent<Image>();
        icon.raycastTarget = false;
        return icon;
    }

    private void CreateLabel(PlacedItem item)
    {
        Vector2Int anchorCell = GetLabelCell(item);
        GameObject labelObject = new("Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(cells[anchorCell.x, anchorCell.y].transform, false);

        RectTransform rect = (RectTransform)labelObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text text = labelObject.GetComponent<Text>();
        text.font = labelFont != null ? labelFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = labelFontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = labelMinFontSize;
        text.resizeTextMaxSize = labelFontSize;
        text.color = labelColor;
        text.raycastTarget = false;
        text.text = GetLabelText(item);
        labels.Add(text);
    }

    //라벨을 붙일 셀: 점유 셀 중 가장 아래, 같다면 가장 왼쪽
    private static Vector2Int GetLabelCell(PlacedItem item)
    {
        Vector2Int best = default;
        bool first = true;
        foreach (Vector2Int cell in item.GetOccupiedCells())
        {
            if (first || cell.y < best.y || (cell.y == best.y && cell.x < best.x))
            {
                best = cell;
                first = false;
            }
        }
        return best;
    }

    private static string GetLabelText(PlacedItem item)
    {
        if (item.Data == null) return "?";
        if (item.Item != null) return ItemVisuals.GetLabel(item.Item);
        return string.IsNullOrEmpty(item.Data.DisplayName) ? item.Data.Id : item.Data.DisplayName;
    }

    private void ClearLabels()
    {
        foreach (Text label in labels)
        {
            if (label != null) DestroyObject(label.gameObject);
        }
        labels.Clear();
    }

    private void ClearChildren()
    {
        labels.Clear();
        icons.Clear();
        blinkIcons.Clear();
        iconRoot = null;
        ActiveIconCount = 0;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyObject(transform.GetChild(i).gameObject);
        }
    }

    private static void DestroyObject(GameObject target)
    {
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
