using UnityEngine;

//토스트 시스템. 인벤토리의 획득, 강화 결과·판매 이벤트를 받아 알림 문구로 바꿔 ToastUI에 전달한다.
public class ToastSystem : Singleton<ToastSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField] private WindowSystem window;
    [SerializeField] private ToastUI toastUI;

    private InventorySystem subscribedInventory;
    private EnhanceSystem subscribedEnhance;
    private WindowSystem subscribedWindow;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedEnhance = enhance;
        subscribedWindow = window;

        if (subscribedInventory != null)
        {
            subscribedInventory.OnItemAcquired += OnItemAcquired;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced += OnEnhanced;
            subscribedEnhance.OnSold += OnSold;
            subscribedEnhance.OnDismantled += OnDismantled;
        }
        if (subscribedWindow != null)
        {
            subscribedWindow.OnInventoryWindowToggled += OnInventoryWindowToggled;
            if (toastUI != null) toastUI.SetInventoryOpen(subscribedWindow.IsInventoryOpen);
        }
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnItemAcquired -= OnItemAcquired;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced -= OnEnhanced;
            subscribedEnhance.OnSold -= OnSold;
            subscribedEnhance.OnDismantled -= OnDismantled;
        }
        if (subscribedWindow != null)
        {
            subscribedWindow.OnInventoryWindowToggled -= OnInventoryWindowToggled;
        }
        subscribedInventory = null;
        subscribedEnhance = null;
        subscribedWindow = null;
    }

    //Privates
    private void OnItemAcquired(AcquireResult result)
    {
        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        if (toastUI != null) toastUI.Show(ToastMessages.Acquired(result, rarityTable));
    }

    private void OnInventoryWindowToggled(bool open)
    {
        if (toastUI != null) toastUI.SetInventoryOpen(open);
    }

    private void OnEnhanced(ItemInstance item, bool success)
    {
        if (toastUI != null) toastUI.Show(EnhanceMessages.Enhanced(item, success));
    }

    private void OnSold(ItemInstance item, int price)
    {
        if (toastUI != null) toastUI.Show(EnhanceMessages.Sold(price));
    }

    private void OnDismantled(ItemInstance item, int amount)
    {
        if (toastUI != null) toastUI.Show(EnhanceMessages.Dismantled(amount));
    }
}
