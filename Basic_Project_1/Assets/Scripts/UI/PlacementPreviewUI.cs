using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//배치 미리보기 화면. 드래그 중 초록/빨강 청크, 교체로 밀려날 아이템의 주황 외곽선, 반투명 고스트(아이콘이 있으면 아이콘 한 장), 원래 자리 표시, 유물 표식 글자, 무기 요약·불가 사유 정보 문구를 격자 위에 그린다(인원 변화량은 부대 패널이 표시). 고스트만 중첩 Canvas(overrideSorting)로 강화 창·패널·팝업·토스트 등 모든 UI 위에 그린다.
public class PlacementPreviewUI : MonoBehaviour
{
    public int ActiveChunkCount { get; private set; }
    public int ActiveGhostCount { get; private set; }
    public bool IsGhostIconVisible => ghostIcon != null && ghostIcon.gameObject.activeSelf;
    public Image GhostIcon => ghostIcon;
    public int ActiveOriginCount { get; private set; }
    public int ActiveMarkerCount { get; private set; }
    public int ActiveOutlineCount { get; private set; }
    public string InfoMessage => infoText != null ? infoText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private GridUI gridUI;
    [SerializeField] private Text infoText;

    [Header("색")]
    [SerializeField] private Color validColor = new Color(0.2f, 0.9f, 0.3f, 0.45f);
    [SerializeField] private Color invalidColor = new Color(0.95f, 0.2f, 0.2f, 0.45f);
    [SerializeField] private Color replaceColor = new Color(1f, 0.6f, 0.1f, 0.5f);
    [SerializeField] private Color originColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color markerPlusColor = new Color(0.1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color markerMinusColor = new Color(0.95f, 0.15f, 0.15f, 1f);
    [SerializeField] private Color markerNoEffectColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
    [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.55f;

    [Header("표식 글자")]
    [SerializeField] private int markerFontSize = 40;
    [SerializeField, Tooltip("런타임에 만드는 글자에 쓸 폰트. 비우면 내장 폰트")] private Font labelFont;

    [Header("교체 외곽선 (색은 replaceColor)")]
    [SerializeField] private float outlineThickness = 6f;

    [Header("그리기 순서")]
    [Tooltip("고스트의 정렬 순서. 루트 캔버스(0)보다 크면 모든 UI 위에 그려진다")]
    [SerializeField] private int ghostSortingOrder = 100;

    private readonly List<Image> originImages = new();
    private readonly List<Image> chunkImages = new();
    private readonly List<Image> ghostImages = new();
    private readonly List<Image> outlineImages = new();
    private readonly List<Text> markerTexts = new();
    private Image ghostIcon;
    private Transform originRoot;
    private Transform chunkRoot;
    private Transform ghostRoot;
    private Canvas ghostCanvas;
    private Transform outlineRoot;
    private Transform markerRoot;
    private DragDropSystem subscribed;

    private void OnEnable()
    {
        subscribed = DragDropSystem.Instance;
        if (subscribed != null) subscribed.OnPreviewChanged += Show;
        Hide();
    }

    private void OnDisable()
    {
        if (subscribed != null) subscribed.OnPreviewChanged -= Show;
        subscribed = null;
        Hide();
    }

    //Publics
    public void Show(PlacementPreview preview)
    {
        if (preview == null)
        {
            Hide();
            return;
        }

        EnsureRoots();
        SyncRect();

        bool valid = preview.CanDrop;
        Color zoneColor = valid ? validColor : invalidColor;

        //대기 슬롯에서 집은 아이템은 격자에 원래 자리가 없다
        List<(Vector2Int cell, Color color)> origins = new();
        if (!preview.FromTray)
        {
            foreach (Vector2Int cell in preview.Original.GetOccupiedCells()) origins.Add((cell, originColor));
        }
        ActiveOriginCount = ApplyImages(originImages, originRoot, origins);

        List<(Vector2Int cell, Color color)> chunks = new();
        List<(Vector2Int cell, Color color)> ghosts = new();
        Sprite sprite = ItemVisuals.GetIcon(preview.Original.Data, preview.Original.Item?.Generation, preview.Original.Item?.Rarity ?? RarityType.COMMON);
        bool useIcon = sprite != null && preview.Candidate != null;
        Color ghostColor = valid ? (useIcon ? Color.white : GetTint(preview.Original)) : invalidColor;
        ghostColor.a = ghostAlpha;
        HashSet<Vector2Int> chunkCells = new();
        List<Vector2Int> lockedCells = new();
        foreach (Vector2Int cell in preview.CandidateCells)
        {
            if (!useIcon) ghosts.Add((cell, ghostColor));

            //잠긴 칸은 청크 대신 칸 자체를 배치 불가 색으로 바꿔 원인 칸이 보이게 한다
            if (gridUI.IsLockedCell(cell))
            {
                lockedCells.Add(cell);
                continue;
            }
            if (gridUI.IsInside(cell) && chunkCells.Add(cell)) chunks.Add((cell, zoneColor));
        }
        gridUI.SetLockedReject(lockedCells);

        //교체하면 밀려날 아이템은 주황 외곽선으로 표시한다
        bool showOutline = valid && preview.IsReplace && preview.Displaced != null;
        ActiveOutlineCount = ApplyOutline(showOutline ? preview.Displaced.GetOccupiedCells() : null);
        ActiveChunkCount = ApplyImages(chunkImages, chunkRoot, chunks);
        ApplyGhostSorting();
        ActiveGhostCount = ApplyImages(ghostImages, ghostRoot, ghosts);
        ApplyGhostIcon(useIcon ? sprite : null, preview.Candidate, ghostColor);

        ActiveMarkerCount = ApplyMarkers(preview.Markers);
        SetInfo(BuildInfo(preview));
    }

    public void Hide()
    {
        SetPoolActive(originImages);
        SetPoolActive(chunkImages);
        SetPoolActive(ghostImages);
        SetPoolActive(outlineImages);
        if (ghostIcon != null) ghostIcon.gameObject.SetActive(false);
        foreach (Text text in markerTexts) text.gameObject.SetActive(false);
        if (gridUI != null) gridUI.SetLockedReject(null);

        ActiveChunkCount = 0;
        ActiveGhostCount = 0;
        ActiveOriginCount = 0;
        ActiveMarkerCount = 0;
        ActiveOutlineCount = 0;
        SetInfo(string.Empty);
    }

    public Color GetChunkColor(int index)
    {
        return chunkImages[index].color;
    }

    //Privates
    private void EnsureRoots()
    {
        if (originRoot != null) return;

        originRoot = CreateRoot("Origin");
        chunkRoot = CreateRoot("Chunks");
        ghostRoot = CreateRoot("Ghost");
        ghostCanvas = ghostRoot.gameObject.AddComponent<Canvas>();
        ApplyGhostSorting();
        outlineRoot = CreateRoot("Outline");
        markerRoot = CreateRoot("Markers");

        if (infoText != null && infoText.font == null)
        {
            infoText.font = labelFont != null ? labelFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }

    //고스트를 다른 UI 위에 그린다. 비활성 상태에서 설정하면 안 먹을 수 있어 Show마다 다시 적용한다
    private void ApplyGhostSorting()
    {
        if (ghostCanvas == null) return;

        ghostCanvas.overrideSorting = true;
        ghostCanvas.sortingOrder = ghostSortingOrder;
    }

    private Transform CreateRoot(string rootName)
    {
        GameObject root = new(rootName, typeof(RectTransform));
        root.transform.SetParent(transform, false);

        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return root.transform;
    }

    //오버레이를 GridUI와 같은 위치·크기로 맞춘다(GridUI는 자식을 다시 만들 수 있어 형제로 둔다)
    private void SyncRect()
    {
        RectTransform self = (RectTransform)transform;
        RectTransform source = (RectTransform)gridUI.transform;
        self.anchorMin = source.anchorMin;
        self.anchorMax = source.anchorMax;
        self.pivot = source.pivot;
        self.anchoredPosition = source.anchoredPosition;
        self.sizeDelta = source.sizeDelta;
    }

    private int ApplyImages(List<Image> pool, Transform parent, List<(Vector2Int cell, Color color)> items)
    {
        while (pool.Count < items.Count) pool.Add(CreateImage(parent));

        for (int i = 0; i < pool.Count; i++)
        {
            bool active = i < items.Count;
            pool[i].gameObject.SetActive(active);
            if (!active) continue;

            RectTransform rect = (RectTransform)pool[i].transform;
            rect.anchoredPosition = gridUI.CellToAnchoredPosition(items[i].cell);
            pool[i].color = items[i].color;
        }
        return items.Count;
    }

    //아이콘이 있는 아이템의 고스트: 칸별 사각형 대신 아이콘 한 장을 후보 위치·회전에 맞춰 그린다. sprite가 null이면 숨긴다
    private void ApplyGhostIcon(Sprite sprite, PlacedItem candidate, Color color)
    {
        if (sprite == null)
        {
            if (ghostIcon != null) ghostIcon.gameObject.SetActive(false);
            return;
        }

        if (ghostIcon == null) ghostIcon = CreateImage(ghostRoot);

        ghostIcon.gameObject.SetActive(true);
        ghostIcon.sprite = sprite;
        ghostIcon.color = color;
        gridUI.PlaceItemIcon((RectTransform)ghostIcon.transform, candidate.Shape, candidate.Position, candidate.Rotation);
    }

    //아이템 칸들의 바깥 변(이웃 칸이 같은 아이템이 아닌 변)마다 가는 띠를 그려 외곽선을 만든다. cells가 null이면 모두 숨긴다
    private int ApplyOutline(Vector2Int[] cells)
    {
        List<(Vector2 position, Vector2 size)> edges = new();
        if (cells != null)
        {
            HashSet<Vector2Int> owned = new(cells);
            float size = gridUI.CellSize;
            float thickness = outlineThickness;
            foreach (Vector2Int cell in cells)
            {
                if (!gridUI.IsInside(cell)) continue;

                Vector2 origin = gridUI.CellToAnchoredPosition(cell);
                if (!owned.Contains(cell + Vector2Int.left)) edges.Add((origin, new Vector2(thickness, size)));
                if (!owned.Contains(cell + Vector2Int.right)) edges.Add((origin + new Vector2(size - thickness, 0f), new Vector2(thickness, size)));
                if (!owned.Contains(cell + Vector2Int.down)) edges.Add((origin, new Vector2(size, thickness)));
                if (!owned.Contains(cell + Vector2Int.up)) edges.Add((origin + new Vector2(0f, size - thickness), new Vector2(size, thickness)));
            }
        }

        while (outlineImages.Count < edges.Count) outlineImages.Add(CreateImage(outlineRoot));

        for (int i = 0; i < outlineImages.Count; i++)
        {
            bool active = i < edges.Count;
            outlineImages[i].gameObject.SetActive(active);
            if (!active) continue;

            RectTransform rect = (RectTransform)outlineImages[i].transform;
            rect.anchoredPosition = edges[i].position;
            rect.sizeDelta = edges[i].size;
            outlineImages[i].color = replaceColor;
        }
        return edges.Count;
    }

    private Image CreateImage(Transform parent)
    {
        GameObject imageObject = new("Cell", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(gridUI.CellSize, gridUI.CellSize);

        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private int ApplyMarkers(IReadOnlyList<MarkerPreview> markers)
    {
        List<MarkerPreview> visible = new();
        foreach (MarkerPreview marker in markers)
        {
            if (gridUI.IsInside(marker.Cell)) visible.Add(marker);
        }

        while (markerTexts.Count < visible.Count) markerTexts.Add(CreateMarkerText());

        for (int i = 0; i < markerTexts.Count; i++)
        {
            bool active = i < visible.Count;
            markerTexts[i].gameObject.SetActive(active);
            if (!active) continue;

            MarkerPreview marker = visible[i];
            RectTransform rect = (RectTransform)markerTexts[i].transform;
            rect.anchoredPosition = gridUI.CellToAnchoredPosition(marker.Cell);
            markerTexts[i].text = marker.Value > 0 ? $"+{marker.Value}" : marker.Value.ToString();
            markerTexts[i].color = GetMarkerColor(marker);
        }
        return visible.Count;
    }

    private Text CreateMarkerText()
    {
        GameObject textObject = new("Marker", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(markerRoot, false);

        RectTransform rect = (RectTransform)textObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(gridUI.CellSize, gridUI.CellSize);

        Text text = textObject.GetComponent<Text>();
        text.font = labelFont != null ? labelFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = markerFontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    private Color GetMarkerColor(MarkerPreview marker)
    {
        if (!marker.HitsWeapon) return markerNoEffectColor;
        return marker.Value > 0 ? markerPlusColor : markerMinusColor;
    }

    private Color GetTint(PlacedItem item)
    {
        return gridUI != null ? gridUI.GetItemColor(item) : Color.white;
    }

    private static void SetPoolActive(List<Image> pool)
    {
        foreach (Image image in pool) image.gameObject.SetActive(false);
    }

    private void SetInfo(string message)
    {
        if (infoText != null) infoText.text = message;
    }

    private static string BuildInfo(PlacementPreview preview)
    {
        StringBuilder builder = new();
        if (!preview.CanDrop)
        {
            builder.Append("배치할 수 없음: ").Append(GetReason(preview.Type));
            return builder.ToString();
        }

        if (preview.IsReplace && preview.Displaced != null)
        {
            builder.AppendLine($"교체: {GetItemName(preview.Displaced)} → 창고");
        }

        WeaponSynergy self = preview.CandidateSynergy;
        if (self != null)
        {
            builder.AppendLine($"{GetItemName(preview.Original)} → {GetClassName(self.Weapon)} ×{self.Headcount}");
            if (self.AttackMode != null) builder.AppendLine($"공격 방식: {self.AttackMode.DisplayName}");
        }

        return builder.ToString().TrimEnd();
    }

    private static string GetReason(PlaceCheckType type)
    {
        switch (type)
        {
            case PlaceCheckType.OUT_OF_BOUNDS: return "격자 밖";
            case PlaceCheckType.LOCKED: return "잠긴 칸";
            case PlaceCheckType.OVERLAP: return "아이템 여러 개와 겹침";
            case PlaceCheckType.REPLACE: return "창고가 가득 참";
            default: return string.Empty;
        }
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
}
