using System.Collections.Generic;
using UnityEngine;

//창 모양 시스템. 인벤토리 창이 열려 있으면 게임 창 전체를 쓰고, 닫혀 있으면 보이는 UI(전투 바닥·HUD 슬롯·통계·토스트·열린 팝업) 사각형만 창 영역으로 남긴다. 투명한 빈 곳이 OS 창으로 남아 뒤의 파일·앱 클릭을 가로채지 않게 한다. 창 크기·렌더 해상도는 바꾸지 않는다. 실제 자르기는 NativeWindow(Windows 빌드 전용)가 한다. 저장하지 않는 런타임 상태.
public class WindowShapeSystem : Singleton<WindowShapeSystem>
{
    public IReadOnlyList<RectInt> CurrentRects => applied;
    public bool IsClipped => applied != null;

    [Header("참조")]
    [SerializeField] private WindowSystem window;
    [SerializeField] private Camera worldCamera;
    [SerializeField, Tooltip("전투 바닥(WindowDragSystem의 dragArea와 같은 SpriteRenderer)")] private SpriteRenderer groundArea;
    [SerializeField, Tooltip("닫힘일 때 남길 전투 영역을 직접 지정하는 월드 공간 RectTransform(Canvas 밖, Rect 툴로 크기 조정). 비우면 groundArea + groundMargin을 쓴다. 지정하면 이 범위 그대로 쓰고 마진은 더하지 않는다")] private RectTransform battleClipArea;
    [SerializeField, Tooltip("닫힘일 때 남길 UI 사각형. 켜져 있는(activeInHierarchy) 것만 포함. 예: HUD ClosedSlot, 통계 오버레이, 설정 창, 확인 팝업, 아이템 팝업")] private RectTransform[] uiAreas;
    [SerializeField, Tooltip("자식 사각형을 각각 남길 컨테이너. 예: 토스트가 쌓이는 부모(켜진 자식만 포함)")] private RectTransform[] childAreaContainers;

    [Header("설정")]
    [SerializeField, Min(0f), Tooltip("전투 바닥(groundArea) 사각형 바깥 여유(px). battleClipArea를 지정하면 쓰지 않는다. 바닥 밖으로 나가는 유닛·투사체·피해 숫자가 잘리지 않게 한다")] private float groundMargin = 40f;
    [SerializeField, Min(0f), Tooltip("UI 사각형 바깥 여유(px). HUD 자동 숨김의 revealMargin(20px, 1080 높이 기준)보다 크게 둔다")] private float uiMargin = 24f;

    private readonly Vector3[] corners = new Vector3[4];
    private List<RectInt> applied;
    private WindowSystem subscribedWindow;

    private void OnEnable()
    {
        subscribedWindow = window;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnInventoryToggled;
    }

    private void OnDisable()
    {
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnInventoryToggled;
        subscribedWindow = null;
    }

    private void Start()
    {
        if (cannotInitialize) return;
        Reapply();
    }

    private void Update()
    {
        if (cannotInitialize) return;
        if (window != null && window.IsInventoryOpen) return;

        Refresh(false);
    }

    //Publics
    //지금 상태대로 창 영역을 다시 적용한다(창 스타일·해상도를 바꾼 뒤 OS가 영역을 풀었을 수 있어 부른다)
    public void Reapply()
    {
        Refresh(true);
    }

    //닫힘이면 보이는 UI 사각형으로, 열림이면 전체로 창 영역을 맞춘다. 사각형이 그대로면 force가 아닌 한 다시 부르지 않는다
    public void Refresh(bool force)
    {
        if (window != null && window.IsInventoryOpen)
        {
            if (!force && applied == null) return;

            applied = null;
            NativeWindow.ClearWindowRegion();
            return;
        }

        List<RectInt> next = CollectRects();
        if (!force && applied != null && WindowRegionRule.AreSame(applied, next)) return;

        //남길 영역이 하나도 없으면 창 전체를 쓴다(창이 사라져 되돌릴 수 없는 상태 방지)
        if (next.Count == 0)
        {
            applied = null;
            NativeWindow.ClearWindowRegion();
            return;
        }

        applied = next;
        NativeWindow.SetWindowRegion(next);
    }

    //Privates
    private void OnInventoryToggled(bool open)
    {
        Refresh(true);
    }

    private List<RectInt> CollectRects()
    {
        List<(Rect rect, float margin)> screenRects = new List<(Rect rect, float margin)>();
        float scale = Screen.height / 1080f;

        if (TryGetBattleRect(out Rect battle, out float battleMargin)) screenRects.Add((battle, battleMargin));

        if (uiAreas != null)
        {
            foreach (RectTransform area in uiAreas)
            {
                if (area != null && area.gameObject.activeInHierarchy) screenRects.Add((GetScreenRect(area), uiMargin * scale));
            }
        }

        if (childAreaContainers != null)
        {
            foreach (RectTransform container in childAreaContainers)
            {
                if (container == null || !container.gameObject.activeInHierarchy) continue;

                foreach (Transform child in container)
                {
                    if (child is RectTransform childRect && child.gameObject.activeInHierarchy) screenRects.Add((GetScreenRect(childRect), uiMargin * scale));
                }
            }
        }

        return WindowRegionRule.Build(screenRects, Screen.width, Screen.height);
    }

    private Rect GetScreenRect(RectTransform target)
    {
        target.GetWorldCorners(corners);
        return WindowRegionRule.FromCorners(corners);
    }

    //전투 영역: 직접 지정한 battleClipArea가 있으면 그 범위(여유 0), 없으면 바닥 bounds + groundMargin
    private bool TryGetBattleRect(out Rect rect, out float margin)
    {
        rect = default;
        margin = 0f;
        if (worldCamera == null) return false;

        if (battleClipArea != null)
        {
            if (!battleClipArea.gameObject.activeInHierarchy) return false;

            battleClipArea.GetWorldCorners(corners);
            rect = WorldToScreenRect(corners[0], corners[2]);
            return true;
        }

        if (groundArea == null || !groundArea.gameObject.activeInHierarchy) return false;

        Bounds bounds = groundArea.bounds;
        rect = WorldToScreenRect(bounds.min, bounds.max);
        margin = groundMargin;
        return true;
    }

    private Rect WorldToScreenRect(Vector3 worldA, Vector3 worldB)
    {
        Vector3 a = worldCamera.WorldToScreenPoint(worldA);
        Vector3 b = worldCamera.WorldToScreenPoint(worldB);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }
}
