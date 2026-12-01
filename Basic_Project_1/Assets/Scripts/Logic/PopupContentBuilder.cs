using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

//아이템 팝업 내용 생성기(순수 함수). 격자의 아이템은 스냅샷(시너지 결과·빙고 포함)으로, 대기 슬롯의 아이템은 데이터만으로 줄 목록을 만든다. 숫자는 SynergyResolver 결과를 그대로 쓴다.
public static class PopupContentBuilder
{
    //Publics
    //격자에 놓인 아이템의 팝업. 격자에 없는 ID면 null
    public static PopupContent ForPlaced(LayoutSnapshot snapshot, int instanceId)
    {
        PlacedItem item = FindItem(snapshot.Grid, instanceId);
        if (item == null || item.Data == null) return null;

        List<PopupLine> lines = new();
        AddHead(lines, item.Data);
        switch (item.Data)
        {
            case WeaponItemSO weapon: AddPlacedWeapon(lines, snapshot, item, weapon); break;
            case RelicItemSO relic: AddPlacedRelic(lines, snapshot, item, relic); break;
            case SupportItemSO support: AddPlacedSupport(lines, snapshot, item, support); break;
        }
        AddDescription(lines, item.Data);
        return new PopupContent(lines, item.Data.Rarity);
    }

    //대기 슬롯 아이템의 팝업(효과는 아직 없음). null이면 null
    public static PopupContent ForTray(ItemDataSO item)
    {
        if (item == null) return null;

        List<PopupLine> lines = new();
        AddHead(lines, item);
        switch (item)
        {
            case WeaponItemSO weapon: AddTrayWeapon(lines, weapon); break;
            case RelicItemSO relic: lines.Add(new PopupLine(PopupLineType.INFO, DescribeMarkers(relic))); break;
            case SupportItemSO support: AddSupportInfo(lines, support); break;
        }
        lines.Add(new PopupLine(PopupLineType.NEUTRAL, "대기 중 — 격자에 놓으면 효과가 계산됩니다"));
        AddDescription(lines, item);
        return new PopupContent(lines, item.Rarity);
    }

    public static string GetRarityName(RarityType rarity)
    {
        switch (rarity)
        {
            case RarityType.COMMON: return "일반";
            case RarityType.UNCOMMON: return "고급";
            case RarityType.RARE: return "희귀";
            default: return "전설";
        }
    }

    public static string GetStatName(StatType stat)
    {
        switch (stat)
        {
            case StatType.ATTACK: return "공격력";
            case StatType.MAX_HP: return "체력";
            case StatType.DEFENSE: return "방어력";
            default: return "공격 속도";
        }
    }

    //Privates
    private static PlacedItem FindItem(GridModel grid, int instanceId)
    {
        foreach (PlacedItem item in grid.Items)
        {
            if (item.InstanceId == instanceId) return item;
        }
        return null;
    }

    private static void AddHead(List<PopupLine> lines, ItemDataSO data)
    {
        lines.Add(new PopupLine(PopupLineType.HEAD, $"{GetName(data)} · {GetRarityName(data.Rarity)} · {GetCategoryName(data)}"));
    }

    private static void AddDescription(List<PopupLine> lines, ItemDataSO data)
    {
        if (!string.IsNullOrEmpty(data.Description)) lines.Add(new PopupLine(PopupLineType.DESCRIPTION, data.Description));
    }

    //격자의 무기
    private static void AddPlacedWeapon(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, WeaponItemSO weapon)
    {
        WeaponSynergy synergy = snapshot.Synergy.Get(item.InstanceId);
        lines.Add(new PopupLine(PopupLineType.INFO, $"직업: {GetClassName(weapon)}"));
        if (synergy == null) return;

        string orientation = synergy.IsHorizontal ? "가로" : "세로";
        string mode = synergy.AttackMode != null ? synergy.AttackMode.DisplayName : "-";
        lines.Add(new PopupLine(PopupLineType.INFO, $"방향: {orientation} · 공격 방식: {mode}"));
        lines.Add(new PopupLine(PopupLineType.INFO, $"기본 스탯: {DescribeStats(synergy.BaseStats, null)}"));

        int effectCount = 0;
        foreach (SynergyEffect effect in synergy.Effects)
        {
            lines.Add(DescribeEffect(effect, snapshot));
            effectCount++;
        }
        if (effectCount == 0) lines.Add(new PopupLine(PopupLineType.NEUTRAL, "적용 중인 효과 없음"));

        lines.Add(new PopupLine(PopupLineType.RESULT, $"인원 ×{synergy.Headcount}"));
        lines.Add(new PopupLine(PopupLineType.RESULT, $"최종 스탯: {DescribeStats(synergy.FinalStats, synergy.BaseStats)}"));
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
    private static void AddPlacedSupport(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, SupportItemSO support)
    {
        AddSupportInfo(lines, support);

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

    private static void AddSupportInfo(List<PopupLine> lines, SupportItemSO support)
    {
        string area = support.Area == SupportAreaType.GLOBAL ? "전체" : "인접";
        List<string> buffs = new();
        foreach (StatBuff buff in support.Buffs) buffs.Add($"{GetStatName(buff.Stat)} {Signed(buff.Percent)}%");
        lines.Add(new PopupLine(PopupLineType.INFO, $"범위: {area} · {string.Join(", ", buffs)}"));
    }

    //대기 슬롯의 무기: 직업과 기본 스탯(직업 스탯 × 등급 배율)
    private static void AddTrayWeapon(List<PopupLine> lines, WeaponItemSO weapon)
    {
        lines.Add(new PopupLine(PopupLineType.INFO, $"직업: {GetClassName(weapon)}"));
        if (weapon.UnitClass == null) return;

        UnitClassSO unit = weapon.UnitClass;
        UnitStats stats = new UnitStats(unit.Attack, unit.MaxHP, unit.Defense, unit.AttackSpeed, unit.AttackRange, unit.MoveSpeed)
            .Scaled(weapon.GradeMultiplier);
        lines.Add(new PopupLine(PopupLineType.INFO, $"기본 스탯: {DescribeStats(stats, null)}"));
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

    //스탯 한 줄. baseline이 있으면 기본 대비 증감을 괄호로 붙인다
    private static string DescribeStats(UnitStats stats, UnitStats? baseline)
    {
        string attack = Stat("공격력", stats.Attack, baseline?.Attack);
        string hp = Stat("체력", stats.MaxHP, baseline?.MaxHP);
        string defense = Stat("방어력", stats.Defense, baseline?.Defense);
        string speed = Stat("공격 속도", stats.AttackSpeed, baseline?.AttackSpeed);
        string range = Stat("사거리", stats.AttackRange, baseline?.AttackRange);
        return $"{attack} · {hp} · {defense} · {speed} · {range}";
    }

    private static string Stat(string name, float value, float? baseline)
    {
        float delta = baseline.HasValue ? value - baseline.Value : 0f;
        if (Mathf.Abs(delta) < 0.0001f) return $"{name} {Number(value)}";
        return $"{name} {Number(value)} ({Signed(delta)})";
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
