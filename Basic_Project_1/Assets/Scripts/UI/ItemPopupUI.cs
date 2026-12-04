using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//아이템 팝업 화면. 줄마다 Text(왼쪽 + 필요하면 오른쪽·값 열)를 만들어 위에서부터 쌓고, 대상 사각형의 오른쪽 위에 화면 밖으로 나가지 않게 놓는다. 호버용과 고정용 두 개를 씬에 둔다.
//씬의 Body Text는 줄 템플릿(폰트·재질 복사용)으로만 쓰고 숨긴다. 만든 줄은 다시 그릴 때 재사용한다.
public class ItemPopupUI : MonoBehaviour
{
    public bool IsVisible => gameObject.activeSelf;
    public bool IsPinned { get; private set; }
    public string BodyText { get; private set; } = string.Empty;

    [Header("참조")]
    [SerializeField] private Text bodyText;

    [Header("레이아웃")]
    [SerializeField] private float width = 380f;
    [SerializeField] private float padding = 18f;
    [SerializeField] private float margin = 12f;
    [SerializeField] private float lineSpacing = 2f;
    [SerializeField] private float spacerHeight = 12f;
    [SerializeField] private float statValueX = 130f;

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
    private float contentHeight;

    //Publics
    //내용을 채우고 대상 사각형(화면 좌표) 옆에 띄운다. pinned면 제목에 (고정)을 붙인다
    public void Show(PopupContent content, Rect targetScreenRect, bool pinned = false)
    {
        IsPinned = pinned;
        gameObject.SetActive(true);
        Render(content, pinned);
        Place(targetScreenRect);
    }

    public void Hide()
    {
        IsPinned = false;
        gameObject.SetActive(false);
    }

    //Privates
    private sealed class PopupRow
    {
        public Text left;
        public Text right;
    }

    //줄마다 행을 채우고 위에서부터 쌓는다. 빈 줄은 간격만 둔다
    private void Render(PopupContent content, bool pinned)
    {
        if (bodyText == null) return;

        bodyText.gameObject.SetActive(false);
        if (bodyText.font == null) bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        StringBuilder plain = new();
        float contentWidth = width - padding * 2f;
        float y = -padding;
        int used = 0;
        for (int i = 0; i < content.Lines.Count; i++)
        {
            PopupLine line = content.Lines[i];
            bool isTitle = line.Style == PopupLineStyle.TITLE;
            if (plain.Length > 0) plain.Append('\n');
            plain.Append(isTitle && pinned ? $"{line.Text} (고정) {line.Value}" : line.PlainText);

            if (line.Style == PopupLineStyle.SPACER)
            {
                y -= spacerHeight;
                continue;
            }

            PopupRow row = GetRow(used++);
            float height = Layout(row, line, content.HeadColor, isTitle && pinned, contentWidth, y);
            y -= height + lineSpacing;
        }

        for (int i = used; i < rows.Count; i++)
        {
            rows[i].left.gameObject.SetActive(false);
            rows[i].right.gameObject.SetActive(false);
        }

        BodyText = plain.ToString();
        contentHeight = -y - lineSpacing + padding;
    }

    //한 줄을 그리고 높이를 돌려준다
    private float Layout(PopupRow row, PopupLine line, Color headColor, bool pinned, float contentWidth, float y)
    {
        int size = GetSize(line.Style);
        bool isStat = line.Style == PopupLineStyle.STAT;
        bool rightAligned = line.Style == PopupLineStyle.TITLE || line.Style == PopupLineStyle.SUBTITLE;
        bool hasRight = !string.IsNullOrEmpty(line.Value) && (isStat || rightAligned);

        string leftColor = line.Style == PopupLineStyle.TITLE ? titleColor : GetColor(line.Type, headColor);
        string leftText = pinned ? line.Text + " (고정)" : line.Text;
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
    private void Place(Rect targetScreenRect)
    {
        RectTransform rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(width, contentHeight);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Canvas root = canvas.rootCanvas;
        float scale = root.scaleFactor;
        Vector2 screenSize = new(Screen.width, Screen.height);
        Vector2 topLeft = PopupPlacer.Place(targetScreenRect, new Vector2(width, contentHeight) * scale, screenSize, margin * scale);

        RectTransform canvasRect = (RectTransform)root.transform;
        Camera eventCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, topLeft, eventCamera, out Vector2 local);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = local;
    }
}
