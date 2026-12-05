using UnityEngine;

//테스트용 인벤토리 도우미. 격자 아이템을 InstanceId로 찾아 빼낸다(판매·강화 재료 소모와 같은 InventorySystem.Remove 경로).
public static class TestInventory
{
    public static bool RemoveFromGrid(InventorySystem inventory, int instanceId)
    {
        foreach (PlacedItem placed in inventory.Current.Grid.Items)
        {
            if (placed.InstanceId == instanceId) return inventory.Remove(placed.Item);
        }
        return false;
    }
}
