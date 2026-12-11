using System;
using UnityEngine;

//칸 해금 시스템. 잠긴 칸의 해금 팝업 상태(열림·대상 칸)와 해금 비용을 소유하고, "예"가 눌리면 유물 조각을 차감한 뒤 칸을 연다(차감과 열기는 한 메서드에서 처리해 한쪽만 되는 상태를 남기지 않는다).
//팝업이 열려 있는 동안은 호버 강조·우클릭 메뉴를 막는다(HighlightSystem.Suppress). 실제 팝업 표시는 OnPopupChanged를 구독한 CellUnlockPopupUI가 한다.
public class CellUnlockSystem : Singleton<CellUnlockSystem>
{
    public event Action<bool, Vector2Int> OnPopupChanged;
    public event Action<Vector2Int> OnCellUnlocked;
    public bool IsPopupOpen { get; private set; }
    public Vector2Int PopupCell { get; private set; }

    //다음 해금 비용(유물 조각). 밸런스가 없으면 해금할 수 없게 최댓값
    public int Cost
    {
        get
        {
            GameBalanceSO balance = DataSystem.Instance != null ? DataSystem.Instance.Balance : null;
            if (balance == null || inventory == null) return int.MaxValue;

            return CellUnlockRules.GetCost(inventory.UnlockCount, balance.CellUnlockBaseCost, balance.CellUnlockCostStep);
        }
    }

    public int Owned => fragments != null ? fragments.Fragments : 0;
    public bool CanAfford => Owned >= Cost;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private FragmentSystem fragments;
    [SerializeField] private HighlightSystem highlight;

    //Publics
    //잠긴 칸의 해금 팝업을 연다. 잠긴 칸이 아니거나 이미 열려 있으면 무시(보유량이 모자라도 연다 — 부족분을 보여 주기 위해)
    public bool OpenPopup(Vector2Int cell)
    {
        if (IsPopupOpen || !IsLocked(cell)) return false;

        IsPopupOpen = true;
        PopupCell = cell;
        if (highlight != null) highlight.Suppress(true);
        OnPopupChanged?.Invoke(true, cell);
        return true;
    }

    public void ClosePopup()
    {
        if (!IsPopupOpen) return;

        IsPopupOpen = false;
        if (highlight != null) highlight.Suppress(false);
        OnPopupChanged?.Invoke(false, PopupCell);
    }

    //팝업의 "예". 팝업을 먼저 닫아 연타를 막고, 조건(잠긴 칸·조각 충분)이 맞을 때만 조각 차감 → 칸 열기를 처리한다. 열었으면 true
    public bool ConfirmUnlock()
    {
        if (!IsPopupOpen) return false;

        Vector2Int cell = PopupCell;
        ClosePopup();
        return TryUnlock(cell);
    }

    //칸을 해금한다. 이미 열린 칸·조각 부족이면 아무것도 바꾸지 않는다
    public bool TryUnlock(Vector2Int cell)
    {
        if (inventory == null || fragments == null || !IsLocked(cell)) return false;

        if (!fragments.TrySpend(Cost)) return false;

        inventory.UnlockCell(cell);
        OnCellUnlocked?.Invoke(cell);
        return true;
    }

    //Privates
    private bool IsLocked(Vector2Int cell)
    {
        return inventory != null && inventory.Current != null && inventory.Current.Grid.IsLocked(cell);
    }
}
