using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트 전용 프리팹 헬퍼. 실제 UI 프리팹(Assets/Prefabs/UI)을 인스턴스로 만들어 켜 두고, 토스트 풀(ToastCreator)을 요소 프리팹으로 만들어 준다.
public static class TestPrefabs
{
    public const string TrayPanel = "Assets/Prefabs/UI/TrayPanelUI.prefab";
    public const string SquadPanel = "Assets/Prefabs/UI/SquadPanelUI.prefab";
    public const string ItemMenu = "Assets/Prefabs/UI/ItemMenuUI.prefab";
    public const string EnhanceWindow = "Assets/Prefabs/UI/EnhanceWindowUI.prefab";
    public const string ToastMessage = "Assets/Prefabs/UI/Elements/ToastMessageUI.prefab";

    //프리팹을 인스턴스로 만들고(씬에서 꺼진 채 저장된 창도 켠다) 정리 목록에 넣는다
    public static T Instantiate<T>(string path, List<GameObject> created) where T : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject instance = Object.Instantiate(prefab);
        instance.SetActive(true);
        created.Add(instance);
        return instance.GetComponent<T>();
    }

    //토스트 요소 프리팹과 풀 루트를 연결한 ToastCreator
    public static ToastCreator ToastCreator(List<GameObject> created, out Transform poolRoot)
    {
        GameObject creatorObject = new("ToastCreatorForTest");
        created.Add(creatorObject);
        ToastCreator creator = creatorObject.AddComponent<ToastCreator>();

        GameObject poolObject = new("ToastPoolForTest", typeof(RectTransform));
        created.Add(poolObject);
        poolRoot = poolObject.transform;

        SerializedObject so = new(creator);
        so.FindProperty("toastPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ToastMessageUI>(ToastMessage);
        so.FindProperty("poolRoot").objectReferenceValue = poolRoot;
        so.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    //ToastUI에 ToastCreator를 연결한다
    public static void ConnectToast(ToastUI toast, ToastCreator creator)
    {
        SerializedObject so = new(toast);
        so.FindProperty("toastCreator").objectReferenceValue = creator;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
