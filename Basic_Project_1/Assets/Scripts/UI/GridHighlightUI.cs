using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//격자 강조 오버레이. 호버한 아이템의 칸을 노랗게 덮고, 빙고 줄이 새로 완성되면 그 줄의 칸을 잠시 밝게 빛낸다(unscaled time이라 일시정지 중에도 보인다). GridUI의 형제로 두고 같은 위치·크기로 맞춘다.
public class GridHighlightUI : MonoBehaviour
{
    public int ActiveHighlightCount { get; private set; }
    public int ActiveFlashCount { get; private set; }

    [Header("참조")]
    [SerializeField] private GridUI gridUI;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private HighlightSystem highlightSystem;

    [Header("색·시간")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.95f, 0.2f, 0.4f);
    [SerializeField] private Color flashColor = new Color(1f, 1f, 0.6f, 0.9f);
    [SerializeField] private float flashSeconds = 0.8f;

    private readonly List<Image> highlightImages = new();
    private readonly List<Image> flashImages = new();
    private Transform highlightRoot;
    private Transform flashRoot;
    private InventorySystem subscribedInventory;
    private HighlightSystem subscribedHighlight;
    private int highlightedId = -1;
    private float flashElapsed;
    private bool flashing;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedHighlight = highlightSystem;
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged += OnLayoutChanged;
        if (subscribedHighlight != null)
        {
            subscribedHighlight.OnHoverTargetChanged += OnHoverTargetChanged;
            subscribedHighlight.OnBingoCompleted += OnBingoCompleted;
        }
        Clear();
    }

    private void OnDisable()
    {
        if (subscribedInventory != null) subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
        if (subscribedHighlight != null)
        {
            subscribedHighlight.OnHoverTargetChanged -= OnHoverTargetChanged;
            subscribedHighlight.OnBingoCompleted -= OnBingoCompleted;
        }
        subscribedInventory = null;
        subscribedHighlight = null;
        Clear();
    }

    private void Update()
    {
        TickFlash(Time.unscaledDeltaTime);
    }

    //Publics
    //해당 InstanceId 아이템의 칸을 강조한다(-1이거나 격자에 없으면 해제)
    public void ShowHighlight(int instanceId)
    {
        highlightedId = instanceId;
        List<(Vector2Int, Color)> cells = new();
        if (instanceId >= 0 && inventory != null && inventory.Current != null)
        {
            foreach (PlacedItem item in inventory.Current.Grid.Items)
            {
                if (item.InstanceId != instanceId) continue;

                foreach (Vector2Int cell in item.GetOccupiedCells()) cells.Add((cell, highlightColor));
            }
        }

        EnsureRoots();
        SyncRect();
        ActiveHighlightCount = Apply(highlightImages, highlightRoot, cells);
    }

    //새로 완성된 빙고 줄의 칸을 빛내기 시작한다
    public void PlayBingoFlash(IReadOnlyList<BingoLine> lines)
    {
        HashSet<Vector2Int> unique = new();
        List<(Vector2Int, Color)> cells = new();
        foreach (BingoLine line in lines)
        {
            foreach (Vector2Int cell in line.Cells)
            {
                if (unique.Add(cell)) cells.Add((cell, flashColor));
            }
        }

        EnsureRoots();
        SyncRect();
        ActiveFlashCount = Apply(flashImages, flashRoot, cells);
        flashElapsed = 0f;
        flashing = cells.Count > 0;
    }

    //빛남을 시간에 따라 옅어지게 한다(Update에서 호출, 테스트에서도 직접 호출)
    public void TickFlash(float deltaTime)
    {
        if (!flashing) return;

        flashElapsed += deltaTime;
        float t = Mathf.Clamp01(flashElapsed / flashSeconds);
        Color color = flashColor;
        color.a = flashColor.a * (1f - t);
        for (int i = 0; i < ActiveFlashCount; i++) flashImages[i].color = color;

        if (t < 1f) return;

        flashing = false;
        ActiveFlashCount = 0;
        SetPoolActive(flashImages);
    }

    public Color GetFlashColor(int index)
    {
        return flashImages[index].color;
    }

    //Privates
    private void OnHoverTargetChanged(HoverTarget target)
    {
        ShowHighlight(target.Type == HoverTargetType.GRID_ITEM || target.Type == HoverTargetType.UNIT
            || target.Type == HoverTargetType.SQUAD_ROW ? target.HighlightId : -1);
    }

    private void OnBingoCompleted(IReadOnlyList<BingoLine> lines)
    {
        PlayBingoFlash(lines);
    }

    //아이템이 옮겨지거나 사라지면 강조 위치를 다시 계산한다
    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        if (highlightedId >= 0) ShowHighlight(highlightedId);
    }

    private void Clear()
    {
        highlightedId = -1;
        flashing = false;
        ActiveHighlightCount = 0;
        ActiveFlashCount = 0;
        SetPoolActive(highlightImages);
        SetPoolActive(flashImages);
    }

    private void EnsureRoots()
    {
        if (highlightRoot != null) return;

        highlightRoot = CreateRoot("Highlight");
        flashRoot = CreateRoot("Flash");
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
        if (gridUI == null) return;

        RectTransform self = (RectTransform)transform;
        RectTransform source = (RectTransform)gridUI.transform;
        self.anchorMin = source.anchorMin;
        self.anchorMax = source.anchorMax;
        self.pivot = source.pivot;
        self.anchoredPosition = source.anchoredPosition;
        self.sizeDelta = source.sizeDelta;
    }

    private int Apply(List<Image> pool, Transform parent, List<(Vector2Int cell, Color color)> items)
    {
        while (pool.Count < items.Count) pool.Add(CreateImage(parent));

        for (int i = 0; i < pool.Count; i++)
        {
            bool active = i < items.Count;
            pool[i].gameObject.SetActive(active);
            if (!active) continue;

            ((RectTransform)pool[i].transform).anchoredPosition = gridUI.CellToAnchoredPosition(items[i].cell);
            pool[i].color = items[i].color;
        }
        return items.Count;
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

    private static void SetPoolActive(List<Image> pool)
    {
        foreach (Image image in pool) image.gameObject.SetActive(false);
    }
}
