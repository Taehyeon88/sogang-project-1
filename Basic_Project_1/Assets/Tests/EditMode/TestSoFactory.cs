using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트 전용 SO 팩토리. setter가 private인 SO를 SerializedObject로 채워 에셋 파일 없이 메모리에서 만든다.
public static class TestSoFactory
{
    public static AttackModeSO AttackMode(string name, AttackModeType type = AttackModeType.SINGLE, float multiplier = 1f)
    {
        AttackModeSO so = ScriptableObject.CreateInstance<AttackModeSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = name;
        obj.FindProperty("<Type>k__BackingField").enumValueIndex = (int)type;
        obj.FindProperty("<DamageMultiplier>k__BackingField").floatValue = multiplier;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static UnitClassSO UnitClass(float attack = 12f, float maxHP = 80f, float defense = 5f,
        float attackSpeed = 1.2f, float attackRange = 6f, float moveSpeed = 2.5f, AttackModeSO defaultMode = null,
        string className = null)
    {
        UnitClassSO so = ScriptableObject.CreateInstance<UnitClassSO>();
        SerializedObject obj = new(so);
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
        AttackModeSO horizontal = null, bool orientationLocked = false, float grade = 1f,
        string displayName = null, Color? tint = null, RarityType rarity = RarityType.COMMON)
    {
        WeaponItemSO so = ScriptableObject.CreateInstance<WeaponItemSO>();
        SerializedObject obj = new(so);
        SetShape(obj, shape);
        obj.FindProperty("<Rarity>k__BackingField").enumValueIndex = (int)rarity;
        if (displayName != null) obj.FindProperty("<DisplayName>k__BackingField").stringValue = displayName;
        if (tint.HasValue) obj.FindProperty("<TintColor>k__BackingField").colorValue = tint.Value;
        obj.FindProperty("<UnitClass>k__BackingField").objectReferenceValue = unit;
        obj.FindProperty("<VerticalMode>k__BackingField").objectReferenceValue = vertical;
        obj.FindProperty("<HorizontalMode>k__BackingField").objectReferenceValue = horizontal;
        obj.FindProperty("<OrientationLocked>k__BackingField").boolValue = orientationLocked;
        obj.FindProperty("<GradeMultiplier>k__BackingField").floatValue = grade;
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

    public static EnemyDataSO EnemyData(string displayName = "허수아비", float maxHP = 20f, float defense = 8f,
        DropTableSO dropTable = null, EnemyTierType tier = EnemyTierType.NORMAL)
    {
        EnemyDataSO so = ScriptableObject.CreateInstance<EnemyDataSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = displayName;
        obj.FindProperty("<MaxHP>k__BackingField").floatValue = maxHP;
        obj.FindProperty("<Defense>k__BackingField").floatValue = defense;
        obj.FindProperty("<DropTable>k__BackingField").objectReferenceValue = dropTable;
        obj.FindProperty("<Tier>k__BackingField").enumValueIndex = (int)tier;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    //드랍 테이블. categoryWeights는 무기·유물·지원, rarityWeights는 일반·고급·희귀·전설 순. 풀의 모든 항목 가중치는 1
    public static DropTableSO DropTable(float chance, int rolls, float[] categoryWeights, float[] rarityWeights,
        params ItemDataSO[] pool)
    {
        DropTableSO so = ScriptableObject.CreateInstance<DropTableSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<DropChance>k__BackingField").floatValue = chance;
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

    //이미 만든 아이템 SO의 희귀도를 지정하고 그대로 돌려준다(유물·지원 팩토리에는 희귀도 인자가 없어서 쓴다)
    public static T WithRarity<T>(T item, RarityType rarity) where T : ItemDataSO
    {
        SerializedObject obj = new(item);
        obj.FindProperty("<Rarity>k__BackingField").enumValueIndex = (int)rarity;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    private static void SetFloats(SerializedProperty list, float[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            list.GetArrayElementAtIndex(i).floatValue = values[i];
        }
    }

    public static WaveDataSO WaveData(float spawnSpacing, params EnemyDataSO[] enemies)
    {
        WaveDataSO so = ScriptableObject.CreateInstance<WaveDataSO>();
        SerializedObject obj = new(so);
        obj.FindProperty("<SpawnSpacing>k__BackingField").floatValue = spawnSpacing;

        SerializedProperty list = obj.FindProperty("<Enemies>k__BackingField");
        list.arraySize = enemies.Length;
        for (int i = 0; i < enemies.Length; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    public static StartingLayoutSO StartingLayout(IList<Vector2Int> lockedCells,
        params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        StartingLayoutSO so = ScriptableObject.CreateInstance<StartingLayoutSO>();
        SerializedObject obj = new(so);

        SerializedProperty locked = obj.FindProperty("<LockedCells>k__BackingField");
        locked.arraySize = lockedCells.Count;
        for (int i = 0; i < lockedCells.Count; i++)
        {
            locked.GetArrayElementAtIndex(i).vector2IntValue = lockedCells[i];
        }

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
