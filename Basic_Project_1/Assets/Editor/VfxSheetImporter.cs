using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

//VFX 시트 임포트 에디터 도구. Assets/Art/VFX의 PNG와 짝 JSON(셀 크기·열 수·피벗·프레임 시간)을 읽어 스프라이트로 자르고, Assets/Datas/VFX에 재생용 VfxClipSO를 만든다. 다시 실행하면 같은 에셋을 갱신한다(GUID 유지).
//메뉴: Tools/VFX 시트 임포트
public static class VfxSheetImporter
{
    private const string SHEET_FOLDER = "Assets/Art/VFX";
    private const string CLIP_FOLDER = "Assets/Datas/VFX";
    //원본 픽셀아트 1px = 0.0125 월드 단위를 4배 업스케일한 시트 기준(0.0125 / 4 = 1/320 → 320px = 1 단위). 프리팹 스케일로 크기를 조정한다
    private const float PIXELS_PER_UNIT = 320f;

    [System.Serializable]
    private class SheetInfo
    {
        public int[] cell;
        public int columns;
        public int[] pivot;
        public bool loop;
        public float[] frame_ms;
    }

    [MenuItem("Tools/VFX 시트 임포트")]
    public static void Import()
    {
        if (!AssetDatabase.IsValidFolder(CLIP_FOLDER)) AssetDatabase.CreateFolder(Path.GetDirectoryName(CLIP_FOLDER).Replace('\\', '/'), Path.GetFileName(CLIP_FOLDER));

        int done = 0;
        foreach (string pngPath in Directory.GetFiles(SHEET_FOLDER, "*.png"))
        {
            string assetPath = pngPath.Replace('\\', '/');
            string jsonPath = Path.ChangeExtension(assetPath, ".json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning($"[VfxSheetImporter] 짝 JSON 없음: {assetPath}");
                continue;
            }

            SheetInfo info = JsonUtility.FromJson<SheetInfo>(File.ReadAllText(jsonPath));
            if (info == null || info.cell == null || info.cell.Length < 2 || info.pivot == null || info.pivot.Length < 2
                || info.frame_ms == null || info.frame_ms.Length == 0 || info.columns <= 0)
            {
                Debug.LogWarning($"[VfxSheetImporter] JSON 형식 오류: {jsonPath}");
                continue;
            }

            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!SliceSheet(assetPath, name, info)) continue;
            BuildClip(assetPath, name, info);
            done++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[VfxSheetImporter] {done}개 시트 임포트 완료");
    }

    private static bool SliceSheet(string assetPath, string name, SheetInfo info)
    {
        if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
        {
            Debug.LogWarning($"[VfxSheetImporter] 임포터를 찾지 못함: {assetPath}");
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        int cellW = info.cell[0];
        int cellH = info.cell[1];
        importer.GetSourceTextureWidthAndHeight(out int _, out int textureHeight);
        Vector2 pivot = new(info.pivot[0] / (float)cellW, 1f - info.pivot[1] / (float)cellH);

        // 같은 이름 프레임은 기존 spriteID를 유지해 다시 실행해도 참조가 끊기지 않게 한다
        SpriteDataProviderFactories factories = new();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        Dictionary<string, GUID> oldIds = new();
        foreach (SpriteRect old in provider.GetSpriteRects()) oldIds[old.name] = old.spriteID;

        List<SpriteRect> rects = new();
        for (int i = 0; i < info.frame_ms.Length; i++)
        {
            int col = i % info.columns;
            int row = i / info.columns;
            string frameName = $"{name}_{i}";
            SpriteRect rect = new()
            {
                name = frameName,
                spriteID = oldIds.TryGetValue(frameName, out GUID id) ? id : GUID.Generate(),
                rect = new Rect(col * cellW, textureHeight - (row + 1) * cellH, cellW, cellH),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
            };
            rects.Add(rect);
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();

        AssetImporter.GetAtPath(assetPath).SaveAndReimport();
        return true;
    }

    private static void BuildClip(string assetPath, string name, SheetInfo info)
    {
        Dictionary<string, Sprite> sprites = new();
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is Sprite sprite) sprites[sprite.name] = sprite;
        }

        Sprite[] frames = new Sprite[info.frame_ms.Length];
        float[] seconds = new float[info.frame_ms.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            sprites.TryGetValue($"{name}_{i}", out frames[i]);
            seconds[i] = info.frame_ms[i] / 1000f;
        }

        string clipPath = $"{CLIP_FOLDER}/{name}.asset";
        VfxClipSO clip = AssetDatabase.LoadAssetAtPath<VfxClipSO>(clipPath);
        if (clip == null)
        {
            clip = ScriptableObject.CreateInstance<VfxClipSO>();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        SerializedObject obj2 = new(clip);
        SerializedProperty framesProp = obj2.FindProperty("<Frames>k__BackingField");
        framesProp.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) framesProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        SerializedProperty secondsProp = obj2.FindProperty("<FrameSeconds>k__BackingField");
        secondsProp.arraySize = seconds.Length;
        for (int i = 0; i < seconds.Length; i++) secondsProp.GetArrayElementAtIndex(i).floatValue = seconds[i];
        obj2.FindProperty("<Loop>k__BackingField").boolValue = info.loop;
        obj2.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }
}
