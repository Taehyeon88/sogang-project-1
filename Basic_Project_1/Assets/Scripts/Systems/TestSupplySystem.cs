using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//[임시] 테스트 지급 시스템. G 키로 지급 풀의 아이템을 순환하며 InventorySystem.Acquire에 넘긴다. F11에서 LootSystem이 생기면 제거한다.
public class TestSupplySystem : Singleton<TestSupplySystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private List<ItemDataSO> pool = new();
    [SerializeField] private int countPerKey = 1;

    private int nextIndex;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.gKey.wasPressedThisFrame) Supply(countPerKey);
    }

    //Publics
    //풀을 순환하며 count개를 지급한다. 풀이 비었거나 count가 0 이하면 아무 일도 하지 않는다
    public void Supply(int count)
    {
        if (inventory == null || pool.Count == 0 || count <= 0) return;

        List<ItemDataSO> items = new(count);
        for (int i = 0; i < count; i++)
        {
            items.Add(pool[nextIndex % pool.Count]);
            nextIndex++;
        }
        inventory.Acquire(items);
    }
}
