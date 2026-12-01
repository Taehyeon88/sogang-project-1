using System;
using UnityEngine;
using UnityEngine.InputSystem;

//드래그 앤 드롭 시스템. 마우스·키보드 입력을 읽어 아이템 집기·회전·놓기를 처리하고, 미리보기 변화를 이벤트로 알린다. 취소(Esc 등)는 WindowSystem이 Cancel()로 요청한다.
[DefaultExecutionOrder(-100)]
public class DragDropSystem : Singleton<DragDropSystem>
{
    public event Action<bool> OnDragStateChanged;
    public event Action<PlacementPreview> OnPreviewChanged;
    public bool IsDragging => session != null;
    public bool InputEnabled { get; private set; } = true;

    [SerializeField] private InventorySystem inventory;
    [SerializeField] private GridUI gridUI;

    private DragSession session;
    private Vector2Int cursorCell;

    private void Update()
    {
        ReadInput();
    }

    //Publics
    public bool BeginDrag(Vector2Int cell)
    {
        if (IsDragging || inventory == null) return false;

        LayoutSnapshot snapshot = inventory.Current;
        if (snapshot == null) return false;

        PlacedItem item = snapshot.Grid.GetItemAt(cell);
        if (item == null) return false;

        session = new DragSession(snapshot, item.InstanceId, cell);
        cursorCell = cell;
        OnDragStateChanged?.Invoke(true);
        RaisePreview();
        return true;
    }

    public void MoveCursor(Vector2Int cell)
    {
        if (!IsDragging || cell == cursorCell) return;

        cursorCell = cell;
        RaisePreview();
    }

    public void Rotate()
    {
        if (!IsDragging) return;

        session.Rotate();
        RaisePreview();
    }

    //놓기. 유효한 위치면 이동을 요청하고, 아니면 원위치(변경 없음). 이동했으면 true
    public bool Confirm()
    {
        if (!IsDragging) return false;

        PlacementPreview preview = session.Preview(cursorCell, inventory.MaxUnitsPerWeapon);
        bool moved = false;
        if (preview.CanDrop)
        {
            PlacedItem candidate = preview.Candidate;
            moved = inventory.TryMove(candidate.InstanceId, candidate.Position, candidate.Rotation);
        }

        EndDrag();
        return moved;
    }

    public void Cancel()
    {
        if (!IsDragging) return;

        EndDrag();
    }

    //마우스·키보드 입력 읽기 켜기/끄기(인벤토리 창이 열려 있을 때만 켠다). 공개 메서드(BeginDrag 등)는 영향받지 않는다
    public void SetInputEnabled(bool enabled)
    {
        InputEnabled = enabled;
    }

    //Privates
    private void ReadInput()
    {
        if (!InputEnabled) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || gridUI == null) return;

        Keyboard keyboard = Keyboard.current;
        Vector2Int cell = gridUI.ScreenPointToCell(mouse.position.ReadValue());

        if (!IsDragging)
        {
            if (mouse.leftButton.wasPressedThisFrame) BeginDrag(cell);
            return;
        }

        bool rotatePressed = mouse.rightButton.wasPressedThisFrame || (keyboard != null && keyboard.rKey.wasPressedThisFrame);
        if (rotatePressed) Rotate();

        MoveCursor(cell);
        if (mouse.leftButton.wasReleasedThisFrame) Confirm();
    }

    private void RaisePreview()
    {
        OnPreviewChanged?.Invoke(session.Preview(cursorCell, inventory.MaxUnitsPerWeapon));
    }

    private void EndDrag()
    {
        session = null;
        OnPreviewChanged?.Invoke(null);
        OnDragStateChanged?.Invoke(false);
    }
}
