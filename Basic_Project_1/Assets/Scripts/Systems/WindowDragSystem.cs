using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

//창 끌어 옮기기 시스템. 테두리 없는 게임 창은 제목 표시줄이 없으므로, 전투 바닥(dragArea)을 왼쪽 버튼으로 누른 채 끌면 창이 커서를 따라 움직인다. UI 위이거나 아이템을 드래그 중이면 시작하지 않는다. 바닥은 작업 표시줄 위에 겹쳐 올라갈 수 있고, 바닥 아래 변이 모니터 화면 아래 변까지만 내려간다. 실제 창 이동은 NativeWindow(Windows 빌드 전용)가 한다.
public class WindowDragSystem : Singleton<WindowDragSystem>
{
    public bool IsDragging { get; private set; }

    [Header("참조")]
    [SerializeField, Tooltip("잡고 끌 수 있는 영역(전투 바닥 Fill)")] private SpriteRenderer dragArea;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private DragDropSystem dragDrop;

    private Vector2Int cursorStart;
    private Vector2Int windowStart;

    private void Update()
    {
        if (cannotInitialize) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (IsDragging)
        {
            //창 밖에서 버튼을 떼면 Unity가 놓기를 못 받으므로 OS 버튼 상태로 판정한다
            if (!NativeWindow.IsLeftButtonHeld()) IsDragging = false;
            else FollowCursor();
            return;
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (!CanStartDrag(mouse.position.ReadValue(), IsPointerOverUI())) return;

        BeginDrag();
    }

    //Publics
    //이 화면 좌표에서 창 끌기를 시작할 수 있는지: UI 위가 아니고, 아이템 드래그 중이 아니며, 바닥 영역 안
    public bool CanStartDrag(Vector2 screenPoint, bool pointerOverUI)
    {
        if (pointerOverUI || dragArea == null || worldCamera == null) return false;
        if (dragDrop != null && dragDrop.IsDragging) return false;

        Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -worldCamera.transform.position.z));
        Bounds bounds = dragArea.bounds;
        return world.x >= bounds.min.x && world.x <= bounds.max.x && world.y >= bounds.min.y && world.y <= bounds.max.y;
    }

    //창 위쪽 y를 제한해 바닥 아래 변(창 아래 변에서 bottomMargin 위)이 모니터 화면 아래 변을 넘지 않게 한다. 위·좌우는 제한하지 않는다
    public static int ClampAboveMonitorBottom(int windowTop, int windowHeight, int monitorBottom, int bottomMargin)
    {
        return Mathf.Min(windowTop, monitorBottom - windowHeight + bottomMargin);
    }

    //창 아래 변에서 바닥 아래 변까지의 픽셀(투명 여백). 화면 크기 대신 창 높이로 계산해 창 크기를 바꾼 직후에도 맞는다
    public int GetGroundBottomMargin(int windowHeight)
    {
        if (dragArea == null || worldCamera == null || !worldCamera.orthographic) return 0;

        float cameraBottom = worldCamera.transform.position.y - worldCamera.orthographicSize;
        float ratio = (dragArea.bounds.min.y - cameraBottom) / (worldCamera.orthographicSize * 2f);
        return Mathf.Max(0, Mathf.RoundToInt(ratio * windowHeight));
    }

    //지금 창 위치를 다시 제한한다(창 크기를 바꾼 뒤 ResolutionSystem이 부름)
    public void KeepOnScreen()
    {
        if (!NativeWindow.TryGetWindowPosition(out Vector2Int position)) return;
        if (!NativeWindow.TryGetMonitorBottom(out int windowHeight, out int monitorBottom)) return;

        int top = ClampAboveMonitorBottom(position.y, windowHeight, monitorBottom, GetGroundBottomMargin(windowHeight));
        if (top != position.y) NativeWindow.MoveWindow(new Vector2Int(position.x, top));
    }

    //Privates
    private void BeginDrag()
    {
        if (!NativeWindow.TryGetCursorScreenPosition(out cursorStart)) return;
        if (!NativeWindow.TryGetWindowPosition(out windowStart)) return;

        IsDragging = true;
    }

    private void FollowCursor()
    {
        if (!NativeWindow.TryGetCursorScreenPosition(out Vector2Int cursor)) return;

        Vector2Int target = windowStart + (cursor - cursorStart);
        if (NativeWindow.TryGetMonitorBottom(out int windowHeight, out int monitorBottom)) target.y = ClampAboveMonitorBottom(target.y, windowHeight, monitorBottom, GetGroundBottomMargin(windowHeight));
        NativeWindow.MoveWindow(target);
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
