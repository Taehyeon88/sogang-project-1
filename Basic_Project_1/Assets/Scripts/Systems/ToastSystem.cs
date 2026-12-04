using UnityEngine;

//토스트 시스템. 인벤토리의 획득·버림 이벤트를 받아 알림 문구로 바꿔 ToastUI에 전달한다.
public class ToastSystem : Singleton<ToastSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private ToastUI toastUI;

    private InventorySystem subscribedInventory;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        if (subscribedInventory == null) return;

        subscribedInventory.OnItemAcquired += OnItemAcquired;
        subscribedInventory.OnItemDiscarded += OnItemDiscarded;
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnItemAcquired -= OnItemAcquired;
            subscribedInventory.OnItemDiscarded -= OnItemDiscarded;
        }
        subscribedInventory = null;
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
}
