using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

//아이템 팝업 내용 생성기(순수 함수). 격자의 아이템은 스냅샷(시너지 결과·빙고 포함)으로, 대기 슬롯의 아이템은 개체 정보만으로 줄 목록을 만든다. 숫자는 SynergyResolver 결과를 그대로 쓴다.
//무기 순서: 머리(이름·레벨·등급) / 세대·최대 레벨 / 무기 공격력 / 열린 등급 추가 수치(잠긴 줄은 숨김) / 직업 / 스탯 최종(기본) / 방향 2줄 / 효과 출처 / 부대원 수 / 설명
public static class PopupContentBuilder
{
    //Publics
    //격자에 놓인 아이템의 팝업. 격자에 없는 ID면 null
    public static PopupContent ForPlaced(LayoutSnapshot snapshot, int instanceId, RarityTableSO rarityTable = null)
    {
        PlacedItem item = FindItem(snapshot.Grid, instanceId);
        if (item == null || item.Item == null) return null;

        List<PopupLine> lines = new();
        AddHead(lines, item.Item);
        switch (item.Data)
        {
            case WeaponItemSO weapon: AddPlacedWeapon(lines, snapshot, item, weapon, rarityTable); break;
            case RelicItemSO relic: AddPlacedRelic(lines, snapshot, item, relic); break;
            case SupportItemSO support: AddPlacedSupport(lines, snapshot, item, support, rarityTable); break;
        }
        AddDescription(lines, item.Data);
        return Build(lines, item.Item, rarityTable);
    }

    //대기 슬롯 아이템의 팝업(효과는 아직 없음). null이면 null
    public static PopupContent ForTray(ItemInstance item, RarityTableSO rarityTable = null)
    {
        if (item == null || item.Data == null) return null;

        List<PopupLine> lines = new();
        AddHead(lines, item);
        switch (item.Data)
        {
            case WeaponItemSO weapon: AddTrayWeapon(lines, item, weapon, rarityTable); break;
            case RelicItemSO relic: lines.Add(new PopupLine(PopupLineType.INFO, DescribeMarkers(relic))); break;
            case SupportItemSO support: AddSupportInfo(lines, item, support, rarityTable); break;
        }
        lines.Add(new PopupLine(PopupLineType.NEUTRAL, "대기 중 — 격자에 놓으면 효과가 계산됩니다"));
        AddDescription(lines, item.Data);
        return Build(lines, item, rarityTable);
    }

    public static string GetStatName(StatType stat)
    {
        switch (stat)
        {
            case StatType.ATTACK: return "공격력";
            case StatType.MAX_HP: return "체력";
            case StatType.DEFENSE: return "방어력";
            case StatType.CRIT_CHANCE: return "치명타 확률";
            case StatType.CRIT_DAMAGE: return "치명타 피해";
            default: return "공격 속도";
        }
    }

    //Privates
    private static PopupContent Build(List<PopupLine> lines, ItemInstance item, RarityTableSO rarityTable)
    {
        return new PopupContent(lines, item.Rarity, RarityLookup.GetColor(rarityTable, item.Rarity, Color.white));
    }

    private static PlacedItem FindItem(GridModel grid, int instanceId)
    {
        foreach (PlacedItem item in grid.Items)
        {
            if (item.InstanceId == instanceId) return item;
        }
        return null;
    }

    //머리(이름 Lv.N · 등급 · 종류)와 세대가 있으면 세대·최대 레벨 줄
    private static void AddHead(List<PopupLine> lines, ItemInstance item)
    {
        string level = item.Generation != null ? $" Lv.{item.Level}" : string.Empty;
        string category = GetCategoryName(item.Data);
        lines.Add(new PopupLine(PopupLineType.HEAD, $"{GetName(item.Data)}{level} · {RarityLookup.GetName(item.Rarity)} · {category}"));

        if (item.Generation != null)
        {
            lines.Add(new PopupLine(PopupLineType.INFO, $"{item.Generation.Number}세대 - {category} · 최대 레벨 {item.Generation.LevelCap}"));
        }
    }

    private static void AddDescription(List<PopupLine> lines, ItemDataSO data)
    {
        if (!string.IsNullOrEmpty(data.Description)) lines.Add(new PopupLine(PopupLineType.DESCRIPTION, data.Description));
    }

    //무기 공통: 무기 공격력(세대가 있을 때), 열린 등급 추가 수치, 직업
    private static void AddWeaponInfo(List<PopupLine> lines, ItemInstance item, WeaponItemSO weapon, RarityTableSO rarityTable)
    {
        if (item.Generation != null)
        {
            lines.Add(new PopupLine(PopupLineType.INFO, $"무기 공격력 {ItemLevelCurve.GetAttack(item.Generation, item.Level)}"));
        }

        foreach (StatBuff line in ItemStatCalculator.GetUnlockedLines(weapon.RarityLines, item.Rarity, rarityTable))
        {
            lines.Add(new PopupLine(PopupLineType.POSITIVE, $"{GetStatName(line.Stat)} {Signed(line.Percent)}%"));
        }

        lines.Add(new PopupLine(PopupLineType.INFO, $"직업: {GetClassName(weapon)}"));
    }

