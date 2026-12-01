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
        float attackSpeed = 1.2f, float attackRange = 6f, float moveSpeed = 2.5f, AttackModeSO defaultMode = null)
    {
        UnitClassSO so = ScriptableObject.CreateInstance<UnitClassSO>();
        SerializedObject obj = new(so);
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
        AttackModeSO horizontal = null, bool orientationLocked = false, float grade = 1f)
    {
        WeaponItemSO so = ScriptableObject.CreateInstance<WeaponItemSO>();
        SerializedObject obj = new(so);
        SetShape(obj, shape);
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
