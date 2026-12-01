using System;
using System.Collections.Generic;
using UnityEngine;

//드랍 굴림기(순수 함수). 드랍 여부 → 종류 → 희귀도 → 아이템 4단계로 굴리고, 종류 보정·천장·연속 방지·풀 대체를 적용한다. 난수는 주입(0 이상 1 미만)받는다.
public static class DropRoller
{
    private const int CATEGORY_COUNT = 3;
    private const int RARITY_COUNT = 4;

    //Publics
    //forceDrop이면 드랍 확률을 무시하고 1개를 확정으로 굴린다(웨이브 보장). 그 외에는 확률 통과 시 table.Rolls개
    public static DropRollResult Roll(DropTableSO table, DropContext context, DropRules rules, bool forceDrop, Func<float> rng)
    {
        List<ItemDataSO> items = new();
        int pity = context.PityCounter;
        ItemDataSO previous = context.PreviousItem;
        if (table == null) return new DropRollResult(items, pity, previous);

        if (!forceDrop && rng() >= table.DropChance) return new DropRollResult(items, pity, previous);

        int rolls = forceDrop ? 1 : Mathf.Max(1, table.Rolls);
        for (int i = 0; i < rolls; i++)
        {
            bool pityActive = pity >= rules.PityThreshold;
            ItemDataSO item = RollOne(table, context, rules, previous, pityActive, rng);
            if (item == null)
            {
                Debug.LogError($"[DropRoller] 드랍 풀이 비어 있음: {table.name}");
                break;
            }

            items.Add(item);
            previous = item;
            pity = item.Rarity >= RarityType.RARE ? 0 : pity + 1;
        }
        return new DropRollResult(items, pity, previous);
    }

    public static ItemCategoryType GetCategory(ItemDataSO item)
    {
        if (item is WeaponItemSO) return ItemCategoryType.WEAPON;
        if (item is RelicItemSO) return ItemCategoryType.RELIC;
        return ItemCategoryType.SUPPORT;
    }

    //Privates
    private static ItemDataSO RollOne(DropTableSO table, DropContext context, DropRules rules, ItemDataSO previous,
        bool pityActive, Func<float> rng)
    {
        int category = WeightedPicker.Pick(BuildCategoryWeights(table, context, rules), rng);
        int rarity = WeightedPicker.Pick(BuildRarityWeights(table, pityActive), rng);

        List<DropPoolEntry> candidates = FilterPool(table, category, rarity, pityActive);
        if (candidates.Count == 0) return null;

        List<float> weights = new(candidates.Count);
        foreach (DropPoolEntry entry in candidates)
        {
            float weight = entry.Weight;
            if (entry.Item == previous) weight *= rules.RepeatItemMultiplier;
            weights.Add(weight);
        }

        int index = WeightedPicker.Pick(weights, rng);
        return index >= 0 ? candidates[index].Item : null;
    }

    private static List<float> BuildCategoryWeights(DropTableSO table, DropContext context, DropRules rules)
    {
        List<float> weights = new(CATEGORY_COUNT);
        for (int i = 0; i < CATEGORY_COUNT; i++) weights.Add(GetWeight(table.CategoryWeights, i));

        int weapon = (int)ItemCategoryType.WEAPON;
        int relic = (int)ItemCategoryType.RELIC;
        if (context.WeaponCount <= rules.WeaponBoostMaxCount) weights[weapon] *= rules.WeaponBoostMultiplier;
        if (context.RelicCount >= context.WeaponCount) weights[relic] *= rules.RelicOverWeaponMultiplier;
        return weights;
    }

    //천장이 켜져 있으면 일반·고급은 제외해 희귀 이상만 고른다
    private static List<float> BuildRarityWeights(DropTableSO table, bool pityActive)
    {
        List<float> weights = new(RARITY_COUNT);
        for (int i = 0; i < RARITY_COUNT; i++)
        {
            bool excluded = pityActive && i < (int)RarityType.RARE;
            weights.Add(excluded ? 0f : GetWeight(table.RarityWeights, i));
        }
        return weights;
    }

    //종류·희귀도가 모두 맞는 항목 → 없으면 같은 종류 전체 → 없으면 풀 전체 순으로 대체한다(천장 중에는 각 단계에서 희귀 이상을 먼저 시도)
    private static List<DropPoolEntry> FilterPool(DropTableSO table, int category, int rarity, bool pityActive)
    {
        List<DropPoolEntry> exact = Collect(table, category, rarity, false);
        if (exact.Count > 0) return exact;

        List<DropPoolEntry> sameCategory = Collect(table, category, -1, pityActive);
        if (sameCategory.Count > 0) return sameCategory;

        return Collect(table, -1, -1, pityActive);
    }

    //category·rarity가 -1이면 조건 없음. rareOnly면 희귀 이상만 모으고, 하나도 없으면 조건 없이 다시 모은다
    private static List<DropPoolEntry> Collect(DropTableSO table, int category, int rarity, bool rareOnly)
    {
        List<DropPoolEntry> result = Gather(table, category, rarity, rareOnly);
        if (result.Count == 0 && rareOnly) result = Gather(table, category, rarity, false);
        return result;
    }

    private static List<DropPoolEntry> Gather(DropTableSO table, int category, int rarity, bool rareOnly)
    {
        List<DropPoolEntry> result = new();
        foreach (DropPoolEntry entry in table.Pool)
        {
            if (entry == null || entry.Item == null || entry.Weight <= 0f) continue;
            if (category >= 0 && (int)GetCategory(entry.Item) != category) continue;
            if (rarity >= 0 && (int)entry.Item.Rarity != rarity) continue;
            if (rareOnly && entry.Item.Rarity < RarityType.RARE) continue;

            result.Add(entry);
        }
        return result;
    }

    private static float GetWeight(IReadOnlyList<float> weights, int index)
    {
        return weights != null && index < weights.Count ? weights[index] : 0f;
    }
}
