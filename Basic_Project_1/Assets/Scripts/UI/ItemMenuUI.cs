using UnityEngine;
using UnityEngine.UI;

//아이템 우클릭 메뉴(기획 6장 목록형). 세로 글자 목록(강화·판매 (가격G), 마우스를 올리면 줄이 밝아짐)을 코드로 만들어 커서 위치(왼쪽 위 기준)에 띄우고, 할 수 없는 항목은 회색으로 막는다. 버튼 입력은 ItemMenuSystem에 요청한다.
public class ItemMenuUI : MonoBehaviour
{
    public bool IsOpen => gameObject.activeSelf;
    public bool EnhanceInteractable => enhanceButton != null && enhanceButton.interactable;
    public bool SellInteractable => sellButton != null && sellButton.interactable;
    public string SellText => sellLabel != null ? sellLabel.text : string.Empty;

    [Header("참조")]
    [SerializeField] private ItemMenuSystem menuSystem;

    [Header("레이아웃")]
    [SerializeField] private float width = 150f;
    [SerializeField] private float buttonHeight = 26f;
    [SerializeField] private float padding = 4f;
    [SerializeField] private float gap = 0f;
    [SerializeField] private float textIndent = 10f;

    [Header("글자·색")]
    [SerializeField] private int fontSize = 16;
    [SerializeField] private Color backgroundColor = new Color(0.12f, 0.12f, 0.13f, 0.95f);
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color textColor = new Color(0.92f, 0.92f, 0.92f, 1f);
    [SerializeField] private Color disabledTextColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    private Button enhanceButton;
    private Button sellButton;
    private Text enhanceLabel;
    private Text sellLabel;

    private void OnEnable()
    {
        EnsureLayout();
        enhanceButton.onClick.AddListener(OnEnhanceClicked);
        sellButton.onClick.AddListener(OnSellClicked);
    }

    private void OnDisable()
    {
        if (enhanceButton != null) enhanceButton.onClick.RemoveListener(OnEnhanceClicked);
        if (sellButton != null) sellButton.onClick.RemoveListener(OnSellClicked);
    }

    //Publics
    public void Show(Vector2 screenPoint, bool canEnhance, bool canSell, int sellPrice)
    {
        EnsureLayout();
        gameObject.SetActive(true);

        enhanceLabel.text = "강화";
        sellLabel.text = canSell ? $"판매 ({sellPrice}G)" : "판매";
        SetEnabled(enhanceButton, enhanceLabel, canEnhance);
        SetEnabled(sellButton, sellLabel, canSell);
        transform.SetAsLastSibling();
        Place(screenPoint);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public bool ContainsScreenPoint(Vector2 screenPoint)
    {
        return UiBuilder.Contains(this, screenPoint);
    }

    //Privates
    private void EnsureLayout()
    {
        if (enhanceButton != null) return;

        Image background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.color = backgroundColor;

        RectTransform rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(width, padding * 2f + buttonHeight * 2f + gap);

        enhanceButton = CreateRow("EnhanceButton", 0, out enhanceLabel);
        sellButton = CreateRow("SellButton", 1, out sellLabel);
    }

    //배경 없는 글자 줄. 마우스를 올리거나 누르면 줄이 밝아지고, 막힌 줄은 밝아지지 않는다
    private Button CreateRow(string objectName, int index, out Text label)
    {
        Button button = UiBuilder.CreateButton(objectName, transform, Color.white, fontSize, textColor, out label);
        UiBuilder.SetTopLeft((RectTransform)button.transform, padding, padding + index * (buttonHeight + gap), width - padding * 2f, buttonHeight);

        ColorBlock colors = button.colors;
        colors.normalColor = Color.clear;
        colors.selectedColor = Color.clear;
        colors.disabledColor = Color.clear;
        colors.highlightedColor = hoverColor;
        colors.pressedColor = hoverColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        label.alignment = TextAnchor.MiddleLeft;
        RectTransform labelRect = (RectTransform)label.transform;
        labelRect.offsetMin = new Vector2(textIndent, 0f);
        return button;
    }

    private void SetEnabled(Button button, Text label, bool enabled)
    {
        button.interactable = enabled;
        label.color = enabled ? textColor : disabledTextColor;
    }

    //커서가 메뉴의 왼쪽 위가 되게 캔버스 좌표로 바꿔 놓는다
    private void Place(Vector2 screenPoint)
    {
        if (!(transform.parent is RectTransform parentRect)) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, UiBuilder.GetEventCamera(this), out Vector2 local)) return;

        //앵커를 부모 피벗에 두면 anchoredPosition이 부모 로컬 좌표와 같아진다
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = parentRect.pivot;
        rect.anchorMax = parentRect.pivot;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = local;
    }

    private void OnEnhanceClicked()
    {
        if (menuSystem != null) menuSystem.ChooseEnhance();
    }

    private void OnSellClicked()
    {
        if (menuSystem != null) menuSystem.ChooseSell();
    }
}
