using System;
using System.Collections.Generic;

//강화·판매·분해 계산기(순수 함수). 성공률(기본 + 재료 등급 보너스, 최대 100), 세대별 강화 비용·판매가 조회, 유물 분해 조각 수 조회, 강화 가능 여부 검사, 성공 판정을 한다. 강화할 수 있는 것은 세대가 있는 무기뿐이다.
public static class EnhanceCalculator
{
    //Publics
    public static bool CanEnhance(ItemInstance item)
    {
        return item != null && item.Data is WeaponItemSO && item.Generation != null;
    }

    public static bool IsMaxLevel(ItemInstance item, EnhanceRuleSO rule)
    {
        return rule == null || item.EnhanceLevel >= rule.MaxLevel;
    }

    //대상의 다음 단계 기본 성공률 + 재료 등급 보너스. 재료가 없으면 보너스 0
    public static EnhanceChance GetChance(EnhanceRuleSO rule, ItemInstance target, ItemInstance material, RarityTableSO rarityTable)
    {
        float baseRate = target != null ? GetAt(rule != null ? rule.SuccessRates : null, target.EnhanceLevel) : 0f;
        float bonus = material != null ? RarityLookup.GetEnhanceBonus(rarityTable, material.Rarity) : 0f;
        return new EnhanceChance(baseRate, bonus);
    }

    //다음 단계로 강화하는 비용. 강화할 수 없거나 표에 없으면 0
    public static int GetCost(ItemInstance target)
    {
        if (!CanEnhance(target)) return 0;

        return (int)GetAt(ToFloats(target.Generation.EnhanceCosts), target.EnhanceLevel);
    }

    //판매가. 무기는 세대 표(세대·등급·강화 단계, 레벨과 무관)에서, 유물·지원은 등급 표에서 읽는다. 세대 없는 무기나 표에 없는 값은 판매 불가
    public static bool TryGetSellPrice(ItemInstance item, RarityTableSO rarityTable, out int price)
    {
        price = 0;
        if (item != null && (item.Data is RelicItemSO || item.Data is SupportItemSO))
        {
            price = RarityLookup.GetSellPrice(rarityTable, item.Rarity);
            return price > 0;
        }

        if (!CanEnhance(item)) return false;

        foreach (SellPriceRow row in item.Generation.SellPrices)
        {
            if (row == null || row.Rarity != item.Rarity) continue;
            if (item.EnhanceLevel < 0 || item.EnhanceLevel >= row.Prices.Count) return false;

            price = row.Prices[item.EnhanceLevel];
            return true;
        }
        return false;
    }

    //분해로 얻는 조각 수. 유물만 분해할 수 있고, 등급 표의 값이 0이면 분해 불가
    public static bool TryGetDismantleFragments(ItemInstance item, RarityTableSO rarityTable, out int amount)
    {
        amount = 0;
        if (item == null || !(item.Data is RelicItemSO)) return false;

        amount = RarityLookup.GetDismantleFragments(rarityTable, item.Rarity);
        return amount > 0;
    }

    //강화 가능 여부. 재료는 대상과 같은 아이템 SO·같은 세대의 다른 개체여야 한다(재료의 등급·레벨·강화 단계는 무관)
    public static EnhanceCheckType Check(EnhanceRuleSO rule, ItemInstance target, ItemInstance material, int gold)
    {
        if (target == null) return EnhanceCheckType.NO_TARGET;
        if (!CanEnhance(target)) return EnhanceCheckType.NOT_ENHANCEABLE;
        if (IsMaxLevel(target, rule)) return EnhanceCheckType.MAX_LEVEL;
        if (material == null) return EnhanceCheckType.NO_MATERIAL;
        if (material == target) return EnhanceCheckType.SAME_ITEM;
        if (material.Data != target.Data || material.Generation != target.Generation) return EnhanceCheckType.MATERIAL_MISMATCH;
        if (gold < GetCost(target)) return EnhanceCheckType.NOT_ENOUGH_GOLD;
        return EnhanceCheckType.OK;
    }

    //성공 판정. rng는 0 이상 1 미만
    public static bool Roll(EnhanceChance chance, Func<float> rng)
    {
        return rng() * 100f < chance.Total;
    }

    //강화가 반영된 무기 공격력 배율: 1 + 단계 × 단계당 % / 100 (단순 합산)
    public static float GetAttackMultiplier(ItemInstance item)
    {
        if (item == null || item.Generation == null) return 1f;

        return 1f + item.EnhanceLevel * item.Generation.EnhanceAttackPercent / 100f;
    }

    //Privates
    private static float GetAt(IReadOnlyList<float> values, int index)
    {
        return values != null && index >= 0 && index < values.Count ? values[index] : 0f;
    }

    private static List<float> ToFloats(List<int> values)
    {
        List<float> result = new(values.Count);
        foreach (int value in values) result.Add(value);
        return result;
    }
}