    //격자의 무기
    private static void AddPlacedWeapon(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, WeaponItemSO weapon,
        RarityTableSO rarityTable)
    {
        AddWeaponInfo(lines, item.Item, weapon, rarityTable);
        WeaponSynergy synergy = snapshot.Synergy.Get(item.InstanceId);
        if (synergy == null) return;

        AddStats(lines, synergy.FinalStats, synergy.BaseStats);
        AddOrientations(lines, weapon, synergy.IsHorizontal, true);

        int effectCount = 0;
        foreach (SynergyEffect effect in synergy.Effects)
        {
            lines.Add(DescribeEffect(effect, snapshot));
            effectCount++;
        }
        if (effectCount == 0) lines.Add(new PopupLine(PopupLineType.NEUTRAL, "적용 중인 효과 없음"));

        lines.Add(new PopupLine(PopupLineType.RESULT, $"부대원 {synergy.Headcount}명 활성화"));
    }

    //대기 슬롯의 무기: 기본 스탯만, 방향은 둘 다 비활성, 부대원 줄 없음
    private static void AddTrayWeapon(List<PopupLine> lines, ItemInstance item, WeaponItemSO weapon, RarityTableSO rarityTable)
    {
        AddWeaponInfo(lines, item, weapon, rarityTable);
        if (weapon.UnitClass == null) return;

        AddStats(lines, ItemStatCalculator.GetWeaponBase(item, rarityTable), null);
        AddOrientations(lines, weapon, false, false);
    }

    //스탯 줄. baseline이 있으면 "최종(기본)"이며 기본보다 오르면 초록, 내리면 빨강
    private static void AddStats(List<PopupLine> lines, UnitStats stats, UnitStats? baseline)
    {
        lines.Add(new PopupLine(PopupLineType.INFO, "스탯"));
        lines.Add(StatLine("공격력", stats.Attack, baseline?.Attack, string.Empty));
        lines.Add(StatLine("공격 속도", stats.AttackSpeed, baseline?.AttackSpeed, string.Empty));
        lines.Add(StatLine("치명타 확률", stats.CritChance, baseline?.CritChance, "%"));
        lines.Add(StatLine("치명타 피해", stats.CritDamage, baseline?.CritDamage, "%"));
        lines.Add(StatLine("사거리", stats.AttackRange, null, string.Empty));
    }

    private static PopupLine StatLine(string name, float value, float? baseline, string unit)
    {
        if (!baseline.HasValue) return new PopupLine(PopupLineType.INFO, $"{name} {Number(value)}{unit}");

        float delta = value - baseline.Value;
        PopupLineType type = Mathf.Abs(delta) < 0.0001f ? PopupLineType.INFO : GetSignType(delta);
        return new PopupLine(type, $"{name} {Number(value)}{unit}({Number(baseline.Value)}{unit})");
    }

    //방향 줄. 배치 중이면 현재 방향만 활성(나머지 회색), 대기 중이면 둘 다 회색. 방향 고정 무기는 세로 한 줄
    private static void AddOrientations(List<PopupLine> lines, WeaponItemSO weapon, bool isHorizontal, bool placed)
    {
        bool verticalActive = placed && !isHorizontal;
        lines.Add(new PopupLine(verticalActive ? PopupLineType.INFO : PopupLineType.NEUTRAL,
            $"세로 - {GetModeName(weapon.VerticalMode, weapon)}"));
        if (weapon.OrientationLocked) return;

        bool horizontalActive = placed && isHorizontal;
        lines.Add(new PopupLine(horizontalActive ? PopupLineType.INFO : PopupLineType.NEUTRAL,
            $"가로 - {GetModeName(weapon.HorizontalMode, weapon)}"));
    }

    //무기에 방향별 방식이 없으면 직업 기본 방식
    private static string GetModeName(AttackModeSO mode, WeaponItemSO weapon)
    {
        if (mode == null && weapon.UnitClass != null) mode = weapon.UnitClass.DefaultAttackMode;
        return mode != null ? mode.DisplayName : "-";
    }

    private static PopupLine DescribeEffect(SynergyEffect effect, LayoutSnapshot snapshot)
    {
        if (effect.EffectType == SynergyEffectType.HEADCOUNT)
        {
            string relicName = GetPlacedName(snapshot.Grid, effect.SourceInstanceId);
            return new PopupLine(GetSignType(effect.Value), $"인원 {Signed(effect.Value)} · 유물 '{relicName}' 표식 ×{effect.Count}");
        }

        string stat = GetStatName(effect.Stat);
        string source = DescribeStatSource(effect, snapshot);
        return new PopupLine(GetSignType(effect.Value), $"{stat} {Signed(effect.Value)}% · {source}");
    }

