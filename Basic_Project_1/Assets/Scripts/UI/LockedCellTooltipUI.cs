using UnityEngine;
using UnityEngine.UI;

//잠긴 칸 호버 툴팁. 제목 / 비용(아이콘 + 유물 조각 수) / 해금 안내 세 줄을 칸 옆에 띄운다. 유물 조각이 모자라면 프레임과 안내 줄을 경고색으로 바꾼다(문구·색·프레임은 LockedCellSkinSO). 위치는 TooltipPlacer가 화면 경계를 보고 정하며, 레이캐스트를 받지 않아 호버가 깜빡이지 않는다.
public class LockedCellTooltipUI : MonoBehaviour
{
    public bool IsOpen => gameObject.activeSelf;
    public string TitleMessage => titleText != null ? titleText.text : string.Empty;
    public string CostMessage => costText != null ? costText.text : string.Empty;
    public string BodyMessage => bodyText != null ? bodyText.text : string.Empty;
    public Rect ScreenRect { get; private set; }

    [Header("참조")]
    [SerializeField] private LockedCellSkinSO skin;
    [SerializeField] private Image background;
    [SerializeField] private Text titleText;
    [SerializeField, Tooltip("둘째 줄 앞 글자(\"비용:\"). 비워도 된다")] private Text costLabelText;
    [SerializeField, Tooltip("둘째 줄의 유물 조각 아이콘. 비워도 된다")] private Image costIcon;
    [SerializeField] private Text costText;
    [SerializeField, Tooltip("셋째 줄(해금 안내·부족 경고)")] private Text bodyText;

    [Header("배치")]
    [SerializeField, Tooltip("칸과 툴팁 사이 간격(캔버스 단위). 시안 6px을 1080p로 키운 값")] private float gap = 9f;

    //Publics
    //칸의 화면 사각형 옆에 툴팁을 띄운다. cost = 필요한 유물 조각 수, affordable = 보유량이 충분한지
    public void Show(Rect cellScreenRect, int cost, bool affordable)
    {
        if (skin != null)
        {
            Sprite frame = affordable || skin.TooltipFramePoor == null ? skin.TooltipFrame : skin.TooltipFramePoor;
            if (background != null) background.sprite = frame;
            if (titleText != null) SetText(titleText, skin.TooltipTitle, skin.TooltipTitleColor);
            if (costLabelText != null) SetText(costLabelText, skin.TooltipCostLabel, skin.TooltipCostColor);
            if (costText != null) SetText(costText, string.Format(skin.TooltipCostFormat, cost), skin.TooltipCostColor);
            if (costIcon != null) costIcon.sprite = skin.CostIcon;
            if (bodyText != null)
            {
                SetText(bodyText, affordable ? skin.TooltipHintEnough : skin.TooltipHintPoor,
                    affordable ? skin.TooltipHintEnoughColor : skin.TooltipHintPoorColor);
            }
        }

        gameObject.SetActive(true);
        Place(cellScreenRect);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    //Privates
    private static void SetText(Text text, string message, Color color)
    {
        text.text = message;
        text.color = color;
    }

    private void Place(Rect cellScreenRect)
    {
        if (!(transform.parent is RectTransform parentRect)) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        RectTransform rect = (RectTransform)transform;
        Vector2 screenSize = new(Screen.width, Screen.height);
        Vector2 tooltipSize = rect.rect.size * scale;

        ScreenRect = TooltipPlacer.Place(cellScreenRect, tooltipSize, screenSize, gap * scale);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, ScreenRect.position, UiBuilder.GetEventCamera(this), out Vector2 local)) return;

        //앵커를 부모 피벗에 두고 왼쪽 아래를 피벗으로 쓰면 anchoredPosition이 부모 로컬 좌표와 같아진다
        rect.anchorMin = parentRect.pivot;
        rect.anchorMax = parentRect.pivot;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = local;
    }
}
