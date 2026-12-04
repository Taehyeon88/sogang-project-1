using UnityEngine;
using UnityEngine.UI;

//부대 패널의 무기(직업) 줄 하나. 프리팹의 호버 강조 바·직업 색 견본·글자를 갖고, SquadPanelUI가 넣어 주는 색·글자·강조만 표시한다. 마우스 판정은 글자 영역(LabelRect) 기준이다.
public class SquadRowUI : MonoBehaviour
{
    public RectTransform Rect => (RectTransform)transform;
    public RectTransform LabelRect => (RectTransform)label.transform;
    public string Text => label != null ? label.text : string.Empty;
    public Color SwatchColor => swatch != null ? swatch.color : Color.clear;
    public bool IsHighlighted => highlightBar != null && highlightBar.gameObject.activeSelf;

    [Header("부품")]
    [SerializeField] private Image highlightBar;
    [SerializeField] private Image swatch;
    [SerializeField] private Text label;

    //Publics
    public void SetContent(Color swatchColor, string text)
    {
        swatch.color = swatchColor;
        label.text = text;
    }

    public void SetHighlighted(bool highlighted)
    {
        highlightBar.gameObject.SetActive(highlighted);
    }
}
