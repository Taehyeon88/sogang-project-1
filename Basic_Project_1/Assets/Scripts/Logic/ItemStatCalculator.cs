using System.Collections.Generic;

//개체의 기본 수치 계산(순수 함수). 무기는 직업 스탯에 세대 곡선 공격력(무기 배율 포함) × 강화 배율(세대가 있을 때)과 등급으로 열린 추가 수치 줄을 적용하고, 지원 아이템은 등급 가산 %p를 더한 버프 목록을 만든다.
public static class ItemStatCalculator
{
    //Publics
    //무기 개체의 기본 스탯(시너지 적용 전, 등급 추가 줄 포함). 무기가 아니거나 직업이 없으면 0
    public static UnitStats GetWeaponBase(ItemInstance item, RarityTableSO rarityTable)
    {
        if (item == null || !(item.Data is WeaponItemSO weapon) || weapon.UnitClass == null) return default;

        UnitStats stats = GetWeaponRaw(item);
        foreach (StatBuff line in GetUnlockedLines(weapon.RarityLines, item.Rarity, rarityTable))
        {
            stats.ApplyPercent(line.Stat, line.Percent);
        }
        return stats;
    }

    //등급 추가 줄을 넣기 전의 무기 스탯(직업 스탯 + 세대 공격력). 등급·지원·빙고 %를 모두 더해 한 번만 곱할 때의 기준값
    public static UnitStats GetWeaponRaw(ItemInstance item)
    {
        if (item == null || !(item.Data is WeaponItemSO weapon) || weapon.UnitClass == null) return default;

        UnitClassSO unit = weapon.UnitClass;
        float attack = item.Generation != null ? GetWeaponAttack(item) : unit.Attack;
        return new UnitStats(attack, unit.MaxHP, unit.Defense, unit.AttackSpeed, unit.AttackRange, unit.MoveSpeed,
            unit.CritChance, unit.CritDamage);
    }

    //세대 무기의 기본 공격력: 반올림(곡선 값 × 무기 배율) × 강화 배율(등급 추가 줄 적용 전). 세대가 없으면 0
    public static float GetWeaponAttack(ItemInstance item)
    {
        if (item == null || item.Generation == null) return 0f;

        float multiplier = item.Data is WeaponItemSO weapon && weapon.UnitClass != null ? weapon.UnitClass.AttackMultiplier : 1f;
        return ItemLevelCurve.GetAttack(item.Generation, item.Level, multiplier) * EnhanceCalculator.GetAttackMultiplier(item);
    }

    //등급으로 열린 추가 수치 줄(무기 RarityLines 또는 지원 RarityBuffBonus의 앞에서부터)
    public static List<StatBuff> GetUnlockedLines(IReadOnlyList<StatBuff> lines, RarityType rarity, RarityTableSO rarityTable)
    {
        List<StatBuff> result = new();
        if (lines == null) return result;

        int count = RarityLookup.GetUnlockedLines(rarityTable, rarity);
        for (int i = 0; i < count && i < lines.Count; i++)
        {
            if (lines[i] != null) result.Add(lines[i]);
        }
        return result;
    }

    //지원 아이템의 실제 버프 목록. 열린 등급 가산을 같은 스탯 버프에 더하고, 없는 스탯이면 새 버프로 붙인다
    public static List<StatBuff> GetSupportBuffs(SupportItemSO support, RarityType rarity, RarityTableSO rarityTable)
    {
        List<StatType> order = new();
        Dictionary<StatType, float> sums = new();
        foreach (StatBuff buff in support.Buffs) Add(order, sums, buff);
        foreach (StatBuff bonus in GetUnlockedLines(support.RarityBuffBonus, rarity, rarityTable)) Add(order, sums, bonus);

        List<StatBuff> result = new(order.Count);
        foreach (StatType stat in order) result.Add(new StatBuff(stat, sums[stat]));
        return result;
    }

    //Privates
    private static void Add(List<StatType> order, Dictionary<StatType, float> sums, StatBuff buff)
    {
        if (buff == null) return;

        if (!sums.ContainsKey(buff.Stat))
        {
            sums[buff.Stat] = 0f;
            order.Add(buff.Stat);
        }
        sums[buff.Stat] += buff.Percent;
    }
}
