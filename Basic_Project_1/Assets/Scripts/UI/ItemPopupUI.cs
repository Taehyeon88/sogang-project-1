using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//아이템 팝업 화면. 줄마다 Text(왼쪽 + 필요하면 오른쪽·값 열)를 만들어 위에서부터 쌓고, 대상 사각형의 오른쪽 위(또는 앵커가 BELOW면 아래)에 화면 밖으로 나가지 않게 놓는다.
//씬의 Body Text는 줄 템플릿(폰트·재질 복사용)으로만 쓰고 숨긴다. 만든 줄은 다시 그릴 때 재사용한다.
//유물은 MINI_GRID 줄 자리에 미니 격자(본체·±표식 칸)를, CONDITION 줄 뒤에는 개별 배경 띠를 코드로 만들어 그린다(풀로 재사용).
public class ItemPopupUI : MonoBehaviour
{
    public bool IsVisible => gameObject.activeSelf;
    public string BodyText { get; private set; } = string.Empty;
    public int MiniCellCount { get; private set; }
    public int ConditionStripCount { get; private set; }
    public int SideNoteCount { get; private set; }

    [Header("참조")]
    [SerializeField] private Text bodyText;

    [Header("레이아웃")]
    [SerializeField] private float width = 380f;
    [SerializeField] private float padding = 18f;
    [SerializeField] private float margin = 12f;
    [SerializeField] private float lineSpacing = 2f;
    [SerializeField] private float spacerHeight = 12f;
    [SerializeField] private float statValueX = 130f;

    [Header("유물 미니 격자")]
    [SerializeField] private float miniCellSize = 22f;
    [SerializeField] private float miniCellGap = 2f;
    [SerializeField] private Color miniRelicColor = new Color(0.541f, 0.561f, 0.604f, 1f);
    [SerializeField] private Color miniPlusColor = new Color(0.30f, 0.80f, 0.40f, 1f);
    [SerializeField] private Color miniMinusColor = new Color(0.90f, 0.30f, 0.30f, 1f);
    [SerializeField] private Color miniInactiveColor = new Color(0.25f, 0.26f, 0.29f, 1f);

    [Header("제약 조건 줄")]
    [SerializeField] private float conditionPaddingX = 6f;
    [SerializeField] private float conditionPaddingY = 3f;
    [SerializeField] private float conditionGap = 4f;
    [SerializeField] private Color conditionBackgroundColor = new Color(0.9f, 0.2f, 0.2f, 0.25f);

    [Header("보조 상자")]
    [SerializeField] private Sprite sideNoteBackground;
    [SerializeField] private float sideNoteWidth = 260f;
    [SerializeField] private float sideNotePadding = 12f;
    [SerializeField] private float sideNoteSpacing = 6f;
    [SerializeField] private float sideNoteGap = 6f;
    [SerializeField] private int sideNoteTitleSize = 18;
    [SerializeField] private int sideNoteBodySize = 16;
    [SerializeField] private string sideNoteTitleColor = "#A08658";
    [SerializeField] private string sideNoteBodyColor = "#B8B0A2";

    [Header("글자 크기")]
    [SerializeField] private int titleSize = 26;
    [SerializeField] private int subtitleSize = 14;
    [SerializeField] private int bigLabelSize = 22;
    [SerializeField] private int bigValueSize = 30;
    [SerializeField] private int sectionSize = 20;
    [SerializeField] private int bodySize = 16;
    [SerializeField] private int descriptionSize = 15;

    [Header("줄 색")]
    [SerializeField] private string titleColor = "#ffffff";
    [SerializeField] private string infoColor = "#d8d8d8";
    [SerializeField] private string positiveColor = "#4cff6a";
    [SerializeField] private string negativeColor = "#ff5a5a";
    [SerializeField] private string neutralColor = "#9a9a9a";
    [SerializeField] private string resultColor = "#ffe680";
    [SerializeField] private string descriptionColor = "#b8c4d8";
    [SerializeField, Range(0f, 1f)] private float descriptionAlpha = 0.75f;

    private readonly List<PopupRow> rows = new();
    private readonly List<MiniCellView> miniCells = new();
    private readonly List<Image> conditionStrips = new();
    private readonly List<SideNoteView> sideNotes = new();
    private float contentHeight;

