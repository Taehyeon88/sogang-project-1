using UnityEngine;
using UnityEngine.InputSystem;

//잠긴 칸 호버 시스템. 인벤토리 창이 열려 있고 드래그·아이템 메뉴·확인 팝업·해금 팝업·설정 창이 없을 때, 마우스가 잠긴 칸 위에 있으면 그 칸만 호버 상태로 바꾸고 툴팁을 띄운다.
//벗어나거나 조건이 깨지면 원래대로 돌린다. 호버 중인 칸을 클릭하면 CellUnlockSystem에 해금 팝업을 요청한다(해금 처리는 그쪽 몫).
public class LockedCellHoverSystem : Singleton<LockedCellHoverSystem>
{
    public bool IsHovering => hovered.HasValue;
    public Vector2Int? HoveredCell => hovered;

    [Header("참조")]
    [SerializeField] private WindowSystem window;
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private GridUI gridUI;
    [SerializeField] private LockedCellTooltipUI tooltip;
    [SerializeField] private CellUnlockSystem cellUnlock;
    [SerializeField] private SettingsWindowUI settingsWindow;

    private Vector2Int? hovered;
    private int hoveredCost;
    private bool hoveredAffordable;

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Refresh(mouse.position.ReadValue());
        if (hovered.HasValue && mouse.leftButton.wasPressedThisFrame) Click();
    }

    private void OnDisable()
    {
        Clear();
    }

    //Publics
    //마우스 화면 좌표로 호버 상태를 다시 판정한다
    public void Refresh(Vector2 screenPoint)
    {
        if (!CanHover() || !gridUI.TryGetCellAtScreenPoint(screenPoint, out Vector2Int cell) || !gridUI.IsLockedCell(cell))
        {
            Clear();
            return;
        }

        //같은 칸이어도 비용·보유량이 바뀌면(다른 칸 해금, 조각 획득) 호버 색과 툴팁을 다시 낸다
        int cost = cellUnlock != null ? cellUnlock.Cost : 0;
        bool affordable = cellUnlock == null || cellUnlock.CanAfford;
        if (hovered == cell && hoveredCost == cost && hoveredAffordable == affordable) return;

        hovered = cell;
        hoveredCost = cost;
        hoveredAffordable = affordable;
        gridUI.SetLockedHover(cell, affordable);
        if (tooltip != null) tooltip.Show(gridUI.GetCellScreenRect(cell), cost, affordable);
    }

    //호버 중인 잠긴 칸을 눌렀을 때: 해금 팝업을 요청한다(보유량이 모자라도 연다)
    public void Click()
    {
        if (!hovered.HasValue || cellUnlock == null) return;

        cellUnlock.OpenPopup(hovered.Value);
    }

    //Privates
    private bool CanHover()
    {
        if (gridUI == null || window == null || !window.IsInventoryOpen) return false;
        if (cellUnlock != null && cellUnlock.IsPopupOpen) return false;
        if (settingsWindow != null && settingsWindow.IsOpen) return false;

        return dragDrop == null || (!dragDrop.IsDragging && !dragDrop.IsConfirmOpen && !dragDrop.IsMenuOpen);
    }

    private void Clear()
    {
        if (!hovered.HasValue) return;

        hovered = null;
        if (gridUI != null) gridUI.SetLockedHover(null);
        if (tooltip != null) tooltip.Hide();
    }
}
