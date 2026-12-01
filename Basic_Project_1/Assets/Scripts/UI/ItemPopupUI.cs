using System.Text;
using UnityEngine;
using UnityEngine.UI;

//아이템 팝업 화면. 줄 목록을 색 태그가 붙은 한 덩어리 글로 보여 주고, 대상 사각형의 오른쪽 위에 화면 밖으로 나가지 않게 놓는다. 호버용과 고정용 두 개를 씬에 둔다.
public class ItemPopupUI : MonoBehaviour
{
    public bool IsVisible => gameObject.activeSelf;
    public bool IsPinned { get; private set; }
    public string BodyText => bodyText != null ? bodyText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private Text bodyText;

    [Header("레이아웃")]
    [SerializeField] private float width = 460f;
    [SerializeField] private float padding = 16f;
    [SerializeField] private float margin = 12f;

    [Header("줄 색")]
    [SerializeField] private string infoColor = "#d8d8d8";
    [SerializeField] private string positiveColor = "#4cff6a";
    [SerializeField] private string negativeColor = "#ff5a5a";
    [SerializeField] private string neutralColor = "#9a9a9a";
    [SerializeField] private string resultColor = "#ffe680";
    [SerializeField] private string descriptionColor = "#b8c4d8";
    [SerializeField] private string[] rarityColors = { "#ffffff", "#4de666", "#4d8cff", "#ff991a" };

    //Publics
    //내용을 채우고 대상 사각형(화면 좌표) 옆에 띄운다. pinned면 머리말에 (고정)을 붙인다
    public void Show(PopupContent content, Rect targetScreenRect, bool pinned = false)
    {
        IsPinned = pinned;
        gameObject.SetActive(true);
        if (bodyText != null) bodyText.text = Build(content, pinned);
        Place(targetScreenRect);
    }

    public void Hide()
    {
        IsPinned = false;
        gameObject.SetActive(false);
    }

    //줄 목록을 색 태그가 붙은 글로 바꾼다
    public string Build(PopupContent content, bool pinned)
    {
        StringBuilder builder = new();
        for (int i = 0; i < content.Lines.Count; i++)
        {
            PopupLine line = content.Lines[i];
            if (i > 0) builder.Append('\n');

            string text = line.Type == PopupLineType.HEAD && pinned ? line.Text + " (고정)" : line.Text;
            string color = GetColor(line.Type, content.Rarity);
            builder.Append("<color=").Append(color).Append('>');
            builder.Append(line.Type == PopupLineType.HEAD ? $"<b>{text}</b>" : text);
            builder.Append("</color>");
        }
        return builder.ToString();
    }

    //Privates
    private string GetColor(PopupLineType type, RarityType rarity)
    {
        switch (type)
        {
            case PopupLineType.HEAD:
                int index = (int)rarity;
                return rarityColors != null && index < rarityColors.Length ? rarityColors[index] : "#ffffff";
            case PopupLineType.POSITIVE: return positiveColor;
            case PopupLineType.NEGATIVE: return negativeColor;
            case PopupLineType.NEUTRAL: return neutralColor;
            case PopupLineType.RESULT: return resultColor;
            case PopupLineType.DESCRIPTION: return descriptionColor;
            default: return infoColor;
        }
    }

    //텍스트 크기에 맞춰 팝업 크기를 정하고, 화면 좌표의 위치를 캔버스 좌표로 바꿔 놓는다
    private void Place(Rect targetScreenRect)
    {
        RectTransform rect = (RectTransform)transform;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || bodyText == null) return;

        RectTransform bodyRect = (RectTransform)bodyText.transform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(padding, padding);
        bodyRect.offsetMax = new Vector2(-padding, -padding);

        rect.sizeDelta = new Vector2(width, 100f);
        Canvas.ForceUpdateCanvases();
        float height = bodyText.preferredHeight + padding * 2f;
        rect.sizeDelta = new Vector2(width, height);

        Canvas root = canvas.rootCanvas;
        float scale = root.scaleFactor;
        Vector2 screenSize = new(Screen.width, Screen.height);
        Vector2 topLeft = PopupPlacer.Place(targetScreenRect, new Vector2(width, height) * scale, screenSize, margin * scale);

        RectTransform canvasRect = (RectTransform)root.transform;
        Camera eventCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, topLeft, eventCamera, out Vector2 local);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = local;
    }
}
