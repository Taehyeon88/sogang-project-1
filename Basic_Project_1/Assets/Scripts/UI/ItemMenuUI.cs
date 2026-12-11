using UnityEngine;
using UnityEngine.UI;

//아이템 우클릭 메뉴(기획 6장 목록형). 세로 글자 목록(강화·판매 (가격G)·분해 (+N조각), 마우스를 올리면 줄이 밝아짐)을 프리팹에 미리 만든 버튼 줄로 커서 위치(왼쪽 위 기준)에 띄우고, 할 수 없는 항목은 회색으로 막는다. 버튼 입력은 ItemMenuSystem에 요청한다.
public class ItemMenuUI : MonoBehaviour
{
    public bool IsOpen => gameObject.activeSelf;
    public bool EnhanceInteractable => enhanceButton != null && enhanceButton.interactable;
    public bool SellInteractable => sellButton != null && sellButton.interactable;
    public string SellText => sellLabel != null ? sellLabel.text : string.Empty;
    public bool DismantleInteractable => dismantleButton != null && dismantleButton.interactable;
    public string DismantleText => dismantleLabel != null ? dismantleLabel.text : string.Empty;

    [Header("참조")]
    [SerializeField] private ItemMenuSystem menuSystem;

    [Header("부품")]
    [SerializeField] private Button enhanceButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Text enhanceLabel;
    [SerializeField] private Text sellLabel;
    [SerializeField] private Button dismantleButton;
    [SerializeField] private Text dismantleLabel;

    [Header("글자 색")]
    [SerializeField] private Color textColor = new Color(0.92f, 0.92f, 0.92f, 1f);
    [SerializeField] private Color disabledTextColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    private void OnEnable()
    {
        enhanceButton.onClick.AddListener(OnEnhanceClicked);
        sellButton.onClick.AddListener(OnSellClicked);
        if (dismantleButton != null) dismantleButton.onClick.AddListener(OnDismantleClicked);
    }

    private void OnDisable()
    {
        if (enhanceButton != null) enhanceButton.onClick.RemoveListener(OnEnhanceClicked);
        if (sellButton != null) sellButton.onClick.RemoveListener(OnSellClicked);
        if (dismantleButton != null) dismantleButton.onClick.RemoveListener(OnDismantleClicked);
    }

    //Publics
    public void Show(Vector2 screenPoint, bool canEnhance, bool canSell, int sellPrice, bool canDismantle, int fragmentAmount)
    {
        gameObject.SetActive(true);

        enhanceLabel.text = "강화";
        sellLabel.text = canSell ? $"판매 ({sellPrice}G)" : "판매";
        SetEnabled(enhanceButton, enhanceLabel, canEnhance);
        SetEnabled(sellButton, sellLabel, canSell);
        if (dismantleButton != null && dismantleLabel != null)
        {
            dismantleLabel.text = canDismantle ? $"분해 (+{fragmentAmount}조각)" : "분해";
            SetEnabled(dismantleButton, dismantleLabel, canDismantle);
        }
        Place(screenPoint);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    //루트 또는 버튼 위면 메뉴 안이다(루트 크기가 버튼보다 작게 어긋나도 버튼 클릭이 "메뉴 밖"으로 닫히지 않게)
    public bool ContainsScreenPoint(Vector2 screenPoint)
    {
        return UiBuilder.Contains(this, screenPoint)
            || UiBuilder.Contains(enhanceButton, screenPoint)
            || UiBuilder.Contains(sellButton, screenPoint)
            || UiBuilder.Contains(dismantleButton, screenPoint);
    }

    //Privates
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

    private void OnDismantleClicked()
    {
        if (menuSystem != null) menuSystem.ChooseDismantle();
    }
}
