using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//빙고 연출 오버레이(GridUI의 형제). 새 빙고 줄이 완성되면 줄 칸마다 반짝임 스프라이트(happy-sparkles)를 잠시 틀고, 부대 패널의 '빙고 n줄' 글자에 마우스를 올린 동안(HoverTargetType.BINGO_LABEL)
//완성된 줄마다 그 줄을 감싸는 사각형 테두리를 보여 준다(테두리 빛은 BorderGlowUI). 호버 판정은 HighlightSystem만 하고 여기서는 받아서 그리기만 한다. unscaled time.
public class BingoEffectUI : MonoBehaviour
{
    public int ActiveSparkleCount { get; private set; }
    public int ActiveBorderCount { get; private set; }

    [Header("참조")]
    [SerializeField] private GridUI gridUI;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private HighlightSystem highlightSystem;

    [Header("반짝임")]
    [SerializeField, Tooltip("빙고 완성 때 칸마다 재생할 클립(HappySparkles). 비우면 반짝임 없음")] private VfxClipSO sparkleClip;
    [SerializeField, Tooltip("반짝임 크기 = 칸 크기 × 이 값")] private float sparkleSizeScale = 1.5f;
    [SerializeField, Tooltip("반짝임을 틀어 두는 시간(초). 클립이 반복이라 이 시간이 지나면 끈다")] private float sparkleSeconds = 0.8f;

    [Header("호버 테두리")]
    [SerializeField, Tooltip("테두리 한 줄의 견본(꺼 둔 BorderGlowUI 오브젝트). 줄 수만큼 복제해 쓴다. 모양은 견본에서 정한다")] private BorderGlowUI borderTemplate;
    [SerializeField] private Color borderColor = new Color(1f, 0.9f, 0.45f, 1f);

