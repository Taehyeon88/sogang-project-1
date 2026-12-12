using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트 전용 SO 팩토리. setter가 private인 SO를 SerializedObject로 채워 에셋 파일 없이 메모리에서 만든다.
public static class TestSoFactory
{
    public static AttackModeSO AttackMode(string name, AttackModeType type = AttackModeType.SINGLE, float multiplier = 1f,
        int maxTargets = 1, float attackSpeedMultiplier = 1f, bool useProjectile = false, float hitTimeRatio = 0f)
    {
        AttackModeSO so = ScriptableObject.CreateInstance<AttackModeSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = name;
        obj.FindProperty("<Type>k__BackingField").enumValueIndex = (int)type;
        obj.FindProperty("<DamageMultiplier>k__BackingField").floatValue = multiplier;
        obj.FindProperty("<MaxTargets>k__BackingField").intValue = maxTargets;
        obj.FindProperty("<AttackSpeedMultiplier>k__BackingField").floatValue = attackSpeedMultiplier;
        obj.FindProperty("<UseProjectile>k__BackingField").boolValue = useProjectile;
        obj.FindProperty("<HitTimeRatio>k__BackingField").floatValue = hitTimeRatio;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static UnitClassSO UnitClass(float attack = 12f, float maxHP = 80f, float defense = 5f,
        float attackSpeed = 1.2f, float attackRange = 6f, float moveSpeed = 2.5f, AttackModeSO defaultMode = null,
        string className = null, Sprite idleSprite = null, Sprite[] walkFrames = null, Sprite[] attackFrames = null)
    {
        UnitClassSO so = ScriptableObject.CreateInstance<UnitClassSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<Sprite>k__BackingField").objectReferenceValue = idleSprite;
        SetSprites(obj.FindProperty("<WalkFrames>k__BackingField"), walkFrames);
        SetSprites(obj.FindProperty("<AttackFrames>k__BackingField"), attackFrames);
        if (className != null) obj.FindProperty("<ClassName>k__BackingField").stringValue = className;
        obj.FindProperty("<Attack>k__BackingField").floatValue = attack;
        obj.FindProperty("<MaxHP>k__BackingField").floatValue = maxHP;
        obj.FindProperty("<Defense>k__BackingField").floatValue = defense;
        obj.FindProperty("<AttackSpeed>k__BackingField").floatValue = attackSpeed;
        obj.FindProperty("<AttackRange>k__BackingField").floatValue = attackRange;
        obj.FindProperty("<MoveSpeed>k__BackingField").floatValue = moveSpeed;
        obj.FindProperty("<DefaultAttackMode>k__BackingField").objectReferenceValue = defaultMode;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static WeaponItemSO Weapon(IList<Vector2Int> shape, UnitClassSO unit, AttackModeSO vertical = null,
        AttackModeSO horizontal = null, bool orientationLocked = false, string displayName = null, int maxUnits = 4)
    {
        WeaponItemSO so = ScriptableObject.CreateInstance<WeaponItemSO>();
        SerializedObject obj = new(so);
        SetShape(obj, shape);
        if (displayName != null) obj.FindProperty("<DisplayName>k__BackingField").stringValue = displayName;
        obj.FindProperty("<UnitClass>k__BackingField").objectReferenceValue = unit;
        obj.FindProperty("<VerticalMode>k__BackingField").objectReferenceValue = vertical;
        obj.FindProperty("<HorizontalMode>k__BackingField").objectReferenceValue = horizontal;
        obj.FindProperty("<OrientationLocked>k__BackingField").boolValue = orientationLocked;
        obj.FindProperty("<MaxUnits>k__BackingField").intValue = maxUnits;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static RelicItemSO Relic(IList<Vector2Int> shape, params (Vector2Int offset, int value)[] markers)
    {
        RelicItemSO so = ScriptableObject.CreateInstance<RelicItemSO>();
        SerializedObject obj = new(so);
        SetShape(obj, shape);

        SerializedProperty list = obj.FindProperty("<Markers>k__BackingField");
        list.arraySize = markers.Length;
        for (int i = 0; i < markers.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Offset>k__BackingField").vector2IntValue = markers[i].offset;
            element.FindPropertyRelative("<Value>k__BackingField").intValue = markers[i].value;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //유물 등급·조건 설정(F18). 같은 SO를 돌려준다
    //테스트용 스프라이트를 아이콘으로 넣는다
    public static T WithIcon<T>(T item, Sprite icon) where T : ItemDataSO
    {
        SerializedObject obj = new(item);
        obj.FindProperty("<Icon>k__BackingField").objectReferenceValue = icon;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    //아이템 등급별 아이콘 한 항목을 추가한다(F 무기 아트). 같은 SO를 돌려준다
    public static T WithRarityIcon<T>(T item, RarityType rarity, Sprite gridIcon, Sprite slotIcon) where T : ItemDataSO
    {
        SerializedObject obj = new(item);
        FillRarityIcon(obj.FindProperty("<RarityIcons>k__BackingField"), rarity, gridIcon, slotIcon);
        obj.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    //무기에 세대별 외형 한 항목을 추가한다. rarityIcon이 있으면 그 외형의 등급별 아이콘도 넣는다
    public static WeaponItemSO WithVariant(WeaponItemSO weapon, GenerationSO generation, Sprite icon,
        RarityType rarity = RarityType.COMMON, Sprite gridIcon = null, Sprite slotIcon = null, Object skeleton = null)
    {
        SerializedObject obj = new(weapon);
        SerializedProperty list = obj.FindProperty("<Variants>k__BackingField");
        list.arraySize++;
        SerializedProperty element = list.GetArrayElementAtIndex(list.arraySize - 1);
        element.FindPropertyRelative("<Generation>k__BackingField").objectReferenceValue = generation;
        element.FindPropertyRelative("<Icon>k__BackingField").objectReferenceValue = icon;
        element.FindPropertyRelative("<Skeleton>k__BackingField").objectReferenceValue = skeleton;
        if (gridIcon != null || slotIcon != null)
        {
            FillRarityIcon(element.FindPropertyRelative("<RarityIcons>k__BackingField"), rarity, gridIcon, slotIcon);
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return weapon;
    }

    private static void FillRarityIcon(SerializedProperty list, RarityType rarity, Sprite gridIcon, Sprite slotIcon)
    {
        list.arraySize++;
        SerializedProperty element = list.GetArrayElementAtIndex(list.arraySize - 1);
        element.FindPropertyRelative("<Rarity>k__BackingField").intValue = (int)rarity;
        element.FindPropertyRelative("<GridIcon>k__BackingField").objectReferenceValue = gridIcon;
        element.FindPropertyRelative("<SlotIcon>k__BackingField").objectReferenceValue = slotIcon;
    }

    public static Sprite TestSprite(int width = 4, int height = 4)
    {
        Texture2D texture = new(width, height);
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f));
    }

    public static RelicItemSO WithRules(RelicItemSO so, RarityType rarity = RarityType.COMMON, bool rotationLocked = false,
        RelicPlacementType placement = RelicPlacementType.NONE, RelicConditionType condition = RelicConditionType.NONE,
        bool excludeFromBingo = false)
    {
        SerializedObject obj = new(so);
        obj.FindProperty("<Rarity>k__BackingField").intValue = (int)rarity;
        obj.FindProperty("<RotationLocked>k__BackingField").boolValue = rotationLocked;
        obj.FindProperty("<Placement>k__BackingField").intValue = (int)placement;
        obj.FindProperty("<Condition>k__BackingField").intValue = (int)condition;
        obj.FindProperty("<ExcludeFromBingo>k__BackingField").boolValue = excludeFromBingo;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static SupportItemSO Support(IList<Vector2Int> shape, SupportAreaType area, params (StatType stat, float percent)[] buffs)
    {
        SupportItemSO so = ScriptableObject.CreateInstance<SupportItemSO>();
        SerializedObject obj = new(so);
        SetShape(obj, shape);
        obj.FindProperty("<Area>k__BackingField").enumValueIndex = (int)area;

        SerializedProperty list = obj.FindProperty("<Buffs>k__BackingField");
        list.arraySize = buffs.Length;
        for (int i = 0; i < buffs.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Stat>k__BackingField").enumValueIndex = (int)buffs[i].stat;
            element.FindPropertyRelative("<Percent>k__BackingField").floatValue = buffs[i].percent;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static BingoRuleSO BingoRule((int lines, (StatType stat, float percent)[] buffs)[] tiers,
        params (StatType stat, float percent)[] extraLineBuffs)
    {
        BingoRuleSO so = ScriptableObject.CreateInstance<BingoRuleSO>();
        SerializedObject obj = new(so);

        SerializedProperty tierList = obj.FindProperty("<Tiers>k__BackingField");
        tierList.arraySize = tiers.Length;
        for (int i = 0; i < tiers.Length; i++)
        {
            SerializedProperty tier = tierList.GetArrayElementAtIndex(i);
            tier.FindPropertyRelative("<Lines>k__BackingField").intValue = tiers[i].lines;
            SetBuffs(tier.FindPropertyRelative("<Buffs>k__BackingField"), tiers[i].buffs);
        }

        SetBuffs(obj.FindProperty("<ExtraLineBuffs>k__BackingField"), extraLineBuffs);
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static EnemyDataSO EnemyData(string displayName = "허수아비", EnemyTierType tier = EnemyTierType.NORMAL)
    {
        EnemyDataSO so = ScriptableObject.CreateInstance<EnemyDataSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = displayName;
        obj.FindProperty("<Tier>k__BackingField").enumValueIndex = (int)tier;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //드랍 테이블. categoryWeights는 무기·유물·지원, rarityWeights는 일반·희귀·에픽 순. 풀의 모든 항목 가중치는 1
    public static DropTableSO DropTable(float chance, int rolls, float[] categoryWeights, float[] rarityWeights,
        params ItemDataSO[] pool)
    {
        return DropTable(chance, 0f, rolls, categoryWeights, rarityWeights, pool);
    }

    //미드랍 시 확률 증가분(chanceIncrease)까지 정하는 드랍 테이블
    public static DropTableSO DropTable(float chance, float chanceIncrease, int rolls, float[] categoryWeights,
        float[] rarityWeights, params ItemDataSO[] pool)
    {
        DropTableSO so = ScriptableObject.CreateInstance<DropTableSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DropChance>k__BackingField").floatValue = chance;
        obj.FindProperty("<ChanceIncrease>k__BackingField").floatValue = chanceIncrease;
        obj.FindProperty("<Rolls>k__BackingField").intValue = rolls;
        SetFloats(obj.FindProperty("<CategoryWeights>k__BackingField"), categoryWeights);
        SetFloats(obj.FindProperty("<RarityWeights>k__BackingField"), rarityWeights);

        SerializedProperty list = obj.FindProperty("<Pool>k__BackingField");
        list.arraySize = pool.Length;
        for (int i = 0; i < pool.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Item>k__BackingField").objectReferenceValue = pool[i];
            element.FindPropertyRelative("<Weight>k__BackingField").floatValue = 1f;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //무기에 등급 추가 수치 줄을 넣고 그대로 돌려준다(0번 = 희귀, 1번 = 에픽)
    public static WeaponItemSO WithRarityLines(WeaponItemSO weapon, params (StatType stat, float percent)[] lines)
    {
        SerializedObject obj = new(weapon);
        SetBuffs(obj.FindProperty("<RarityLines>k__BackingField"), lines);
        obj.ApplyModifiedPropertiesWithoutUndo();
        return weapon;
    }

    //지원 아이템에 등급 버프 가산 %p를 넣고 그대로 돌려준다(0번 = 희귀, 1번 = 에픽)
    public static SupportItemSO WithBuffBonus(SupportItemSO support, params (StatType stat, float percent)[] bonus)
    {
        SerializedObject obj = new(support);
        SetBuffs(obj.FindProperty("<RarityBuffBonus>k__BackingField"), bonus);
        obj.ApplyModifiedPropertiesWithoutUndo();
        return support;
    }

    //직업에 치명타 기본값을 넣고 그대로 돌려준다
    public static UnitClassSO WithCrit(UnitClassSO unit, float critChance, float critDamage)
    {
        SerializedObject obj = new(unit);
        obj.FindProperty("<CritChance>k__BackingField").floatValue = critChance;
        obj.FindProperty("<CritDamage>k__BackingField").floatValue = critDamage;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return unit;
    }

    public static GenerationSO Generation(int number, int startLevel, int levelCap, float baseAttack,
        float linearCoef, float quadCoef, params int[] expToNext)
    {
        GenerationSO so = ScriptableObject.CreateInstance<GenerationSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<Number>k__BackingField").intValue = number;
        obj.FindProperty("<StartLevel>k__BackingField").intValue = startLevel;
        obj.FindProperty("<LevelCap>k__BackingField").intValue = levelCap;
        obj.FindProperty("<BaseAttack>k__BackingField").floatValue = baseAttack;
        obj.FindProperty("<LinearCoef>k__BackingField").floatValue = linearCoef;
        obj.FindProperty("<QuadCoef>k__BackingField").floatValue = quadCoef;

        SerializedProperty list = obj.FindProperty("<ExpToNext>k__BackingField");
        list.arraySize = expToNext.Length;
        for (int i = 0; i < expToNext.Length; i++) list.GetArrayElementAtIndex(i).intValue = expToNext[i];
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //등급 표. 일반 0줄·흰색·재료 보너스 0·판매가 30·분해 조각 10 / 희귀 1줄·파랑·10·120·30 / 에픽 2줄·빨강·25·400·100
    public static RarityTableSO RarityTable()
    {
        RarityTableSO so = ScriptableObject.CreateInstance<RarityTableSO>();
        SerializedObject obj = new(so);
        SerializedProperty list = obj.FindProperty("<Entries>k__BackingField");
        (RarityType rarity, int lines, Color color, float bonus, int sellPrice, int fragments)[] rows =
        {
            (RarityType.COMMON, 0, Color.white, 0f, 30, 10), (RarityType.RARE, 1, Color.blue, 10f, 120, 30), (RarityType.EPIC, 2, Color.red, 25f, 400, 100)
        };
        list.arraySize = rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Rarity>k__BackingField").enumValueIndex = (int)rows[i].rarity;
            element.FindPropertyRelative("<UnlockedLines>k__BackingField").intValue = rows[i].lines;
            element.FindPropertyRelative("<TileColor>k__BackingField").colorValue = rows[i].color;
            element.FindPropertyRelative("<EnhanceBonus>k__BackingField").floatValue = rows[i].bonus;
            element.FindPropertyRelative("<SellPrice>k__BackingField").intValue = rows[i].sellPrice;
            element.FindPropertyRelative("<DismantleFragments>k__BackingField").intValue = rows[i].fragments;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //강화 규칙(최대 단계, 단계별 기본 성공률 %)
    public static EnhanceRuleSO EnhanceRule(int maxLevel, params float[] successRates)
    {
        EnhanceRuleSO so = ScriptableObject.CreateInstance<EnhanceRuleSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<MaxLevel>k__BackingField").intValue = maxLevel;
        SetFloats(obj.FindProperty("<SuccessRates>k__BackingField"), successRates);
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //세대에 강화 비용·단계당 공격력 %·판매가(일반·희귀·에픽 순 행)를 넣고 그대로 돌려준다
    public static GenerationSO WithEnhance(GenerationSO generation, int[] costs, float attackPercent, params int[][] sellPricesByRarity)
    {
        SerializedObject obj = new(generation);
        SerializedProperty costList = obj.FindProperty("<EnhanceCosts>k__BackingField");
        costList.arraySize = costs.Length;
        for (int i = 0; i < costs.Length; i++) costList.GetArrayElementAtIndex(i).intValue = costs[i];
        obj.FindProperty("<EnhanceAttackPercent>k__BackingField").floatValue = attackPercent;

        RarityType[] rarities = { RarityType.COMMON, RarityType.RARE, RarityType.EPIC };
        SerializedProperty rows = obj.FindProperty("<SellPrices>k__BackingField");
        rows.arraySize = sellPricesByRarity.Length;
        for (int i = 0; i < sellPricesByRarity.Length; i++)
        {
            SerializedProperty row = rows.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("<Rarity>k__BackingField").enumValueIndex = (int)rarities[i];
            SerializedProperty prices = row.FindPropertyRelative("<Prices>k__BackingField");
            prices.arraySize = sellPricesByRarity[i].Length;
            for (int j = 0; j < sellPricesByRarity[i].Length; j++) prices.GetArrayElementAtIndex(j).intValue = sellPricesByRarity[i][j];
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return generation;
    }

    //획득 요청 목록(세대 없음, 등급 지정)
    public static List<ItemSpec> Specs(IEnumerable<ItemDataSO> items, RarityType rarity = RarityType.COMMON)
    {
        List<ItemSpec> result = new();
        foreach (ItemDataSO item in items) result.Add(new ItemSpec(item, null, rarity));
        return result;
    }

    //개체 목록(ID 1부터, null은 빈 칸)
    public static List<ItemInstance> Instances(IEnumerable<ItemDataSO> items)
    {
        List<ItemInstance> result = new();
        int id = 1;
        foreach (ItemDataSO item in items) result.Add(item != null ? new ItemInstance(id++, item) : null);
        return result;
    }

    private static void SetFloats(SerializedProperty list, float[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            list.GetArrayElementAtIndex(i).floatValue = values[i];
        }
    }

    //스테이지. 웨이브는 순서대로
    public static StageSO Stage(int number, int waveGold, int waveExp, DropTableSO dropTable, GenerationSO dropGeneration,
        params WaveSpec[] waves)
    {
        StageSO so = ScriptableObject.CreateInstance<StageSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<Number>k__BackingField").intValue = number;
        obj.FindProperty("<WaveGold>k__BackingField").intValue = waveGold;
        obj.FindProperty("<WaveExp>k__BackingField").intValue = waveExp;
        obj.FindProperty("<DropTable>k__BackingField").objectReferenceValue = dropTable;
        obj.FindProperty("<DropGeneration>k__BackingField").objectReferenceValue = dropGeneration;

        SerializedProperty list = obj.FindProperty("<Waves>k__BackingField");
        list.arraySize = waves.Length;
        for (int i = 0; i < waves.Length; i++)
        {
            SerializedProperty wave = list.GetArrayElementAtIndex(i);
            wave.FindPropertyRelative("<Enemy>k__BackingField").objectReferenceValue = waves[i].Enemy;
            wave.FindPropertyRelative("<Count>k__BackingField").intValue = waves[i].Count;
            wave.FindPropertyRelative("<MaxHP>k__BackingField").floatValue = waves[i].MaxHP;
            wave.FindPropertyRelative("<Defense>k__BackingField").floatValue = waves[i].Defense;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static StartingLayoutSO StartingLayout(params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        StartingLayoutSO so = ScriptableObject.CreateInstance<StartingLayoutSO>();
        SerializedObject obj = new(so);

        SerializedProperty list = obj.FindProperty("<Placements>k__BackingField");
        list.arraySize = placements.Length;
        for (int i = 0; i < placements.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Item>k__BackingField").objectReferenceValue = placements[i].item;
            element.FindPropertyRelative("<Position>k__BackingField").vector2IntValue = placements[i].position;
            element.FindPropertyRelative("<Rotation>k__BackingField").intValue = placements[i].rotation;
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    private static void SetBuffs(SerializedProperty list, (StatType stat, float percent)[] buffs)
    {
        list.arraySize = buffs.Length;
        for (int i = 0; i < buffs.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("<Stat>k__BackingField").enumValueIndex = (int)buffs[i].stat;
            element.FindPropertyRelative("<Percent>k__BackingField").floatValue = buffs[i].percent;
        }
    }

    private static void SetSprites(SerializedProperty list, Sprite[] sprites)
    {
        if (sprites == null) return;

        list.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static void SetShape(SerializedObject obj, IList<Vector2Int> shape)
    {
        SerializedProperty list = obj.FindProperty("<ShapeCells>k__BackingField");
        list.arraySize = shape.Count;
        for (int i = 0; i < shape.Count; i++)
        {
            list.GetArrayElementAtIndex(i).vector2IntValue = shape[i];
        }
    }
}
