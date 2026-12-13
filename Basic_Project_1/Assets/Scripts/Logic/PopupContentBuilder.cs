using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

//아이템 팝업 내용 생성기(순수 함수). 격자의 아이템은 스냅샷(시너지 결과·빙고 포함)으로, 대기 슬롯의 아이템은 개체 정보만으로 줄 목록을 만든다. 숫자는 SynergyResolver 결과를 그대로 쓴다.
//무기 순서(기획 이미지): 제목(이름 Lv | 등급) / 부제(세대 - 종류 | 최대 레벨) / 무기 공격력 / 열린 등급 추가 수치(잠긴 줄은 숨김) / 스탯 최종(기본) / 방향 2줄 / 부대원 수 / 설명. 버프 출처는 보여 주지 않고 수치로만 나타낸다.
public static class PopupContentBuilder
{
    //Publics
    //격자에 놓인 아이템의 팝업. 격자에 없는 ID면 null
    public static PopupContent ForPlaced(LayoutSnapshot snapshot, int instanceId, RarityTableSO rarityTable = null)
    {
        PlacedItem item = FindItem(snapshot.Grid, instanceId);
        if (item == null || item.Item == null) return null;

        List<PopupLine> lines = new();
        PopupMiniGrid miniGrid = null;
        IReadOnlyList<PopupSideNote> sideNotes = null;
        AddHead(lines, item.Item);
        switch (item.Data)
        {
            case WeaponItemSO weapon: sideNotes = AddPlacedWeapon(lines, snapshot, item, weapon, rarityTable); break;
            case RelicItemSO relic: miniGrid = AddPlacedRelic(lines, snapshot, item, relic); break;
            case SupportItemSO support: AddPlacedSupport(lines, item, support, rarityTable); break;
        }
        AddDescription(lines, item.Data);
        return Build(lines, item.Item, rarityTable, miniGrid, sideNotes);
    }

    //대기 슬롯 아이템의 팝업(효과는 아직 없음). null이면 null
    public static PopupContent ForTray(ItemInstance item, RarityTableSO rarityTable = null)
    {
        if (item == null || item.Data == null) return null;

        List<PopupLine> lines = new();
        PopupMiniGrid miniGrid = null;
        IReadOnlyList<PopupSideNote> sideNotes = null;
        AddHead(lines, item);
        switch (item.Data)
        {
            case WeaponItemSO weapon: sideNotes = AddTrayWeapon(lines, item, weapon, rarityTable); break;
            case RelicItemSO relic:
                AddSpacer(lines);
                lines.Add(new PopupLine(PopupLineType.INFO, string.Empty, PopupLineStyle.MINI_GRID));
                AddRelicConditions(lines, relic);
                miniGrid = BuildMiniGrid(new ItemShape(relic.ShapeCells), 0, relic, null);
                break;
            case SupportItemSO support:
                AddSpacer(lines);
                AddSupportInfo(lines, item, support, rarityTable);
                break;
        }
        AddDescription(lines, item.Data);
        return Build(lines, item, rarityTable, miniGrid, sideNotes);
    }