    private readonly List<Image> sparkleImages = new();
    private readonly List<UIFrameAnimator> sparkleAnimators = new();
    private readonly List<BorderGlowUI> borders = new();
    private Transform sparkleRoot;
    private Transform borderRoot;
    private InventorySystem subscribedInventory;
    private HighlightSystem subscribedHighlight;
    private float sparkleElapsed;
    private bool sparkling;
    private bool showingBorders;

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
        TickSparkle(Time.unscaledDeltaTime);
    }

    //Publics
    //새로 완성된 줄의 칸(겹치는 칸은 한 번)마다 반짝임을 틀기 시작한다
    public void PlaySparkles(IReadOnlyList<BingoLine> lines)
    {
        HashSet<Vector2Int> unique = new();
        List<Vector2Int> cells = new();
        foreach (BingoLine line in lines)
        {
            foreach (Vector2Int cell in line.Cells)
            {
                if (unique.Add(cell)) cells.Add(cell);
            }
        }

        if (sparkleClip == null || cells.Count == 0 || gridUI == null) return;

        EnsureRoots();
        SyncRect();
        float size = gridUI.CellSize * sparkleSizeScale;
        Vector2 half = Vector2.one * (gridUI.CellSize * 0.5f);
        while (sparkleImages.Count < cells.Count) CreateSparkle();

        int frameCount = sparkleClip.Frames != null ? sparkleClip.Frames.Length : 0;
        for (int i = 0; i < sparkleImages.Count; i++)
        {
            bool active = i < cells.Count;
            if (!active)
            {
                sparkleAnimators[i].Stop();
                sparkleImages[i].gameObject.SetActive(false);
                continue;
            }

            sparkleImages[i].gameObject.SetActive(true);
            RectTransform rect = (RectTransform)sparkleImages[i].transform;
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = gridUI.CellToAnchoredPosition(cells[i]) + half;
            //칸마다 시작 프레임을 어긋나게 해 한꺼번에 같은 모양으로 깜빡이지 않게 한다
            sparkleAnimators[i].Play(sparkleClip, frameCount > 0 ? i % frameCount : 0);
        }
        ActiveSparkleCount = cells.Count;
        sparkleElapsed = 0f;
        sparkling = true;
    }

    //반짝임 시간을 흘리고 정해진 시간이 지나면 끈다(Update에서 호출, 테스트에서도 직접 호출)
    public void TickSparkle(float deltaTime)
    {
        if (!sparkling) return;

        sparkleElapsed += deltaTime;
        if (sparkleElapsed < sparkleSeconds) return;

        HideSparkles();
    }

    //빙고 줄마다 테두리를 하나씩 보여 준다(줄이 없으면 아무것도 보이지 않는다)
    public void ShowBorders(IReadOnlyList<BingoLine> lines)
    {
        showingBorders = true;
        if (borderTemplate == null || gridUI == null)
        {
            Debug.LogWarning($"[BingoEffectUI] borderTemplate 또는 gridUI가 연결되지 않음: {name}");
            return;
        }

        EnsureRoots();
        SyncRect();
        while (borders.Count < lines.Count) borders.Add(CreateBorder());

        for (int i = 0; i < borders.Count; i++)
        {
            if (i >= lines.Count)
            {
                borders[i].Hide();
                continue;
            }

            BorderRect placement = BingoBorderLayout.Compute(lines[i], GetCellCenter, gridUI.CellSize);
            RectTransform rect = (RectTransform)borders[i].transform;
            rect.anchoredPosition = placement.Center;
            rect.sizeDelta = placement.Size;
            rect.localRotation = Quaternion.Euler(0f, 0f, placement.AngleDegrees);
            borders[i].Travel(borderColor);
        }
        ActiveBorderCount = lines.Count;
    }

    public void HideBorders()
    {
        showingBorders = false;
        ActiveBorderCount = 0;
        foreach (BorderGlowUI border in borders) border.Hide();
    }

    public BorderGlowUI GetBorder(int index)
    {
        return borders[index];
    }

    public Image GetSparkleImage(int index)
    {
        return sparkleImages[index];
    }

    //Privates
    private void OnHoverTargetChanged(HoverTarget target)
    {
        if (target.Type != HoverTargetType.BINGO_LABEL)
        {
            if (showingBorders) HideBorders();
            return;
        }

        if (inventory != null && inventory.Current != null) ShowBorders(inventory.Current.Bingo.Lines);
        else showingBorders = true;
    }

    private void OnBingoCompleted(IReadOnlyList<BingoLine> lines)
    {
        PlaySparkles(lines);
    }

    //호버 중에 배치가 바뀌면 줄 목록을 다시 반영한다
    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        if (showingBorders) ShowBorders(snapshot.Bingo.Lines);
    }

    private void Clear()
    {
        HideSparkles();
        HideBorders();
    }

    private void HideSparkles()
    {
        sparkling = false;
        ActiveSparkleCount = 0;
        for (int i = 0; i < sparkleImages.Count; i++)
        {
            sparkleAnimators[i].Stop();
            sparkleImages[i].gameObject.SetActive(false);
        }
    }

    private Vector2 GetCellCenter(Vector2Int cell)
    {
        return gridUI.CellToAnchoredPosition(cell) + Vector2.one * (gridUI.CellSize * 0.5f);
    }

    private void EnsureRoots()
    {
        if (sparkleRoot != null) return;

        borderRoot = CreateRoot("Borders");
        sparkleRoot = CreateRoot("Sparkles");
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

    //오버레이를 GridUI와 같은 위치·크기로 맞춘다(GridHighlightUI와 같은 방식)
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

    private void CreateSparkle()
    {
        GameObject imageObject = new("Sparkle", typeof(RectTransform), typeof(Image), typeof(UIFrameAnimator));
        imageObject.transform.SetParent(sparkleRoot, false);

        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        sparkleImages.Add(imageObject.GetComponent<Image>());
        sparkleAnimators.Add(imageObject.GetComponent<UIFrameAnimator>());
    }

    private BorderGlowUI CreateBorder()
    {
        BorderGlowUI border = Instantiate(borderTemplate, borderRoot);
        border.gameObject.name = "Border";
        border.gameObject.SetActive(false);

        RectTransform rect = (RectTransform)border.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        return border;
    }
}
