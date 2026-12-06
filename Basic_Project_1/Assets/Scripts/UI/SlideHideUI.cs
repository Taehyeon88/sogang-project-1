using UnityEngine;

//HUD 상단 바를 위로 밀어 올려 숨기고 내려 보여 주는 UI. HudRevealSystem의 표시 여부를 받아 슬라이드·페이드만 하고 계산은 하지 않는다.
//바의 기준 자리는 둘이다: 인벤토리가 열려 있으면 프리팹 자리(openPosition), 닫혀 있으면 closedSlot 자리(closedPosition). 기준이 바뀔 때는 슬라이드 없이 바로 옮기고, 슬라이드·페이드는 표시/숨김에만 쓴다.
//숨기는 동안에는 입력(레이캐스트·상호작용)을 즉시 끄고, 시간 정지 상태에서도 움직이도록 unscaledDeltaTime을 쓴다.
public class SlideHideUI : MonoBehaviour
{
    public bool IsRevealedGoal { get; private set; } = true;
    public float Progress { get; private set; } = 1f;
    public bool IsInventoryOpenBase { get; private set; } = true;

    [SerializeField] private HudRevealSystem reveal;
    [SerializeField] private RectTransform target;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField, Tooltip("인벤토리가 닫혔을 때 바가 머무는 자리. target과 같은 부모의 형제여야 한다")] private RectTransform closedSlot;

    [Header("연출")]
    [SerializeField, Tooltip("숨김 상태에서 보이는 위치보다 위로 올라가는 거리(UI 단위)")] private float hiddenOffsetY = 90f;
    [SerializeField, Tooltip("숨김/표시 전환에 걸리는 시간(초). 0 이하면 즉시 전환")] private float slideDuration = 0.2f;

    private Vector2 openPosition;
    private Vector2 closedPosition;
    private bool shownCached;

    private void Awake()
    {
        CacheShownPosition();
    }

    private void OnEnable()
    {
        if (reveal == null) return;
        reveal.OnRevealChanged += SetRevealed;
        reveal.OnInventoryModeChanged += SetInventoryOpen;
        IsInventoryOpenBase = reveal.IsInventoryOpen;
        Snap(reveal.IsRevealed);
    }

    private void OnDisable()
    {
        if (reveal == null) return;
        reveal.OnRevealChanged -= SetRevealed;
        reveal.OnInventoryModeChanged -= SetInventoryOpen;
    }

    private void Update()
    {
        float goal = IsRevealedGoal ? 1f : 0f;
        if (Mathf.Approximately(Progress, goal)) return;

        if (slideDuration <= 0f) Progress = goal;
        else Progress = Mathf.MoveTowards(Progress, goal, Time.unscaledDeltaTime / slideDuration);
        Apply();
    }

    //Publics

    public void SetRevealed(bool revealed)
    {
        IsRevealedGoal = revealed;
        SetInput(revealed);
    }

    public void SetInventoryOpen(bool open)
    {
        IsInventoryOpenBase = open;
        Apply();
    }

    public void Snap(bool revealed)
    {
        IsRevealedGoal = revealed;
        Progress = revealed ? 1f : 0f;
        SetInput(revealed);
        Apply();
    }

    //Privates

    private void CacheShownPosition()
    {
        if (shownCached || target == null) return;
        openPosition = target.anchoredPosition;
        closedPosition = closedSlot == null ? openPosition : openPosition + (Vector2)(closedSlot.localPosition - target.localPosition);
        shownCached = true;
    }

    private void SetInput(bool enabled)
    {
        if (canvasGroup == null) return;
        canvasGroup.blocksRaycasts = enabled;
        canvasGroup.interactable = enabled;
    }

    private void Apply()
    {
        CacheShownPosition();
        if (target != null) target.anchoredPosition = (IsInventoryOpenBase ? openPosition : closedPosition) + new Vector2(0f, hiddenOffsetY * (1f - Mathf.SmoothStep(0f, 1f, Progress)));
        if (canvasGroup != null) canvasGroup.alpha = Progress;
    }
}
