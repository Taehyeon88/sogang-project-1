using System;
using System.Collections.Generic;
using UnityEngine;

//시너지 계산기. 격자를 받아 무기별 인원·방향별 공격 방식·최종 스탯·효과 목록을 돌려준다(미리보기·팝업·전투가 같은 결과를 읽음). 기본 스탯은 개체의 세대 곡선·등급 추가 줄을 포함하고(등급 표가 없으면 추가 줄 없음), 최종 스탯은 등급·지원·빙고 %를 모두 더해 한 번만 곱한다.
public static class SynergyResolver
{
    private static readonly Vector2Int[] neighborOffsets =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1)
    };

    //Publics
    public static SynergyResult Resolve(GridModel grid, int maxUnitsPerWeapon, IReadOnlyList<StatBuff> globalBuffs = null,
        RarityTableSO rarityTable = null)
    {
        List<PlacedItem> items = new(grid.Items);
        items.Sort((a, b) => a.InstanceId.CompareTo(b.InstanceId));

        List<PlacedItem> weapons = new();
        foreach (PlacedItem item in items)
        {
            if (item.Data is WeaponItemSO) weapons.Add(item);
        }

        Dictionary<int, List<SynergyEffect>> effects = new();
        Dictionary<int, int> rawHeadcounts = new();
        foreach (PlacedItem weapon in weapons)
        {
            effects[weapon.InstanceId] = new List<SynergyEffect>();
            rawHeadcounts[weapon.InstanceId] = 1;
        }

        foreach (PlacedItem item in items)
        {
            if (item.Data is RelicItemSO relic) ApplyRelic(grid, item, relic, effects, rawHeadcounts);
        }

        foreach (PlacedItem item in items)
        {
            if (item.Data is SupportItemSO support) ApplySupport(grid, item, support, weapons, effects, rarityTable);
        }

        if (globalBuffs != null)
        {
            foreach (PlacedItem weapon in weapons)
            {
                foreach (StatBuff buff in globalBuffs)
                {
                    effects[weapon.InstanceId].Add(new SynergyEffect(
                        SynergyEffectType.STAT_PERCENT, SynergySourceType.GLOBAL, -1, buff.Stat, buff.Percent, 1));
                }
            }
        }

        List<WeaponSynergy> results = new();
        foreach (PlacedItem weapon in weapons)
        {
            results.Add(BuildWeaponSynergy(weapon, maxUnitsPerWeapon,
                rawHeadcounts[weapon.InstanceId], effects[weapon.InstanceId], rarityTable));
        }
        return new SynergyResult(results);
    }

    //Privates
    private static void ApplyRelic(GridModel grid, PlacedItem relicItem, RelicItemSO relic,
        Dictionary<int, List<SynergyEffect>> effects, Dictionary<int, int> rawHeadcounts)
    {
        if (!RelicRules.IsActive(grid, relicItem)) return;

        Dictionary<int, int> sums = new();
        Dictionary<int, int> counts = new();
        List<int> order = new();

        foreach (RelicMarker marker in relic.Markers)
        {
            Vector2Int cell = relicItem.Position + relicItem.Shape.TransformCell(marker.Offset, relicItem.Rotation);
            PlacedItem target = grid.GetItemAt(cell);
            if (target == null || !(target.Data is WeaponItemSO)) continue;

            int id = target.InstanceId;
            if (!sums.ContainsKey(id))
            {
                sums[id] = 0;
                counts[id] = 0;
                order.Add(id);
            }
            sums[id] += marker.Value;
            counts[id]++;
        }

        foreach (int id in order)
        {
            rawHeadcounts[id] += sums[id];
            effects[id].Add(new SynergyEffect(
                SynergyEffectType.HEADCOUNT, SynergySourceType.RELIC, relicItem.InstanceId,
                default, sums[id], counts[id]));
        }
    }

    private static void ApplySupport(GridModel grid, PlacedItem supportItem, SupportItemSO support,
        List<PlacedItem> weapons, Dictionary<int, List<SynergyEffect>> effects, RarityTableSO rarityTable)
    {
        HashSet<int> targets = new();
        if (support.Area == SupportAreaType.GLOBAL)
        {
            foreach (PlacedItem weapon in weapons) targets.Add(weapon.InstanceId);
        }
        else
        {
            foreach (Vector2Int cell in supportItem.GetOccupiedCells())
            {
                foreach (Vector2Int offset in neighborOffsets)
                {
                    PlacedItem neighbor = grid.GetItemAt(cell + offset);
                    if (neighbor == null || neighbor == supportItem) continue;
                    if (neighbor.Data is WeaponItemSO) targets.Add(neighbor.InstanceId);
                }
            }
        }

        foreach (PlacedItem weapon in weapons)
        {
            if (!targets.Contains(weapon.InstanceId)) continue;

            foreach (StatBuff buff in ItemStatCalculator.GetSupportBuffs(support, supportItem.Item.Rarity, rarityTable))
            {
                effects[weapon.InstanceId].Add(new SynergyEffect(
                    SynergyEffectType.STAT_PERCENT, SynergySourceType.SUPPORT, supportItem.InstanceId,
                    buff.Stat, buff.Percent, 1));
            }
        }
    }

    private static WeaponSynergy BuildWeaponSynergy(PlacedItem weaponItem, int maxUnitsPerWeapon,
        int rawHeadcount, List<SynergyEffect> effects, RarityTableSO rarityTable)
    {
        WeaponItemSO weapon = (WeaponItemSO)weaponItem.Data;

        bool isHorizontal = !weapon.OrientationLocked && weaponItem.Rotation % 2 == 1;
        AttackModeSO mode = isHorizontal ? weapon.HorizontalMode : weapon.VerticalMode;
        if (mode == null && weapon.UnitClass != null) mode = weapon.UnitClass.DefaultAttackMode;
        float damageMultiplier = mode != null ? mode.DamageMultiplier : 1f;
        int targetCount = mode != null ? Math.Max(1, mode.MaxTargets) : 1;

        UnitStats baseStats = ItemStatCalculator.GetWeaponBase(weaponItem.Item, rarityTable);
        UnitStats rawStats = ItemStatCalculator.GetWeaponRaw(weaponItem.Item);
        if (mode != null)
        {
            baseStats.AttackSpeed *= mode.AttackSpeedMultiplier;
            rawStats.AttackSpeed *= mode.AttackSpeedMultiplier;
        }

        Dictionary<StatType, float> percentSums = new();
        ItemInstance instance = weaponItem.Item;
        if (instance != null)
        {
            foreach (StatBuff line in ItemStatCalculator.GetUnlockedLines(weapon.RarityLines, instance.Rarity, rarityTable))
            {
                percentSums.TryGetValue(line.Stat, out float sum);
                percentSums[line.Stat] = sum + line.Percent;
            }
        }
        foreach (SynergyEffect effect in effects)
        {
            if (effect.EffectType != SynergyEffectType.STAT_PERCENT) continue;

            percentSums.TryGetValue(effect.Stat, out float sum);
            percentSums[effect.Stat] = sum + effect.Value;
        }

        UnitStats finalStats = rawStats;
        foreach (KeyValuePair<StatType, float> pair in percentSums)
        {
            finalStats.ApplyPercent(pair.Key, pair.Value);
        }

        int headcount = Math.Max(0, Math.Min(maxUnitsPerWeapon, rawHeadcount));
        return new WeaponSynergy(weaponItem, rawHeadcount, headcount, isHorizontal,
            mode, damageMultiplier, baseStats, finalStats, effects, targetCount);
    }
}
