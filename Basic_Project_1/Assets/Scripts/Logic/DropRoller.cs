using System;
using System.Collections.Generic;
using UnityEngine;

//드랍 굴림기(순수 함수). 드랍 여부(연속 미드랍만큼 확률 상승) → 종류 → 아이템 → 등급 순으로 굴리고, 종류 보정·천장·연속 방지·풀 대체를 적용한다. 등급은 추가 수치가 있는 아이템만 굴리고(나머지는 일반) 유물은 종류를 고른 뒤 등급을 먼저 굴려 그 등급의 유물 중에서 고른다(없으면 유물 전체. 결과 등급은 유물 SO 고정 등급). 천장은 결과 등급(등급 없는 아이템은 일반)으로 세고, 무기에는 현재 드랍 세대를 붙인다. 난수는 주입(0 이상 1 미만)받는다.
public static class DropRoller
{
    private const int CATEGORY_COUNT = 3;

    //굴리는 등급과 DropTableSO.RarityWeights의 순서(일반·희귀·에픽)
    private static readonly RarityType[] rollableRarities = { RarityType.COMMON, RarityType.RARE, RarityType.EPIC };

    //Publics
    //forceDrop이면 드랍 확률을 무시하고 1개를 확정으로 굴린다(웨이브 보장). 그 외에는 확률 통과 시 table.Rolls개
    public static DropRollResult Roll(DropTableSO table, DropContext context, DropRules rules, bool forceDrop, Func<float> rng)
    {
        List<ItemSpec> items = new();
        int pity = context.PityCounter;
        ItemDataSO previous = context.PreviousItem;
        if (table == null) return new DropRollResult(items, pity, previous);

        if (!forceDrop && rng() >= GetDropChance(table, context.MissCount, context.ChanceBonus)) return new DropRollResult(items, pity, previous);

        int rolls = forceDrop ? 1 : Mathf.Max(1, table.Rolls);
        for (int i = 0; i < rolls; i++)
        {
            bool pityActive = pity >= rules.PityThreshold;
            ItemDataSO item = RollItem(table, context, rules, previous, pityActive, rng, out RarityType? relicRolledRarity);
            if (item == null)
            {
                Debug.LogError($"[DropRoller] 드랍 풀이 비어 있음: {table.name}");
                break;
            }

            RarityType rarity = relicRolledRarity
                ?? (RarityLookup.CanHaveRarity(item) ? RollRarity(table, pityActive, rng) : RarityType.COMMON);
            RarityType fixedRarity = item is RelicItemSO relic ? relic.Rarity : rarity;
            items.Add(new ItemSpec(item, context.Generation, fixedRarity));
            previous = item;
            pity = fixedRarity >= RarityType.RARE ? 0 : pity + 1;
        }
        return new DropRollResult(items, pity, previous);
    }

    public static ItemCategoryType GetCategory(ItemDataSO item)
    {
        if (item is WeaponItemSO) return ItemCategoryType.WEAPON;
        if (item is RelicItemSO) return ItemCategoryType.RELIC;
        return ItemCategoryType.SUPPORT;
    }

    //드랍 확률 = 기본 확률 + 스테이지 보너스 + 증가분 × 연속 미드랍 횟수 (0~1로 제한)
    public static float GetDropChance(DropTableSO table, int missCount, float chanceBonus = 0f)
    {
        if (table == null) return 0f;
        return Mathf.Clamp01(table.DropChance + chanceBonus + table.ChanceIncrease * Mathf.Max(0, missCount));
    }

    //Privates
    //유물 카테고리에서 유물을 고르면 등급을 먼저 굴려 relicRolledRarity로 돌려준다(그 외에는 null)
    private static ItemDataSO RollItem(DropTableSO table, DropContext context, DropRules rules, ItemDataSO previous,
        bool pityActive, Func<float> rng, out RarityType? relicRolledRarity)
    {
        relicRolledRarity = null;
        int category = WeightedPicker.Pick(BuildCategoryWeights(table, context, rules), rng);

        List<DropPoolEntry> candidates = Gather(table, category);
        if (candidates.Count > 0 && category == (int)ItemCategoryType.RELIC)
        {
            RarityType rolled = RollRarity(table, pityActive, rng);
            relicRolledRarity = rolled;
            List<DropPoolEntry> sameRarity = candidates.FindAll(entry => ((RelicItemSO)entry.Item).Rarity == rolled);
            if (sameRarity.Count > 0) candidates = sameRarity;
        }
        if (candidates.Count == 0) candidates = Gather(table, -1);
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

    //천장이 켜져 있으면 희귀 미만은 제외한다. 가중치가 모두 0이면 일반
    private static RarityType RollRarity(DropTableSO table, bool pityActive, Func<float> rng)
    {
        List<float> weights = new(rollableRarities.Length);
        for (int i = 0; i < rollableRarities.Length; i++)
        {
            bool excluded = pityActive && rollableRarities[i] < RarityType.RARE;
            weights.Add(excluded ? 0f : GetWeight(table.RarityWeights, i));
        }

        int index = WeightedPicker.Pick(weights, rng);
        return index >= 0 ? rollableRarities[index] : RarityType.COMMON;
    }

    //category가 -1이면 종류 조건 없음
    private static List<DropPoolEntry> Gather(DropTableSO table, int category)
    {
        List<DropPoolEntry> result = new();
        foreach (DropPoolEntry entry in table.Pool)
        {
            if (entry == null || entry.Item == null || entry.Weight <= 0f) continue;
            if (category >= 0 && (int)GetCategory(entry.Item) != category) continue;

            result.Add(entry);
        }
        return result;
    }

    private static float GetWeight(IReadOnlyList<float> weights, int index)
    {
        return weights != null && index < weights.Count ? weights[index] : 0f;
    }
}
