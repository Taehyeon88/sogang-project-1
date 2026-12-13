using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//테스트 전용 테두리 빛 헬퍼. 실제 UIBorderGlow 셰이더로 머티리얼을 만들고, 꺼진 BorderGlowUI 견본 오브젝트를 만든다.
public static class TestBorderGlow
{
    public const string ShaderPath = "Assets/Art/Shaders/UIBorderGlow.shader";

    public static Material Material(List<Object> created)
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        Material material = new(shader);
        created.Add(material);
        return material;
    }

    //Image(셰이더 머티리얼)+BorderGlowUI가 달린 꺼진 오브젝트. 크기 200×100
    public static BorderGlowUI Template(List<GameObject> createdObjects, List<Object> created)
    {
        GameObject go = new("BorderTemplate", typeof(RectTransform), typeof(Image));
        createdObjects.Add(go);
        go.GetComponent<Image>().material = Material(created);
        ((RectTransform)go.transform).sizeDelta = new Vector2(200f, 100f);
        BorderGlowUI glow = go.AddComponent<BorderGlowUI>();
        go.SetActive(false);
        return glow;
    }
}
