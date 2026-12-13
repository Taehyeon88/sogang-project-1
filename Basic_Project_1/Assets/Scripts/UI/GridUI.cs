using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//격자 화면. 레이아웃 스냅샷을 받아 8×8 셀(빈칸/등급 색 아이템 칸)과 아이템 이름 라벨을 Canvas에 그린다. 아이콘이 있는 아이템은 칸 색·라벨 대신 모양 전체를 덮는 아이콘 한 장을 그린다. 0명이 된 무기는 흑백으로, 조건을 어겨 효과가 꺼진 유물은 깜빡이게 표시한다. 잠겼던 칸이 열리면 그 칸 위에 해금 연출(자물쇠 열림·빛·바탕 전환)을 겹쳐 재생한다. 셀 스킨이 있으면 열린 칸 아래에 체스판 무늬 바탕 타일 층을 깐다. 계산 없이 표시만 한다.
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

    [Header("칸 타일")]
    [SerializeField, Tooltip("열린 칸 바탕 타일. 비우면 빈칸 색으로 칠한다")] private GridCellSkinSO cellSkin;

    [Header("잠긴 칸")]
    [SerializeField, Tooltip("잠긴 칸 외형(스프라이트·색). 비우면 잠긴 칸도 열린 칸처럼 그린다")] private LockedCellSkinSO lockedSkin;

    [Header("라벨")]
    [SerializeField] private int labelFontSize = 22;
    [SerializeField] private int labelMinFontSize = 10;
    [SerializeField, Tooltip("런타임에 만드는 글자에 쓸 폰트. 비우면 내장 폰트")] private Font labelFont;

    [Header("효과 꺼진 유물 깜빡임")]
    [SerializeField] private float blinkInterval = 0.5f;
    [SerializeField, Range(0f, 1f)] private float blinkDim = 0.6f;

    private Image[,] cells;
    private Image[,] tiles;
    private Outline[,] outlines;
    private Image[,] hatchImages;
    private Image[,] lockImages;
    private bool[,] lockedMask;
    private Vector2Int? lockedHoverCell;
    private bool lockedHoverAffordable = true;
    private readonly HashSet<Vector2Int> lockedRejectCells = new();
    private readonly List<Text> labels = new();
    private readonly List<(Vector2Int cell, Color color)> blinkCells = new();
    private readonly List<Image> icons = new();
    private readonly List<(Image icon, Color color)> blinkIcons = new();
    private Transform iconRoot;
    private bool blinkDimmed;
    private InventorySystem subscribed;
    private LayoutSnapshot lastSnapshot;
    private readonly HashSet<int> hiddenItemIds = new();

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
        tiles = null;
        outlines = new Outline[width, height];
        hatchImages = new Image[width, height];
        lockImages = new Image[width, height];
        lockedMask = new bool[width, height];
        lockedHoverCell = null;
        lockedRejectCells.Clear();
        float pitch = cellSize + spacing;
        RectTransform root = (RectTransform)transform;
        root.sizeDelta = new Vector2(width * pitch - spacing, height * pitch - spacing);

        if (cellSkin != null) CreateTiles(width, height);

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
                cells[x, y].color = EmptyColor;

                if (outlineWidth > 0f)
                {
                    Outline outline = cellObject.AddComponent<Outline>();
                    outline.effectColor = outlineColor;
                    outline.effectDistance = new Vector2(outlineWidth, outlineWidth);
                    outline.useGraphicAlpha = false;
                    outline.enabled = cellSkin == null;
                    outlines[x, y] = outline;
                }
            }
        }
    }

    //회수 연출 중 아이템을 도착할 때까지 숨긴다(다시 그려도 유지). 숨김 변경은 마지막 스냅샷으로 바로 다시 그린다
    public void SetItemHidden(int instanceId, bool hidden)
    {
        bool changed = hidden ? hiddenItemIds.Add(instanceId) : hiddenItemIds.Remove(instanceId);
        if (changed && lastSnapshot != null) Render(lastSnapshot);
    }

    public void Render(LayoutSnapshot snapshot)
    {
        lastSnapshot = snapshot;
        GridModel grid = snapshot.Grid;
        if (cells == null || cells.GetLength(0) != grid.Width || cells.GetLength(1) != grid.Height)
        {
            Initialize(grid.Width, grid.Height);
        }

        ClearLabels();
        blinkCells.Clear();
        blinkIcons.Clear();
        ActiveIconCount = 0;

        List<Vector2Int> newlyUnlocked = new();
        for (int x = 0; x < grid.Width; x++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                Vector2Int cell = new(x, y);
                bool wasLocked = lockedMask[x, y];
                cells[x, y].color = EmptyColor;
                lockedMask[x, y] = grid.IsLocked(cell);
                if (wasLocked && !lockedMask[x, y]) newlyUnlocked.Add(cell);
            }
        }
        RefreshLockedCells();
        foreach (Vector2Int cell in newlyUnlocked) PlayUnlockEffect(cell);

        foreach (PlacedItem item in grid.Items)
        {
            if (hiddenItemIds.Contains(item.InstanceId)) continue;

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

    //마지막으로 그린 격자에서 잠긴 칸인지(격자 밖은 false)
    public bool IsLockedCell(Vector2Int cell)
    {
        return IsInside(cell) && lockedMask[cell.x, cell.y];
    }

    //잠긴 칸 위에 마우스가 있을 때 그 칸만 호버 상태로 바꾼다(null이면 해제). 잠긴 칸이 아니면 무시한다. affordable이 false(유물 조각 부족)면 해금 불가 색으로 그린다
    public void SetLockedHover(Vector2Int? cell, bool affordable = true)
    {
        Vector2Int? next = cell.HasValue && IsLockedCell(cell.Value) ? cell : null;
        if (lockedHoverCell == next && lockedHoverAffordable == affordable) return;

        lockedHoverCell = next;
        lockedHoverAffordable = affordable;
        RefreshLockedCells();
    }

    //드래그 중인 아이템이 겹친 잠긴 칸들을 배치 불가 상태로 바꾼다(null·빈 목록이면 해제)
    public void SetLockedReject(IEnumerable<Vector2Int> cellList)
    {
        HashSet<Vector2Int> next = new();
        if (cellList != null)
        {
            foreach (Vector2Int cell in cellList)
            {
                if (IsLockedCell(cell)) next.Add(cell);
            }
        }
        if (next.SetEquals(lockedRejectCells)) return;

        lockedRejectCells.Clear();
        lockedRejectCells.UnionWith(next);
        RefreshLockedCells();
    }

    //잠긴 칸의 현재 상태. 잠긴 칸이 아니면 false
    public bool TryGetLockedState(Vector2Int cell, out LockedCellStateType state)
    {
        state = LockedCellStateType.LOCKED;
        if (!IsLockedCell(cell)) return false;

        if (lockedRejectCells.Contains(cell)) state = LockedCellStateType.REJECT;
        else if (lockedHoverCell == cell) state = lockedHoverAffordable ? LockedCellStateType.HOVER : LockedCellStateType.HOVER_POOR;
        return true;
    }

    //셀의 화면 사각형(왼쪽 아래 기준, 툴팁 위치용)
    public Rect GetCellScreenRect(Vector2Int cell)
    {
        RectTransform root = (RectTransform)transform;
        Vector2 origin = Vector2.Scale(root.rect.size, root.pivot);
        Camera eventCamera = GetEventCamera();
        Vector2 local = CellToAnchoredPosition(cell) - origin;
        Vector2 min = RectTransformUtility.WorldToScreenPoint(eventCamera, root.TransformPoint(local));
        Vector2 max = RectTransformUtility.WorldToScreenPoint(eventCamera, root.TransformPoint(local + new Vector2(cellSize, cellSize)));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    public Image GetLockImage(Vector2Int cell)
    {
        return lockImages != null && IsInside(cell) ? lockImages[cell.x, cell.y] : null;
    }

    public Image GetTileImage(Vector2Int cell)
    {
        return tiles != null && IsInside(cell) ? tiles[cell.x, cell.y] : null;
    }

    public Image GetHatchImage(Vector2Int cell)
    {
        return hatchImages != null && IsInside(cell) ? hatchImages[cell.x, cell.y] : null;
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
    //열린 칸의 빈칸 색. 타일이 바탕을 그리면 투명으로 둔다
    private Color EmptyColor => cellSkin != null ? Color.clear : emptyColor;

    //셀 아래(첫 자식)에 바탕 타일 층을 만든다. 전체 격자 기준: 왼쪽 위 = 모서리, 왼쪽 열 = 왼쪽 선, 윗줄 = 왼쪽 선을 시계 방향 90° 돌린 것. 왼쪽 위부터 체스판 무늬
    private void CreateTiles(int width, int height)
    {
        GameObject container = new("Tiles", typeof(RectTransform));
        container.transform.SetParent(transform, false);
        container.transform.SetAsFirstSibling();
        StretchFull((RectTransform)container.transform);

        tiles = new Image[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                bool light = (x + (height - 1 - y)) % 2 == 0;
                Sprite sprite;
                float rotation = 0f;
                if (x == 0 && y == height - 1)
                {
                    sprite = light ? cellSkin.LightCorner : cellSkin.DarkCorner;
                }
                else if (x == 0)
                {
                    sprite = light ? cellSkin.LightLeftEdge : cellSkin.DarkLeftEdge;
                }
                else if (y == height - 1)
                {
                    sprite = light ? cellSkin.LightLeftEdge : cellSkin.DarkLeftEdge;
                    rotation = -90f;
                }
                else
                {
                    sprite = light ? cellSkin.LightInner : cellSkin.DarkInner;
                }

                Vector2Int cell = new(x, y);
                GameObject tileObject = new($"Tile_{x}_{y}", typeof(RectTransform), typeof(Image));
                tileObject.transform.SetParent(container.transform, false);

                RectTransform rect = (RectTransform)tileObject.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(cellSize, cellSize);
                rect.anchoredPosition = CellToAnchoredPosition(cell) + new Vector2(cellSize, cellSize) / 2f;
                rect.localRotation = Quaternion.Euler(0f, 0f, rotation);

                Image tile = tileObject.GetComponent<Image>();
                tile.sprite = sprite;
                tile.raycastTarget = false;
                tiles[x, y] = tile;
            }
        }
    }

    //해금된 칸 위에 연출 오버레이(잠긴 바탕·닫힌 자물쇠·빛)를 겹친다. 오버레이는 칸 상태와 무관한 장식이라 연출 중에도 칸에 아이템을 놓을 수 있다
    private void PlayUnlockEffect(Vector2Int cell)
    {
        if (lockedSkin == null) return;

        GameObject root = new($"UnlockFx_{cell.x}_{cell.y}", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = Vector2.zero;
        rootRect.sizeDelta = new Vector2(cellSize, cellSize);
        rootRect.anchoredPosition = CellToAnchoredPosition(cell);

        Image fill = CreateFxImage(root.transform, "Fill", null, lockedSkin.LockedFill);
        StretchFull((RectTransform)fill.transform);

        Image lockIcon = CreateFxImage(root.transform, "Lock", lockedSkin.LockSprite, lockedSkin.LockedIcon);
        SetCenteredSize((RectTransform)lockIcon.transform, lockedSkin.LockSprite, lockedSkin.LockHeight);

        Image flash = null;
        if (lockedSkin.UnlockFlashSprite != null)
        {
            flash = CreateFxImage(root.transform, "Flash", lockedSkin.UnlockFlashSprite, new Color(1f, 1f, 1f, 0f));
            RectTransform flashRect = (RectTransform)flash.transform;
            flashRect.anchorMin = new Vector2(0.5f, 0.5f);
            flashRect.anchorMax = new Vector2(0.5f, 0.5f);
            flashRect.pivot = new Vector2(0.5f, 0.5f);
            flashRect.sizeDelta = new Vector2(cellSize, cellSize) * lockedSkin.UnlockFlashScale;
        }

        if (Application.isPlaying && isActiveAndEnabled) StartCoroutine(AnimateUnlock(root, fill, lockIcon, flash));
    }

    //연출: (지연) → 열린 자물쇠로 바꿔 위로 떠오르며 사라짐 + 빛 0→최대→0 + 잠긴 바탕이 사라지며 열린 칸이 드러남. 모두 unscaled time
    private IEnumerator AnimateUnlock(GameObject root, Image fill, Image lockIcon, Image flash)
    {
        LockedCellSkinSO skin = lockedSkin;
        for (float wait = 0f; wait < skin.UnlockEffectDelay; wait += Time.unscaledDeltaTime)
        {
            if (root == null) yield break;
            yield return null;
        }
        if (root == null) yield break;

        lockIcon.sprite = skin.UnlockableLockSprite != null ? skin.UnlockableLockSprite : skin.LockSprite;
        lockIcon.color = skin.HoverIcon;
        RectTransform lockRect = (RectTransform)lockIcon.transform;
        float total = Mathf.Max(skin.UnlockFlashDuration, skin.UnlockLockFadeDuration, skin.UnlockFillFadeStart + skin.UnlockFillFadeDuration);

        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            if (root == null) yield break;

            float lockT = Mathf.Clamp01(t / skin.UnlockLockFadeDuration);
            lockIcon.color = WithAlpha(skin.HoverIcon, 1f - lockT);
            lockRect.anchoredPosition = new Vector2(0f, skin.UnlockLockRise * lockT);

            float fillT = Mathf.Clamp01((t - skin.UnlockFillFadeStart) / skin.UnlockFillFadeDuration);
            fill.color = WithAlpha(skin.LockedFill, 1f - fillT);

            if (flash != null)
            {
                float peak = skin.UnlockFlashPeak;
                float alpha = t < peak ? t / peak : 1f - Mathf.Clamp01((t - peak) / Mathf.Max(0.0001f, skin.UnlockFlashDuration - peak));
                flash.color = WithAlpha(Color.white, alpha);
            }
            yield return null;
        }

        if (root != null) DestroyObject(root);
    }

    private static Image CreateFxImage(Transform parent, string name, Sprite sprite, Color color)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetCenteredSize(RectTransform rect, Sprite sprite, float height)
    {
        float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(height * aspect, height);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, color.a * alpha);
    }

    //잠긴 칸마다 상태(기본·호버·배치 불가)에 맞는 바탕·외곽선·자물쇠 색을 입히고, 빗금·자물쇠 자식은 처음 필요할 때 만든다. 열린 칸의 장식은 끈다
    private void RefreshLockedCells()
    {
        for (int x = 0; x < cells.GetLength(0); x++)
        {
            for (int y = 0; y < cells.GetLength(1); y++)
            {
                Vector2Int cell = new(x, y);
                bool locked = lockedSkin != null && lockedMask[x, y];
                if (hatchImages[x, y] != null) hatchImages[x, y].gameObject.SetActive(locked);
                if (lockImages[x, y] != null) lockImages[x, y].gameObject.SetActive(locked);
                if (outlines[x, y] != null) outlines[x, y].enabled = locked || cellSkin == null;
                if (!locked)
                {
                    if (outlines[x, y] != null) outlines[x, y].effectColor = outlineColor;
                    continue;
                }

                EnsureLockDecor(x, y);
                TryGetLockedState(cell, out LockedCellStateType state);
                GetLockedColors(state, out Color fill, out Color edge, out Color icon);

                cells[x, y].color = fill;
                if (outlines[x, y] != null) outlines[x, y].effectColor = edge;
                lockImages[x, y].color = icon;
                lockImages[x, y].sprite = state == LockedCellStateType.HOVER && lockedSkin.UnlockableLockSprite != null ? lockedSkin.UnlockableLockSprite : lockedSkin.LockSprite;
                hatchImages[x, y].color = new Color(1f, 1f, 1f, lockedSkin.HatchAlpha);
            }
        }
    }

    private void GetLockedColors(LockedCellStateType state, out Color fill, out Color edge, out Color icon)
    {
        switch (state)
        {
            case LockedCellStateType.HOVER:
                fill = lockedSkin.HoverFill; edge = lockedSkin.HoverOutline; icon = lockedSkin.HoverIcon;
                break;
            case LockedCellStateType.REJECT:
            case LockedCellStateType.HOVER_POOR:
                fill = lockedSkin.RejectFill; edge = lockedSkin.RejectOutline; icon = lockedSkin.RejectIcon;
                break;
            default:
                fill = lockedSkin.LockedFill; edge = lockedSkin.LockedOutline; icon = lockedSkin.LockedIcon;
                break;
        }
    }

    //빗금(칸 전체, Tiled)과 자물쇠(가운데) 자식을 만든다. 둘 다 레이캐스트를 받지 않는다
    private void EnsureLockDecor(int x, int y)
    {
        if (hatchImages[x, y] != null) return;

        Transform cellTransform = cells[x, y].transform;

        GameObject hatchObject = new("Hatch", typeof(RectTransform), typeof(Image));
        hatchObject.transform.SetParent(cellTransform, false);
        RectTransform hatchRect = (RectTransform)hatchObject.transform;
        hatchRect.anchorMin = Vector2.zero;
        hatchRect.anchorMax = Vector2.one;
        hatchRect.offsetMin = Vector2.zero;
        hatchRect.offsetMax = Vector2.zero;
        Image hatch = hatchObject.GetComponent<Image>();
        hatch.sprite = lockedSkin.HatchSprite;
        hatch.type = Image.Type.Tiled;
        hatch.pixelsPerUnitMultiplier = lockedSkin.HatchSprite != null ? lockedSkin.HatchSprite.rect.width / lockedSkin.HatchTileSize : 1f;
        hatch.raycastTarget = false;
        hatchImages[x, y] = hatch;

        GameObject lockObject = new("Lock", typeof(RectTransform), typeof(Image));
        lockObject.transform.SetParent(cellTransform, false);
        RectTransform lockRect = (RectTransform)lockObject.transform;
        lockRect.anchorMin = new Vector2(0.5f, 0.5f);
        lockRect.anchorMax = new Vector2(0.5f, 0.5f);
        lockRect.pivot = new Vector2(0.5f, 0.5f);
        Image lockImage = lockObject.GetComponent<Image>();
        lockImage.sprite = lockedSkin.LockSprite;
        lockImage.preserveAspect = true;
        lockImage.raycastTarget = false;
        float aspect = lockedSkin.LockSprite != null ? lockedSkin.LockSprite.rect.width / lockedSkin.LockSprite.rect.height : 1f;
        lockRect.sizeDelta = new Vector2(lockedSkin.LockHeight * aspect, lockedSkin.LockHeight);
        lockImages[x, y] = lockImage;
    }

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
            cells[cell.x, cell.y].color = blinkDimmed ? Color.Lerp(color, EmptyColor, blinkDim) : color;
        }
        foreach ((Image icon, Color color) in blinkIcons)
        {
            icon.color = blinkDimmed ? Color.Lerp(color, EmptyColor, blinkDim) : color;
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
