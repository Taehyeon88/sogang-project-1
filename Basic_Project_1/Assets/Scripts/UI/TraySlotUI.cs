using UnityEngine;
using UnityEngine.UI;

//대기 패널의 칸 하나(대기 슬롯 또는 휴지통). 프리팹의 배경·강조 오버레이·글자를 갖고, TrayPanelUI가 넣어 주는 색·글자·강조만 표시한다.
public class TraySlotUI : MonoBehaviour
{
    public RectTransform Rect => (RectTransform)transform;
    public string Label => label != null ? label.text : string.Empty;
    public Color BackgroundColor => background != null ? background.color : Color.clear;
    public bool IsOverlayVisible => overlay != null && overlay.gameObject.activeSelf;
    public Color OverlayColor => overlay != null ? overlay.color : Color.clear;

    [Header("부품")]
    [SerializeField] private Image background;
    [SerializeField] private Image overlay;
    [SerializeField] private Text label;

    //Publics
    public void SetContent(Color color, string text)
    {
        background.color = color;
        label.text = text;
    }

    //강조 오버레이 켜기/끄기(켤 때만 색을 바꾼다)
    public void SetOverlay(bool visible, Color color)
    {
        overlay.gameObject.SetActive(visible);
        if (visible) overlay.color = color;
    }
}
