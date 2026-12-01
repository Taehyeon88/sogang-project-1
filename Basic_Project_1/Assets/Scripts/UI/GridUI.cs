using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//격자 화면. 레이아웃 스냅샷을 받아 8×8 셀(빈칸/잠긴 칸/아이템 칸)과 아이템 이름 라벨을 Canvas에 그린다. 계산 없이 표시만 한다.
public class GridUI : MonoBehaviour
{
    public int LabelCount => labels.Count;

    [Header("크기")]
    [SerializeField] private float cellSize = 80f;
    [SerializeField] private float spacing = 4f;

    [Header("색")]
    [SerializeField] private Color emptyColor = new Color(0.18f, 0.18f, 0.2f, 1f);
    [SerializeField] private Color lockedColor = new Color(0.04f, 0.04f, 0.04f, 1f);
    [SerializeField] private Color defaultItemColor = Color.white;
    [SerializeField] private Color labelColor = Color.black;

    [Header("라벨")]
    [SerializeField] private int labelFontSize = 22;
    [SerializeField] private int labelMinFontSize = 10;

    private Image[,] cells;
    private readonly List<Text> labels = new();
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

        for (int x = 0; x < grid.Width; x++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                Vector2Int cell = new(x, y);
                cells[x, y].color = GetCellColor(grid, cell);
            }
        }

        foreach (PlacedItem item in grid.Items)
        {
            CreateLabel(item);
        }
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

    //Privates
    private Color GetCellColor(GridModel grid, Vector2Int cell)
    {
        if (grid.IsLocked(cell)) return lockedColor;

        PlacedItem item = grid.GetItemAt(cell);
        if (item == null) return emptyColor;
        return item.Data != null ? item.Data.TintColor : defaultItemColor;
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
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
