using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//[치트·임시] C 키를 누르면 지정한 아이템 중 아직 없는 것(격자·대기 슬롯에 없는 것)만 InventorySystem.Acquire로 한꺼번에 획득한다(무기는 지정 세대·일반 등급). 항상 켜져 있으므로 시연 빌드 전에 이 오브젝트를 끄거나 뺀다.
public class CheatSystem : Singleton<CheatSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private List<ItemDataSO> items = new();
    [SerializeField] private GenerationSO generation;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame) GiveMissingItems();
    }

    //Publics
    //아직 없는 아이템만 획득시킨다. 모두 있으면 로그만 남긴다
    public void GiveMissingItems()
    {
        if (inventory == null || inventory.Current == null) return;

        List<ItemDataSO> owned = new();
        foreach (PlacedItem placed in inventory.Current.Grid.Items) owned.Add(placed.Data);
        if (inventory.TrayItems != null)
        {
            foreach (ItemInstance item in inventory.TrayItems) owned.Add(item?.Data);
        }

        List<ItemDataSO> missing = CheatItemFilter.FilterMissing(items, owned);
        if (missing.Count == 0)
        {
            Debug.Log("[Cheat] 지급할 아이템 없음(모두 보유 중)");
            return;
        }

        List<ItemSpec> specs = new(missing.Count);
        foreach (ItemDataSO item in missing) specs.Add(new ItemSpec(item, generation));
        inventory.Acquire(specs);
    }
}
