using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트용 View 헬퍼. Assets/Prefabs/Views의 실제 프리팹(파일명 = 타입명)을 불러오거나 씬에 인스턴스화한다.
public static class TestViews
{
    private const string folder = "Assets/Prefabs/Views/";

    public static T Prefab<T>() where T : Component
    {
        T prefab = AssetDatabase.LoadAssetAtPath<T>(folder + typeof(T).Name + ".prefab");
        Assert(prefab != null, $"프리팹 없음: {folder}{typeof(T).Name}.prefab");
        return prefab;
    }

    public static T Make<T>(List<GameObject> created) where T : Component
    {
        T view = Object.Instantiate(Prefab<T>());
        created.Add(view.gameObject);
        return view;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException(message);
    }
}
