using System;
using UnityEngine;

//HUD 자동 숨김(F21) 시스템. 인벤토리가 열려 있으면 HUD가 위쪽에 항상 보이고, 닫혀 있으면 HUD가 전투 영역 위(ClosedSlot)로 내려와 커서가 그 영역에 있을 때만 보인다. 표시 여부·인벤토리 모드 변화를 이벤트로 알리고 연출은 구독자(SlideHideUI)가 한다. 저장하지 않는 런타임 상태.
public class HudRevealSystem : Singleton<HudRevealSystem>
{
    public event Action<bool> OnRevealChanged;
    public event Action<bool> OnInventoryModeChanged;
    public bool IsRevealed => state.IsVisible;
    public bool IsInventoryOpen { get; private set; }

    [Header("참조")]
    [SerializeField] private WindowSystem window;

    [Header("설정")]
    [SerializeField, Tooltip("인벤토리가 닫혔을 때 HUD가 머무는 자리(StageHud/ClosedSlot). 커서가 이 영역(+여유)에 있으면 HUD를 보인다")] private RectTransform closedRevealArea;
    [SerializeField, Tooltip("영역 바깥 여유(px, 1080 높이 기준)")] private float revealMargin = 20f;
    [SerializeField, Tooltip("보일 이유가 사라진 뒤 HUD를 숨기기까지 기다리는 시간(초). 0 = 즉시")] private float hideDelay = 0.3f;

    private const float REFERENCE_HEIGHT = 1080f;

    private readonly HudRevealState state = new HudRevealState(true);
    private readonly Vector3[] corners = new Vector3[4];

    private void Start()
    {
        if (cannotInitialize) return;
        IsInventoryOpen = window != null && window.IsInventoryOpen;
        Tick(0f);
        OnInventoryModeChanged?.Invoke(IsInventoryOpen);
        OnRevealChanged?.Invoke(state.IsVisible);
    }

    private void Update()
    {
        if (cannotInitialize) return;
        Tick(Time.unscaledDeltaTime);
    }

    //Publics
    public void Tick(float dt)
    {
        bool inventoryOpen = window != null && window.IsInventoryOpen;
        bool inside = NativeWindow.TryGetCursorPosition(out Vector2 position);
        bool inArea = false;
        if (closedRevealArea != null)
        {
            //Screen Space Overlay 캔버스의 월드 코너는 화면 픽셀이다
            closedRevealArea.GetWorldCorners(corners);
            Vector2 min = corners[0];
            Vector2 max = corners[0];
            for (int i = 1; i < corners.Length; i++)
            {
                min = Vector2.Min(min, corners[i]);
                max = Vector2.Max(max, corners[i]);
            }
            float margin = revealMargin * Screen.height / REFERENCE_HEIGHT;
            inArea = HudRevealRule.IsInArea(inside, position, new Rect(min, max - min), margin);
        }
        Evaluate(inventoryOpen, inArea, dt);
    }

    public void Evaluate(bool inventoryOpen, bool cursorInArea, float dt)
    {
        if (inventoryOpen != IsInventoryOpen)
        {
            IsInventoryOpen = inventoryOpen;
            OnInventoryModeChanged?.Invoke(inventoryOpen);
        }
        bool before = state.IsVisible;
        state.Update(inventoryOpen || cursorInArea, dt, hideDelay);
        if (state.IsVisible != before) OnRevealChanged?.Invoke(state.IsVisible);
    }
}