    private static string DescribeStatSource(SynergyEffect effect, LayoutSnapshot snapshot)
    {
        if (effect.SourceType == SynergySourceType.GLOBAL) return $"빙고 {snapshot.Bingo.Count}줄";

        PlacedItem source = FindItem(snapshot.Grid, effect.SourceInstanceId);
        string name = source != null ? GetName(source.Data) : "?";
        string area = source != null && source.Data is SupportItemSO support && support.Area == SupportAreaType.GLOBAL ? "전체" : "인접";
        return $"'{name}' {area}";
    }

    //격자의 유물
    private static void AddPlacedRelic(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, RelicItemSO relic)
    {
        lines.Add(new PopupLine(PopupLineType.INFO, DescribeMarkers(relic)));

        foreach (RelicMarker marker in relic.Markers)
        {
            Vector2Int cell = item.Position + item.Shape.TransformCell(marker.Offset, item.Rotation);
            PlacedItem target = snapshot.Grid.GetItemAt(cell);
            string value = Signed(marker.Value);
            if (target != null && target.Data is WeaponItemSO)
            {
                lines.Add(new PopupLine(GetSignType(marker.Value), $"표식 {value} → {GetName(target.Data)} 인원 {value}"));
            }
            else
            {
                lines.Add(new PopupLine(PopupLineType.NEUTRAL, $"표식 {value} → 효과 없음"));
            }
        }
    }

    //격자의 지원 아이템
    private static void AddPlacedSupport(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, SupportItemSO support,
        RarityTableSO rarityTable)
    {
        AddSupportInfo(lines, item.Item, support, rarityTable);

        int receivers = 0;
        foreach (WeaponSynergy weapon in snapshot.Synergy.Weapons)
        {
            if (!ReceivesFrom(weapon, item.InstanceId)) continue;

            lines.Add(new PopupLine(PopupLineType.POSITIVE, $"→ {GetName(weapon.Weapon.Data)} 버프 적용"));
            receivers++;
        }
        if (receivers == 0) lines.Add(new PopupLine(PopupLineType.NEUTRAL, "버프를 받는 무기 없음"));
    }

    private static bool ReceivesFrom(WeaponSynergy weapon, int sourceInstanceId)
    {
        foreach (SynergyEffect effect in weapon.Effects)
        {
            if (effect.SourceType == SynergySourceType.SUPPORT && effect.SourceInstanceId == sourceInstanceId) return true;
        }
        return false;
    }

    //범위와 버프(등급 가산 포함)
    private static void AddSupportInfo(List<PopupLine> lines, ItemInstance item, SupportItemSO support, RarityTableSO rarityTable)
    {
        string area = support.Area == SupportAreaType.GLOBAL ? "전체" : "인접";
        List<string> buffs = new();
        foreach (StatBuff buff in ItemStatCalculator.GetSupportBuffs(support, item.Rarity, rarityTable))
        {
            buffs.Add($"{GetStatName(buff.Stat)} {Signed(buff.Percent)}%");
        }
        lines.Add(new PopupLine(PopupLineType.INFO, $"범위: {area} · {string.Join(", ", buffs)}"));
    }

    private static string DescribeMarkers(RelicItemSO relic)
    {
        int plus = 0;
        int minus = 0;
        foreach (RelicMarker marker in relic.Markers)
        {
            if (marker.Value > 0) plus++;
            else if (marker.Value < 0) minus++;
        }
        return $"표식 {relic.Markers.Count}개 (+{plus} / −{minus})";
    }

    private static PopupLineType GetSignType(float value)
    {
        if (value > 0f) return PopupLineType.POSITIVE;
        return value < 0f ? PopupLineType.NEGATIVE : PopupLineType.NEUTRAL;
    }

    private static string Signed(float value)
    {
        string number = Number(Mathf.Abs(value));
        if (value > 0f) return "+" + number;
        return value < 0f ? "-" + number : number;
    }

    private static string Number(float value)
    {
        float rounded = Mathf.Round(value);
        if (Mathf.Abs(value - rounded) < 0.0001f) return ((int)rounded).ToString(CultureInfo.InvariantCulture);
        return value.ToString("0.0#", CultureInfo.InvariantCulture);
    }

    private static string GetName(ItemDataSO data)
    {
        if (data == null) return "?";
        return string.IsNullOrEmpty(data.DisplayName) ? data.Id : data.DisplayName;
    }

    private static string GetPlacedName(GridModel grid, int instanceId)
    {
        PlacedItem item = FindItem(grid, instanceId);
        return item != null ? GetName(item.Data) : "?";
    }

    private static string GetClassName(WeaponItemSO weapon)
    {
        if (weapon.UnitClass != null && !string.IsNullOrEmpty(weapon.UnitClass.ClassName)) return weapon.UnitClass.ClassName;
        return GetName(weapon);
    }

    private static string GetCategoryName(ItemDataSO data)
    {
        switch (data)
        {
            case WeaponItemSO _: return "무기";
            case RelicItemSO _: return "유물";
            default: return "지원";
        }
    }
}
