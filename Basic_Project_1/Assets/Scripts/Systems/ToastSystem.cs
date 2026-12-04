using UnityEngine;

//토스트 시스템. 인벤토리의 획득·버림, 강화 결과·판매 이벤트를 받아 알림 문구로 바꿔 ToastUI에 전달한다.
public class ToastSystem : Singleton<ToastSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField] private ToastUI toastUI;

    private InventorySystem subscribedInventory;
    private EnhanceSystem subscribedEnhance;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedEnhance = enhance;

        if (subscribedInventory != null)
        {
            subscribedInventory.OnItemAcquired += OnItemAcquired;
            subscribedInventory.OnItemDiscarded += OnItemDiscarded;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced += OnEnhanced;
            subscribedEnhance.OnSold += OnSold;
        }
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnItemAcquired -= OnItemAcquired;
            subscribedInventory.OnItemDiscarded -= OnItemDiscarded;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced -= OnEnhanced;
            subscribedEnhance.OnSold -= OnSold;
        }
        subscribedInventory = null;
        subscribedEnhance = null;
    }

    //Privates
    private void OnItemAcquired(AcquireResult result)
    {
        if (toastUI != null) toastUI.Show(ToastMessages.Acquired(result));
    }

    private void OnItemDiscarded(ItemInstance item)
    {
        if (toastUI != null) toastUI.Show(ToastMessages.Discarded(item?.Data));
    }

    private void OnEnhanced(ItemInstance item, bool success)
    {
        if (toastUI != null) toastUI.Show(EnhanceMessages.Enhanced(item, success));
    }

    private void OnSold(ItemInstance item, int price)
    {
        if (toastUI != null) toastUI.Show(EnhanceMessages.Sold(price));
    }
}
