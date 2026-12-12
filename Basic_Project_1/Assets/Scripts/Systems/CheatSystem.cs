using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//[치트·임시] C 키를 누르면 지정한 유물 목록에서 서로 다른 유물을 임의로 골라(기본 4개), V 키를 누르면 지정한 무기 목록을 모두(항목별 세대·일반 등급) InventorySystem.Acquire로 한꺼번에 획득한다(보유 여부와 무관). 항상 켜져 있으므로 시연 빌드 전에 이 오브젝트를 끄거나 뺀다.
public class CheatSystem : Singleton<CheatSystem>
{
    [SerializeField] private InventorySystem inventory;
    [SerializeField, Tooltip("V 키로 모두 지급할 무기·세대 목록. 같은 무기도 세대가 다르면 따로 넣는다")] private List<CheatWeaponEntry> weapons = new();
    [SerializeField, Tooltip("임의로 뽑을 유물 목록")] private List<RelicItemSO> relics = new();
    [SerializeField, Tooltip("한 번에 지급할 유물 수. 목록이 이보다 적으면 있는 만큼만 준다")] private int relicCount = 4;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.cKey.wasPressedThisFrame) GiveRandomRelics();
        if (keyboard.vKey.wasPressedThisFrame) GiveAllWeapons();
    }

    //Publics
    //목록의 무기를 항목마다 하나씩 모두 획득시킨다(무기가 빈 항목 제외)
    public void GiveAllWeapons()
    {
        if (inventory == null || inventory.Current == null) return;

        List<ItemSpec> specs = new();
        foreach (CheatWeaponEntry entry in weapons)
        {
            if (entry == null || entry.Weapon == null) continue;

            specs.Add(new ItemSpec(entry.Weapon, entry.Generation));
        }
        if (specs.Count > 0) inventory.Acquire(specs);
    }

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
