using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트 전용 VFX 헬퍼. 메모리에서 VfxClipSO·스프라이트를 만들고 등급 표 행에 빛기둥을 꽂는다.
public static class TestVfx
{
    public static VfxClipSO Clip(List<Object> created, int frameCount, float secondsPerFrame, bool loop)
    {
        VfxClipSO clip = ScriptableObject.CreateInstance<VfxClipSO>();
        created.Add(clip);
        SerializedObject obj = new(clip);
        SerializedProperty frames = obj.FindProperty("<Frames>k__BackingField");
        SerializedProperty seconds = obj.FindProperty("<FrameSeconds>k__BackingField");
        frames.arraySize = frameCount;
        seconds.arraySize = frameCount;
        for (int i = 0; i < frameCount; i++)
        {
            Texture2D texture = new(2, 2);
            created.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            sprite.name = "frame" + i;
            created.Add(sprite);
            frames.GetArrayElementAtIndex(i).objectReferenceValue = sprite;
            seconds.GetArrayElementAtIndex(i).floatValue = secondsPerFrame;
        }
        obj.FindProperty("<Loop>k__BackingField").boolValue = loop;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return clip;
    }

    //메모리에서 VfxCue를 만든다(인스펙터 필드 대신 리플렉션으로 채움)
    public static VfxCue Cue(VfxClipSO clip, float scale = 1f, float duration = 0f, Vector3 offset = default)
    {
        VfxCue cue = new();
        Set(cue, "Clip", clip);
        Set(cue, "Scale", scale);
        Set(cue, "Duration", duration);
        Set(cue, "Offset", offset);
        return cue;
    }

    public static VfxLibrarySO Library(List<Object> created, VfxCue summon, VfxCue death, VfxCue clear, VfxCue fail, VfxCue hit = null, VfxCue critHit = null)
    {
        VfxLibrarySO library = ScriptableObject.CreateInstance<VfxLibrarySO>();
        created.Add(library);
        Set(library, "UnitSummon", summon);
        Set(library, "EnemyDeath", death);
        Set(library, "StageClear", clear);
        Set(library, "StageFail", fail);
        Set(library, "EnemyHit", hit);
        Set(library, "EnemyCritHit", critHit);
        return library;
    }

    //SpriteRenderer·SpriteFrameAnimator·VfxView를 갖춘 이펙트 오브젝트
    public static VfxView View(List<GameObject> created)
    {
        GameObject go = new("vfx");
        created.Add(go);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        SpriteFrameAnimator animator = go.AddComponent<SpriteFrameAnimator>();
        SerializedObject animatorSo = new(animator);
        animatorSo.FindProperty("target").objectReferenceValue = renderer;
        animatorSo.ApplyModifiedPropertiesWithoutUndo();
        VfxView view = go.AddComponent<VfxView>();
        SerializedObject viewSo = new(view);
        viewSo.FindProperty("animator").objectReferenceValue = animator;
        viewSo.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    //이펙트 시간을 흘린다(애니메이터는 자체 Update가 있으므로 테스트에서는 함께 돌린다)
    public static void Tick(VfxView view, float dt)
    {
        view.GetComponent<SpriteFrameAnimator>().Tick(dt);
        view.Tick(dt);
    }

    private static void Set(object target, string property, object value)
    {
        target.GetType().GetField($"<{property}>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(target, value);
    }

    public static void SetDropBeam(RarityTableSO table, RarityType rarity, VfxClipSO beam)
    {
        SerializedObject obj = new(table);
        SerializedProperty list = obj.FindProperty("<Entries>k__BackingField");
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("<Rarity>k__BackingField").enumValueIndex == (int)rarity)
            {
                element.FindPropertyRelative("<DropBeam>k__BackingField").objectReferenceValue = beam;
            }
        }
        obj.ApplyModifiedPropertiesWithoutUndo();
    }
}