    //빙고 팝업(부대 패널 '빙고 n줄' 호버). 완성 줄 수 머리말 + 지금 적용 중인 빙고 버프 목록, 없으면 '효과 없음'. null이면 null
    public static PopupContent ForBingo(BingoResult bingo)
    {
        if (bingo == null) return null;

        List<PopupLine> lines = new();
        lines.Add(new PopupLine(PopupLineType.HEAD, $"빙고 {bingo.Count}줄", PopupLineStyle.TITLE));
        AddSpacer(lines);
        if (bingo.Buffs == null || bingo.Buffs.Count == 0)
        {
            lines.Add(new PopupLine(PopupLineType.NEUTRAL, "효과 없음"));
        }
        else
        {
            foreach (StatBuff buff in bingo.Buffs)
            {
                lines.Add(new PopupLine(PopupLineType.INFO, $"{GetStatName(buff.Stat)} {Signed(buff.Percent)}%"));
            }
        }
        return new PopupContent(lines);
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
    private static PopupContent Build(List<PopupLine> lines, ItemInstance item, RarityTableSO rarityTable, PopupMiniGrid miniGrid = null,
        IReadOnlyList<PopupSideNote> sideNotes = null)
    {
        return new PopupContent(lines, item.Rarity, RarityLookup.GetColor(rarityTable, item.Rarity, Color.white), miniGrid, sideNotes);
    }

    private static PlacedItem FindItem(GridModel grid, int instanceId)
    {
        foreach (PlacedItem item in grid.Items)
        {
            if (item.InstanceId == instanceId) return item;
        }
        return null;
    }

    //제목(이름 +강화 Lv.N | 등급, 등급은 머리말 색)과 부제(N세대 - 종류 | 최대 레벨 - NLv). 세대가 없으면 레벨·세대·최대 레벨 없이 종류만
    private static void AddHead(List<PopupLine> lines, ItemInstance item)
    {
        string enhance = item.EnhanceLevel > 0 ? $" +{item.EnhanceLevel}" : string.Empty;
        string level = item.Generation != null ? $" Lv.{item.Level}" : string.Empty;
        lines.Add(new PopupLine(PopupLineType.HEAD, $"{GetName(item.Data)}{enhance}{level}", PopupLineStyle.TITLE,
            RarityLookup.GetName(item.Rarity), PopupLineType.HEAD));

        string category = GetCategoryName(item.Data);
        if (item.Generation != null)
        {
            lines.Add(new PopupLine(PopupLineType.NEUTRAL, $"{item.Generation.Number}세대 - {category}", PopupLineStyle.SUBTITLE,
                $"최대 레벨 - {item.Generation.LevelCap}Lv", PopupLineType.NEUTRAL));
        }
        else
        {
            lines.Add(new PopupLine(PopupLineType.NEUTRAL, category, PopupLineStyle.SUBTITLE));
        }
    }

    private static void AddDescription(List<PopupLine> lines, ItemDataSO data)
    {
        if (string.IsNullOrEmpty(data.Description)) return;

        AddSpacer(lines);
        lines.Add(new PopupLine(PopupLineType.DESCRIPTION, data.Description, PopupLineStyle.DESCRIPTION));
    }

    private static void AddSpacer(List<PopupLine> lines)
    {
        lines.Add(new PopupLine(PopupLineType.INFO, string.Empty, PopupLineStyle.SPACER));
    }

    //무기 공통 앞부분: 무기 공격력(세대가 있을 때), 열린 등급 추가 수치
    private static void AddWeaponInfo(List<PopupLine> lines, ItemInstance item, WeaponItemSO weapon, RarityTableSO rarityTable)
    {
        if (item.Generation != null)
        {
            AddSpacer(lines);
            lines.Add(new PopupLine(PopupLineType.INFO, "무기 공격력", PopupLineStyle.BIG_LABEL));
            lines.Add(new PopupLine(PopupLineType.INFO, Mathf.RoundToInt(ItemStatCalculator.GetWeaponAttack(item)).ToString(CultureInfo.InvariantCulture),
                PopupLineStyle.BIG_VALUE));
        }

        List<StatBuff> unlocked = ItemStatCalculator.GetUnlockedLines(weapon.RarityLines, item.Rarity, rarityTable);
        if (unlocked.Count == 0) return;

        AddSpacer(lines);
        foreach (StatBuff line in unlocked)
        {
            lines.Add(new PopupLine(PopupLineType.INFO, $"{GetStatName(line.Stat)} {Signed(line.Percent)}%"));
        }
    }

    //격자의 무기
    //방향 줄을 넣은 경우에만 보조 상자 목록을 돌려준다(시너지가 없으면 null)
    private static IReadOnlyList<PopupSideNote> AddPlacedWeapon(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item,
        WeaponItemSO weapon, RarityTableSO rarityTable)
    {
        AddWeaponInfo(lines, item.Item, weapon, rarityTable);
        WeaponSynergy synergy = snapshot.Synergy.Get(item.InstanceId);
        if (synergy == null) return null;

        AddStats(lines, synergy.FinalStats, synergy.BaseStats);
        AddOrientations(lines, weapon, synergy.IsHorizontal, true);

        AddSpacer(lines);
        PopupLineType countType = synergy.Headcount > 0 ? PopupLineType.POSITIVE : PopupLineType.NEGATIVE;
        lines.Add(new PopupLine(PopupLineType.INFO, "부대원 ", PopupLineStyle.BODY,
            synergy.Headcount.ToString(CultureInfo.InvariantCulture), countType,
            $"(최대 {synergy.MaxHeadcount.ToString(CultureInfo.InvariantCulture)})"));
        return BuildSideNotes(weapon, synergy.IsHorizontal, true);
    }

    //대기 슬롯의 무기: 기본 스탯만, 방향은 둘 다 비활성, 부대원 줄 없음
    private static IReadOnlyList<PopupSideNote> AddTrayWeapon(List<PopupLine> lines, ItemInstance item, WeaponItemSO weapon,
        RarityTableSO rarityTable)
    {
        AddWeaponInfo(lines, item, weapon, rarityTable);
        if (weapon.UnitClass == null) return null;

        AddStats(lines, ItemStatCalculator.GetWeaponBase(item, rarityTable), null);
        AddOrientations(lines, weapon, false, false);
        return BuildSideNotes(weapon, false, false);
    }

    //스탯 구역. baseline이 있으면 값 = 최종(기본보다 오르면 초록, 내리면 빨강)이고 뒤에 (기본)
    private static void AddStats(List<PopupLine> lines, UnitStats stats, UnitStats? baseline)
    {
        AddSpacer(lines);
        lines.Add(new PopupLine(PopupLineType.INFO, "스탯", PopupLineStyle.SECTION));
        lines.Add(StatLine("공격력", stats.Attack, baseline?.Attack));
        lines.Add(StatLine("공격 속도", stats.AttackSpeed, baseline?.AttackSpeed));
        lines.Add(StatLine("치명타 확률", stats.CritChance, baseline?.CritChance));
        lines.Add(StatLine("치명타 피해", stats.CritDamage, baseline?.CritDamage));
        lines.Add(StatLine("사거리", stats.AttackRange, null));
    }

    private static PopupLine StatLine(string name, float value, float? baseline)
    {
        if (!baseline.HasValue) return new PopupLine(PopupLineType.INFO, name, PopupLineStyle.STAT, Number(value));

        float delta = value - baseline.Value;
        PopupLineType type = Mathf.Abs(delta) < 0.0001f ? PopupLineType.INFO : GetSignType(delta);
        return new PopupLine(PopupLineType.INFO, name, PopupLineStyle.STAT, Number(value), type, $"({Number(baseline.Value)})");
    }

    //방향 줄(가로 → 세로). 배치 중이면 현재 방향만 활성(나머지 회색), 대기 중이면 둘 다 회색. 방향 고정 무기는 세로 한 줄
    private static void AddOrientations(List<PopupLine> lines, WeaponItemSO weapon, bool isHorizontal, bool placed)
    {
        AddSpacer(lines);
        GetOrientationActive(weapon, isHorizontal, placed, out bool horizontalActive, out bool verticalActive);
        if (!weapon.OrientationLocked)
        {
            lines.Add(new PopupLine(horizontalActive ? PopupLineType.INFO : PopupLineType.NEUTRAL,
                $"가로 - {GetModeName(weapon.HorizontalMode, weapon)}"));
        }

        lines.Add(new PopupLine(verticalActive ? PopupLineType.INFO : PopupLineType.NEUTRAL,
            $"세로 - {GetModeName(weapon.VerticalMode, weapon)}"));
    }

    //방향 줄과 보조 상자가 같은 활성 규칙을 쓰도록 한 곳에서 계산한다
    private static void GetOrientationActive(WeaponItemSO weapon, bool isHorizontal, bool placed, out bool horizontalActive,
        out bool verticalActive)
    {
        horizontalActive = placed && isHorizontal;
        verticalActive = placed && (!isHorizontal || weapon.OrientationLocked);
    }

    //방향별 공격 방식 보조 상자(가로 → 세로, 방향 고정이면 세로만). 방식을 못 고르면 그 상자는 만들지 않는다
    private static IReadOnlyList<PopupSideNote> BuildSideNotes(WeaponItemSO weapon, bool isHorizontal, bool placed)
    {
        GetOrientationActive(weapon, isHorizontal, placed, out bool horizontalActive, out bool verticalActive);
        List<PopupSideNote> notes = new();
        if (!weapon.OrientationLocked) AddSideNote(notes, "가로", PickMode(weapon.HorizontalMode, weapon), horizontalActive);
        AddSideNote(notes, "세로", PickMode(weapon.VerticalMode, weapon), verticalActive);
        return notes;
    }

    private static void AddSideNote(List<PopupSideNote> notes, string direction, AttackModeSO mode, bool active)
    {
        if (mode == null) return;

        notes.Add(new PopupSideNote($"{direction} · {mode.DisplayName}", AttackModeText.Describe(mode), active));
    }

    //무기에 방향별 방식이 없으면 직업 기본 방식(그래도 없으면 null)
    private static AttackModeSO PickMode(AttackModeSO mode, WeaponItemSO weapon)
    {
        if (mode == null && weapon.UnitClass != null) mode = weapon.UnitClass.DefaultAttackMode;
        return mode;
    }

    private static string GetModeName(AttackModeSO mode, WeaponItemSO weapon)
    {
        mode = PickMode(mode, weapon);
        return mode != null ? mode.DisplayName : "-";
    }

    //격자의 유물. 미니 격자(본체·표식)를 줄 자리와 함께 만들고 돌려준다
    private static PopupMiniGrid AddPlacedRelic(List<PopupLine> lines, LayoutSnapshot snapshot, PlacedItem item, RelicItemSO relic)
    {
        AddSpacer(lines);
        lines.Add(new PopupLine(PopupLineType.INFO, string.Empty, PopupLineStyle.MINI_GRID));
        AddRelicConditions(lines, relic);

        bool active = RelicRules.IsActive(snapshot.Grid, item);
        if (!active) lines.Add(new PopupLine(PopupLineType.NEGATIVE, "발동 조건 불충족"));

        bool[] markerActive = new bool[relic.Markers.Count];
        for (int i = 0; i < markerActive.Length; i++)
        {
            Vector2Int cell = item.Position + item.Shape.TransformCell(relic.Markers[i].Offset, item.Rotation);
            PlacedItem target = snapshot.Grid.GetItemAt(cell);
            markerActive[i] = active && target != null && target.Data is WeaponItemSO;
        }
        return BuildMiniGrid(item.Shape, item.Rotation, relic, markerActive);
    }

    //본체 칸 + 표식 칸을 (0,0)부터 정규화한 미니 격자. markerActive가 null이면 표식 전부 활성. 겹치면 표식이 나중(위)
    private static PopupMiniGrid BuildMiniGrid(ItemShape shape, int rotation, RelicItemSO relic, bool[] markerActive)
    {
        List<Vector2Int> positions = new();
        List<PopupMiniCellType> types = new();
        List<int> values = new();
        List<bool> actives = new();
        foreach (Vector2Int cell in shape.GetCells(rotation))
        {
            positions.Add(cell);
            types.Add(PopupMiniCellType.RELIC);
            values.Add(0);
            actives.Add(true);
        }
        for (int i = 0; i < relic.Markers.Count; i++)
        {
            RelicMarker marker = relic.Markers[i];
            positions.Add(shape.TransformCell(marker.Offset, rotation));
            types.Add(marker.Value < 0 ? PopupMiniCellType.MINUS : PopupMiniCellType.PLUS);
            values.Add(marker.Value);
            actives.Add(markerActive == null || markerActive[i]);
        }

        int minX = int.MaxValue;
        int minY = int.MaxValue;
        int maxX = int.MinValue;
        int maxY = int.MinValue;
        foreach (Vector2Int position in positions)
        {
            minX = Mathf.Min(minX, position.x);
            minY = Mathf.Min(minY, position.y);
            maxX = Mathf.Max(maxX, position.x);
            maxY = Mathf.Max(maxY, position.y);
        }

        List<PopupMiniCell> cells = new();
        for (int i = 0; i < positions.Count; i++)
        {
            cells.Add(new PopupMiniCell(new Vector2Int(positions[i].x - minX, positions[i].y - minY), types[i], values[i], actives[i]));
        }
        return new PopupMiniGrid(maxX - minX + 1, maxY - minY + 1, cells);
    }

    //격자의 지원 아이템
    private static void AddPlacedSupport(List<PopupLine> lines, PlacedItem item, SupportItemSO support,
        RarityTableSO rarityTable)
    {
        AddSpacer(lines);
        AddSupportInfo(lines, item.Item, support, rarityTable);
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

    //유물 제약 조건: 조건마다 한 줄(없으면 생략)
    private static void AddRelicConditions(List<PopupLine> lines, RelicItemSO relic)
    {
        List<string> conditions = new();
        if (relic.RotationLocked) conditions.Add("회전 불가");
        if (relic.Placement == RelicPlacementType.BOTTOM_ROW) conditions.Add("맨 아래 줄에만 배치");
        switch (relic.Condition)
        {
            case RelicConditionType.TOUCH_WALL: conditions.Add("벽에 닿아야 발동"); break;
            case RelicConditionType.AVOID_WALL: conditions.Add("벽에 닿으면 무효"); break;
            case RelicConditionType.ISOLATED: conditions.Add("주변 8칸에 다른 유물이 있으면 무효"); break;
        }
        if (relic.ExcludeFromBingo) conditions.Add("빙고에 포함되지 않음");
        foreach (string condition in conditions)
        {
            lines.Add(new PopupLine(PopupLineType.NEGATIVE, condition, PopupLineStyle.CONDITION));
        }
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
