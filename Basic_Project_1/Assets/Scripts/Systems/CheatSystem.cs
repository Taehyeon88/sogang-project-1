using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//[치트·임시] C 키를 누르면 지정한 유물 목록에서 서로 다른 유물을 임의로 골라 InventorySystem.Acquire로 한꺼번에 획득한다(기본 4개, 보유 여부와 무관). 항상 켜져 있으므로 시연 빌드 전에 이 오브젝트를 끄거나 뺀다.
public class CheatSystem : Singleton<CheatSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField, Tooltip("임의로 뽑을 유물 목록")] private List<RelicItemSO> relics = new();
    [SerializeField, Tooltip("한 번에 지급할 유물 수. 목록이 이보다 적으면 있는 만큼만 준다")] private int relicCount = 4;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame) GiveRandomRelics();
    }

    //Publics
    //목록에서 겹치지 않게 임의로 골라 획득시킨다
    public void GiveRandomRelics()
    {
        if (inventory == null || inventory.Current == null) return;

        List<RelicItemSO> candidates = new();
        foreach (RelicItemSO relic in relics)
        {
            if (relic != null && !candidates.Contains(relic)) candidates.Add(relic);
        }

        int count = Mathf.Min(relicCount, candidates.Count);
        if (count <= 0) return;

        List<ItemSpec> specs = new(count);
        for (int i = 0; i < count; i++)
        {
            int picked = Random.Range(i, candidates.Count);
            (candidates[i], candidates[picked]) = (candidates[picked], candidates[i]);
            specs.Add(new ItemSpec(candidates[i]));
        }
        inventory.Acquire(specs);
    }
}