    //Publics
    //내용을 채우고 대상 사각형(화면 좌표) 옆에 띄운다
    public void Show(PopupContent content, Rect targetScreenRect, PopupAnchorType anchor = PopupAnchorType.SIDE)
    {
        gameObject.SetActive(true);
        Render(content);
        Place(targetScreenRect, anchor);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    //보조 상자 i번의 제목 글(테스트·확인용)
    public string GetSideNoteTitle(int index)
    {
        return sideNotes[index].title.text;
    }

    //보조 상자 i번의 제목·본문 글자 색(테스트·확인용)
    public (Color title, Color body) GetSideNoteColors(int index)
    {
        return (sideNotes[index].title.color, sideNotes[index].body.color);
    }

    //보조 상자 i번의 화면 좌표 사각형(테스트·확인용)
    public Rect GetSideNoteScreenRect(int index)
    {
        Vector3[] corners = new Vector3[4];
        sideNotes[index].root.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    //Privates
    private sealed class PopupRow
    {
        public Text left;
        public Text right;
    }

    //미니 격자 칸 하나(배경 Image + 자식 기호 글자)
    private sealed class MiniCellView
    {
        public Image image;
        public Text label;
    }

    //보조 상자 하나(배경 Image + 제목·본문 글자)
    private sealed class SideNoteView
    {
        public RectTransform root;
        public Image background;
        public Text title;
        public Text body;
    }

    //줄마다 행을 채우고 위에서부터 쌓는다. 빈 줄은 간격만 둔다
    private void Render(PopupContent content)
    {
        if (bodyText == null) return;

        bodyText.gameObject.SetActive(false);
        if (bodyText.font == null) bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        StringBuilder plain = new();
        float contentWidth = width - padding * 2f;
        float y = -padding;
        int used = 0;
        int usedCells = 0;
        int usedStrips = 0;
        float lastGap = lineSpacing;
        for (int i = 0; i < content.Lines.Count; i++)
        {
            PopupLine line = content.Lines[i];
            if (plain.Length > 0) plain.Append('\n');
            plain.Append(line.PlainText);

            if (line.Style == PopupLineStyle.SPACER)
            {
                y -= spacerHeight;
                continue;
            }

            if (line.Style == PopupLineStyle.MINI_GRID)
            {
                if (content.MiniGrid == null) continue;

                float gridHeight = LayoutMiniGrid(content.MiniGrid, y, ref usedCells);
                y -= gridHeight + lineSpacing;
                lastGap = lineSpacing;
                continue;
            }

            if (line.Style == PopupLineStyle.CONDITION)
            {
                float stripHeight = LayoutCondition(GetRow(used++), GetStrip(usedStrips++), line, contentWidth, y);
                y -= stripHeight + conditionGap;
                lastGap = conditionGap;
                continue;
            }

            PopupRow row = GetRow(used++);
            float height = Layout(row, line, content.HeadColor, contentWidth, y);
            y -= height + lineSpacing;
            lastGap = lineSpacing;
        }

        for (int i = used; i < rows.Count; i++)
        {
            rows[i].left.gameObject.SetActive(false);
            rows[i].right.gameObject.SetActive(false);
        }
        for (int i = usedCells; i < miniCells.Count; i++)
        {
            miniCells[i].image.gameObject.SetActive(false);
        }
        for (int i = usedStrips; i < conditionStrips.Count; i++)
        {
            conditionStrips[i].gameObject.SetActive(false);
        }

        MiniCellCount = usedCells;
        ConditionStripCount = usedStrips;
        BodyText = plain.ToString();
        contentHeight = -y - lastGap + padding;

        RenderSideNotes(content);
    }

    //노트마다 상자를 채우고 위에서부터 세로로 쌓는다(x는 Place가 정한다). 남는 상자는 숨긴다
    private void RenderSideNotes(PopupContent content)
    {
        float innerWidth = sideNoteWidth - sideNotePadding * 2f;
        float boxY = 0f;
        for (int i = 0; i < content.SideNotes.Count; i++)
        {
            PopupSideNote note = content.SideNotes[i];
            SideNoteView view = GetSideNote(i);
            view.root.gameObject.SetActive(true);
            view.background.sprite = sideNoteBackground;
            view.background.type = Image.Type.Sliced;
            view.background.color = Color.white;

            float titleHeight = FillSideText(view.title, note.Title, sideNoteTitleSize, note.Active ? sideNoteTitleColor : neutralColor,
                sideNotePadding, -sideNotePadding, innerWidth);
            float bodyHeight = FillSideText(view.body, note.Body, sideNoteBodySize, note.Active ? sideNoteBodyColor : neutralColor,
                sideNotePadding, -sideNotePadding - titleHeight - sideNoteSpacing, innerWidth);

            float boxHeight = sideNotePadding * 2f + titleHeight + sideNoteSpacing + bodyHeight;
            view.root.anchorMin = new Vector2(0f, 1f);
            view.root.anchorMax = new Vector2(0f, 1f);
            view.root.pivot = new Vector2(0f, 1f);
            view.root.sizeDelta = new Vector2(sideNoteWidth, boxHeight);
            view.root.anchoredPosition = new Vector2(width + sideNoteGap, boxY);
            boxY -= boxHeight + sideNoteSpacing;
        }
        for (int i = content.SideNotes.Count; i < sideNotes.Count; i++)
        {
            sideNotes[i].root.gameObject.SetActive(false);
        }
        SideNoteCount = content.SideNotes.Count;
    }

    private float FillSideText(Text text, string value, int size, string color, float x, float y, float textWidth)
    {
        text.gameObject.SetActive(true);
        text.supportRichText = false;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        if (ColorUtility.TryParseHtmlString(color, out Color parsed)) text.color = parsed;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(textWidth, size);

        float height = Mathf.Max(size, text.preferredHeight);
        rect.sizeDelta = new Vector2(textWidth, height);
        return height;
    }

    private SideNoteView GetSideNote(int index)
    {
        while (sideNotes.Count <= index)
        {
            GameObject boxObject = new($"SideNote{sideNotes.Count}", typeof(RectTransform), typeof(Image));
            boxObject.transform.SetParent(transform, false);
            Image background = boxObject.GetComponent<Image>();
            background.raycastTarget = false;

            Text title = CreateText("Title");
            title.transform.SetParent(boxObject.transform, false);
            Text body = CreateText("Body");
            body.transform.SetParent(boxObject.transform, false);

            sideNotes.Add(new SideNoteView { root = (RectTransform)boxObject.transform, background = background, title = title, body = body });
        }
        return sideNotes[index];
    }

    //미니 격자를 왼쪽(padding) 기준으로 그리고 높이를 돌려준다. y는 위가 큰 값이므로 행 (Height-1-y)가 위쪽
    private float LayoutMiniGrid(PopupMiniGrid grid, float y, ref int usedCells)
    {
        float step = miniCellSize + miniCellGap;
        foreach (PopupMiniCell cell in grid.Cells)
        {
            MiniCellView view = GetMiniCell(usedCells++);
            view.image.gameObject.SetActive(true);
            view.image.color = GetMiniCellColor(cell);

            RectTransform rect = view.image.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(padding + cell.Position.x * step, y - (grid.Height - 1 - cell.Position.y) * step);
            rect.sizeDelta = new Vector2(miniCellSize, miniCellSize);

            bool marker = cell.Type != PopupMiniCellType.RELIC;
            view.label.gameObject.SetActive(marker);
            if (marker) view.label.text = GetMiniCellSymbol(cell);
        }
        return grid.Height * miniCellSize + (grid.Height - 1) * miniCellGap;
    }

    //조건 한 줄: 글자(빨강) 뒤에 폭 = 내용 폭의 배경 띠. 띠 높이 = 글자 높이 + 위아래 여백. 띠 높이를 돌려준다
    private float LayoutCondition(PopupRow row, Image strip, PopupLine line, float contentWidth, float y)
    {
        float inset = conditionPaddingX;
        int size = GetSize(line.Style);
        float textHeight = Fill(row.left, Colored(line.Text, negativeColor), size, TextAnchor.UpperLeft, padding + inset,
            y - conditionPaddingY, contentWidth - inset * 2f, true);
        row.right.gameObject.SetActive(false);

        float stripHeight = textHeight + conditionPaddingY * 2f;
        strip.gameObject.SetActive(true);
        strip.color = conditionBackgroundColor;
        RectTransform rect = strip.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(padding, y);
        rect.sizeDelta = new Vector2(contentWidth, stripHeight);
        return stripHeight;
    }

    private Color GetMiniCellColor(PopupMiniCell cell)
    {
        if (cell.Type == PopupMiniCellType.RELIC) return miniRelicColor;
        if (!cell.Active) return miniInactiveColor;
        return cell.Type == PopupMiniCellType.PLUS ? miniPlusColor : miniMinusColor;
    }

    //표식 기호: ±1이면 "+"/"−", 아니면 "+2" 같은 값 표기
    private static string GetMiniCellSymbol(PopupMiniCell cell)
    {
        string sign = cell.Type == PopupMiniCellType.PLUS ? "+" : "−";
        int magnitude = Mathf.Abs(cell.Value);
        return magnitude == 1 ? sign : sign + magnitude;
    }

    //한 줄을 그리고 높이를 돌려준다
    private float Layout(PopupRow row, PopupLine line, Color headColor, float contentWidth, float y)
    {
        int size = GetSize(line.Style);
        bool isStat = line.Style == PopupLineStyle.STAT;
        bool rightAligned = line.Style == PopupLineStyle.TITLE || line.Style == PopupLineStyle.SUBTITLE;
        bool hasRight = !string.IsNullOrEmpty(line.Value) && (isStat || rightAligned);

        string leftColor = line.Style == PopupLineStyle.TITLE ? titleColor : GetColor(line.Type, headColor);
        string leftText = line.Text;
        if (line.Style == PopupLineStyle.BODY && !string.IsNullOrEmpty(line.Value))
        {
            leftText += Colored(line.Value, GetColor(line.ValueType, headColor)) + line.Suffix;
        }
        if (line.Style == PopupLineStyle.TITLE) leftText = $"<b>{leftText}</b>";

        float leftWidth = isStat ? statValueX : contentWidth;
        bool wrap = line.Style == PopupLineStyle.DESCRIPTION || line.Style == PopupLineStyle.BODY;
        float height = Fill(row.left, Colored(leftText, leftColor), size, TextAnchor.UpperLeft, padding, y, leftWidth, wrap);

        row.right.gameObject.SetActive(hasRight);
        if (!hasRight) return height;

        string rightText = Colored(line.Value, GetColor(line.ValueType, headColor));
        if (isStat)
        {
            rightText += Colored(line.Suffix ?? string.Empty, infoColor);
            return Mathf.Max(height, Fill(row.right, rightText, size, TextAnchor.UpperLeft, padding + statValueX, y,
                contentWidth - statValueX, false));
        }
        return Mathf.Max(height, Fill(row.right, rightText, size, TextAnchor.UpperRight, padding, y, contentWidth, false));
    }

    private float Fill(Text text, string value, int size, TextAnchor alignment, float x, float y, float textWidth, bool wrap)
    {
        text.gameObject.SetActive(true);
        text.supportRichText = true;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(textWidth, size);

        float height = Mathf.Max(size, text.preferredHeight);
        rect.sizeDelta = new Vector2(textWidth, height);
        return height;
    }

    private PopupRow GetRow(int index)
    {
        while (rows.Count <= index)
        {
            rows.Add(new PopupRow { left = CreateText($"Line{rows.Count}"), right = CreateText($"Line{rows.Count}Value") });
        }
        return rows[index];
    }

    private MiniCellView GetMiniCell(int index)
    {
        while (miniCells.Count <= index)
        {
            GameObject cellObject = new($"MiniCell{miniCells.Count}", typeof(RectTransform), typeof(Image));
            cellObject.transform.SetParent(transform, false);
            Image image = cellObject.GetComponent<Image>();
            image.raycastTarget = false;

            Text label = CreateText("Symbol");
            label.transform.SetParent(cellObject.transform, false);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.fontSize = Mathf.RoundToInt(miniCellSize * 0.7f);
            label.color = Color.white;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            label.gameObject.SetActive(true);

            miniCells.Add(new MiniCellView { image = image, label = label });
        }
        return miniCells[index];
    }

    //조건 띠는 글자보다 뒤에 그려지도록 맨 앞 형제로 둔다(팝업 배경은 루트 자신의 Image라 영향 없음)
    private Image GetStrip(int index)
    {
        while (conditionStrips.Count <= index)
        {
            GameObject stripObject = new($"ConditionStrip{conditionStrips.Count}", typeof(RectTransform), typeof(Image));
            stripObject.transform.SetParent(transform, false);
            stripObject.transform.SetAsFirstSibling();
            Image image = stripObject.GetComponent<Image>();
            image.raycastTarget = false;
            conditionStrips.Add(image);
        }
        return conditionStrips[index];
    }

    private Text CreateText(string objectName)
    {
        Text text = Instantiate(bodyText, transform);
        text.name = objectName;
        text.raycastTarget = false;
        return text;
    }

    private int GetSize(PopupLineStyle style)
    {
        switch (style)
        {
            case PopupLineStyle.TITLE: return titleSize;
            case PopupLineStyle.SUBTITLE: return subtitleSize;
            case PopupLineStyle.BIG_LABEL: return bigLabelSize;
            case PopupLineStyle.BIG_VALUE: return bigValueSize;
            case PopupLineStyle.SECTION: return sectionSize;
            case PopupLineStyle.DESCRIPTION: return descriptionSize;
            default: return bodySize;
        }
    }

    //머리말은 내용이 정한 등급 색, 설명은 투명도를 적용한 색, 나머지는 줄 종류별 색
    private string GetColor(PopupLineType type, Color headColor)
    {
        switch (type)
        {
            case PopupLineType.HEAD: return "#" + ColorUtility.ToHtmlStringRGB(headColor);
            case PopupLineType.POSITIVE: return positiveColor;
            case PopupLineType.NEGATIVE: return negativeColor;
            case PopupLineType.NEUTRAL: return neutralColor;
            case PopupLineType.RESULT: return resultColor;
            case PopupLineType.DESCRIPTION: return WithAlpha(descriptionColor, descriptionAlpha);
            default: return infoColor;
        }
    }

    private static string WithAlpha(string hex, float alpha)
    {
        if (!ColorUtility.TryParseHtmlString(hex, out Color color)) return hex;

        color.a = alpha;
        return "#" + ColorUtility.ToHtmlStringRGBA(color);
    }

    private static string Colored(string text, string color)
    {
        return string.IsNullOrEmpty(text) ? string.Empty : $"<color={color}>{text}</color>";
    }

    //쌓은 높이로 팝업 크기를 정하고, 화면 좌표의 위치를 캔버스 좌표로 바꿔 놓는다
    private void Place(Rect targetScreenRect, PopupAnchorType anchor)
    {
        RectTransform rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(width, contentHeight);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Canvas root = canvas.rootCanvas;
        float scale = root.scaleFactor;
        Vector2 screenSize = new(Screen.width, Screen.height);
        Vector2 popupSize = new Vector2(width, contentHeight) * scale;
        //보조 상자가 있으면 팝업 + 상자 열을 한 덩어리로 놓아, 팝업은 대상 옆에·상자는 대상에서 먼 쪽에 오게 한다
        float sideBlock = SideNoteCount > 0 ? (sideNoteGap + sideNoteWidth) * scale : 0f;
        Vector2 block = new(popupSize.x + sideBlock, popupSize.y);
        Vector2 topLeft = anchor == PopupAnchorType.BELOW
            ? PopupPlacer.PlaceBelow(targetScreenRect, block, screenSize, margin * scale)
            : PopupPlacer.Place(targetScreenRect, block, screenSize, margin * scale);
        if (topLeft.x < targetScreenRect.center.x) topLeft.x += sideBlock;
        PlaceSideNotes(new Rect(topLeft.x, topLeft.y - popupSize.y, popupSize.x, popupSize.y), targetScreenRect, scale, screenSize.x);

        RectTransform canvasRect = (RectTransform)root.transform;
        Camera eventCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, topLeft, eventCamera, out Vector2 local);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = local;
    }

    //보조 상자 열의 좌우를 정해 상자들의 x를 본 팝업 기준 좌표로 놓는다
    private void PlaceSideNotes(Rect popupScreenRect, Rect targetScreenRect, float scale, float screenWidth)
    {
        if (SideNoteCount == 0) return;

        float left = PopupPlacer.PlaceSide(popupScreenRect, targetScreenRect, sideNoteWidth * scale, sideNoteGap * scale, screenWidth);
        float localX = (left - popupScreenRect.xMin) / scale;
        for (int i = 0; i < SideNoteCount; i++)
        {
            Vector2 position = sideNotes[i].root.anchoredPosition;
            sideNotes[i].root.anchoredPosition = new Vector2(localX, position.y);
        }
    }
}
