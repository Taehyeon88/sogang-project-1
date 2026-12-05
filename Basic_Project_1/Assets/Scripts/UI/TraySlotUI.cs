using UnityEngine;
using UnityEngine.UI;

//창고 패널의 칸 하나. 프리팹의 배경·강조 오버레이·글자·아이콘을 갖고, TrayPanelUI가 넣어 주는 색·글자·아이콘·강조만 표시한다.
public class TraySlotUI : MonoBehaviour
{
    public RectTransform Rect => (RectTransform)transform;
    public string Label => label != null ? label.text : string.Empty;
    public Color BackgroundColor => background != null ? background.color : Color.clear;
    public bool IsOverlayVisible => overlay != null && overlay.gameObject.activeSelf;
    public Color OverlayColor => overlay != null ? overlay.color : Color.clear;
    public Sprite IconSprite => icon != null && icon.enabled ? icon.sprite : null;

    [Header("부품")]
    [SerializeField] private Image background;
    [SerializeField] private Image overlay;
    [SerializeField] private Text label;
    [SerializeField, Tooltip("아이템 아이콘. 비워 두면 아이콘이 있는 아이템도 색과 이름으로 표시한다")] private Image icon;

    //Publics
    //아이콘이 있으면 비율을 유지한 아이콘만 보이고 배경은 iconBackgroundColor, 이름은 숨긴다. 없으면 색과 이름으로 표시한다
    public void SetContent(Color color, string text, Sprite sprite, Color iconBackgroundColor)
    {
        bool showIcon = icon != null && sprite != null;
        if (icon != null)
        {
            icon.enabled = showIcon;
            icon.sprite = sprite;
            icon.preserveAspect = true;
        }

        background.color = showIcon ? iconBackgroundColor : color;
        label.text = showIcon ? string.Empty : text;
    }

    //강조 오버레이 켜기/끄기(켤 때만 색을 바꾼다)
    public void SetOverlay(bool visible, Color color)
    {
        overlay.gameObject.SetActive(visible);
        if (visible) overlay.color = color;
    }
}
