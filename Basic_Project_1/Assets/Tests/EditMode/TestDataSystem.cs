using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트용 DataSystem 헬퍼. EditMode에서는 Awake가 돌지 않아 Singleton Instance가 비어 있으므로, 공용 SO를 넣은 DataSystem을 만들고 Instance를 직접 지정한다. 인벤토리 시작(초기화 + 시작 배치)은 실제 StartSettingSystem으로 실행한다.
public static class TestDataSystem
{
    //balance를 비우면 기본값 GameBalanceSO를 새로 만든다. TearDown에서 Clear를 호출해 Instance를 비운다
    public static DataSystem Make(List<GameObject> created, GameBalanceSO balance = null, BingoRuleSO bingoRule = null,
        StartingLayoutSO startingLayout = null, RarityTableSO rarityTable = null, EnhanceRuleSO enhanceRule = null)
    {
        GameObject dataObject = new("DataSystemForTest");
        created.Add(dataObject);
        DataSystem data = dataObject.AddComponent<DataSystem>();

        SerializedObject so = new(data);
        so.FindProperty("<Balance>k__BackingField").objectReferenceValue = balance != null ? balance : ScriptableObject.CreateInstance<GameBalanceSO>();
        so.FindProperty("<BingoRule>k__BackingField").objectReferenceValue = bingoRule;
        so.FindProperty("<StartingLayout>k__BackingField").objectReferenceValue = startingLayout;
        so.FindProperty("<RarityTable>k__BackingField").objectReferenceValue = rarityTable;
        so.FindProperty("<EnhanceRule>k__BackingField").objectReferenceValue = enhanceRule;
        so.ApplyModifiedPropertiesWithoutUndo();

        SetInstance(data);
        return data;
    }

    //StartSettingSystem.Apply로 인벤토리를 초기화하고 DataSystem의 시작 배치를 적용한다
    public static void Start(InventorySystem inventory)
    {
        GameObject startObject = new("StartSettingForTest");
        StartSettingSystem start = startObject.AddComponent<StartSettingSystem>();

        SerializedObject so = new(start);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.ApplyModifiedPropertiesWithoutUndo();

        start.Apply();
        Object.DestroyImmediate(startObject);
    }

    public static void Clear()
    {
        SetInstance(null);
    }

    private static void SetInstance(DataSystem data)
    {
        typeof(Singleton<DataSystem>).GetProperty(nameof(Singleton<DataSystem>.Instance)).SetValue(null, data);
    }
}
