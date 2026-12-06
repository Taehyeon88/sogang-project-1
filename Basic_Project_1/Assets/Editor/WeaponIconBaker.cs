using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//무기 아이콘 굽기 에디터 도구. 아트 원본(Art/weaponPNG/{키}{Normal|Rare|Epic}.png)의 투명 여백을 잘라
//격자용(블록 사각 영역 비율, 칸당 96px)과 한 칸용(256×256 정사각형) PNG를 Baked/Grid·Baked/Slot에 만들고,
//대상 아이템(또는 세대 외형)의 RarityIcons에 등급별로 연결한다. 다시 실행해도 같은 등급 항목을 갱신하므로 중복이 생기지 않는다.
public static class WeaponIconBaker
{
    private const string SOURCE_FOLDER = "Assets/Art/weaponPNG";
    private const string GRID_FOLDER = "Assets/Art/weaponPNG/Baked/Grid";
    private const string SLOT_FOLDER = "Assets/Art/weaponPNG/Baked/Slot";
    private const string GEN2_PATH = "Assets/Datas/Generations/Gen2.asset";
    private const int CELL_PIXELS = 96;           //격자 1칸의 픽셀 수
    private const int SLOT_SIZE = 256;            //한 칸용 캔버스 한 변
    private const float SLOT_MARGIN = 0.08f;      //한 칸용 안쪽 여백 비율
    private const float LONG_RATIO = 0.6f;        //가로/세로 비율이 이 값 미만이거나 역수 초과면 긴 무기로 보고 눕힌다
    private const float SLOT_ROTATE_DEGREES = 45f; //긴 무기를 시계 반대 방향으로 돌리는 각도
    private const float ALPHA_THRESHOLD = 8f / 255f; //이보다 알파가 큰 픽셀만 그림으로 본다

    //키 -> 대상 표. Gen2가 true면 대상 무기의 2세대 외형에 연결하고, Rotate180이 true면 그림을 180° 돌려 굽는다
    private readonly struct Target
    {
        public readonly string Key;
        public readonly string AssetPath;
        public readonly bool Gen2;
        public readonly bool Rotate180;

        public Target(string key, string assetPath, bool gen2, bool rotate180)
        {
            Key = key;
            AssetPath = assetPath;
            Gen2 = gen2;
            Rotate180 = rotate180;
        }
    }

    private static readonly Target[] targets =
    {
        new Target("sword", "Assets/Datas/Items/Weapons/Sword.asset", false, true),
        new Target("sword2", "Assets/Datas/Items/Weapons/Sword.asset", true, true),
        new Target("bow", "Assets/Datas/Items/Weapons/Bow.asset", false, false),
        new Target("spear", "Assets/Datas/Items/Weapons/Spear.asset", false, false),
        new Target("axe", "Assets/Datas/Items/Weapons/DualAxes.asset", false, false),
        new Target("hook", "Assets/Datas/Items/Weapons/Saw.asset", false, false),
        new Target("flag", "Assets/Datas/Items/Supports/SupportBanner.asset", false, false),
    };

    private static readonly (string suffix, RarityType rarity)[] rarities =
    {
        ("Normal", RarityType.COMMON),
        ("Rare", RarityType.RARE),
        ("Epic", RarityType.EPIC),
    };

    //위에서 아래로 저장한 RGBA 픽셀 묶음
    private class Pixels
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Data;

        public Pixels(int width, int height)
        {
            Width = width;
            Height = height;
            Data = new Color[width * height];
        }

        public Color this[int x, int y]
        {
            get => Data[y * Width + x];
            set => Data[y * Width + x] = value;
        }
    }

    //Publics
    [MenuItem("Tools/무기 아이콘 굽기")]
    public static void Bake()
    {
        int bakedCount = 0;
        int linkedCount = 0;
        List<string> linkedTargets = new();

        foreach (Target target in targets)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(target.AssetPath);
            if (item == null)
            {
                Debug.LogError($"[WeaponIconBaker] 대상 아이템을 찾지 못했습니다: {target.AssetPath} (키 {target.Key})");
                continue;
            }
            if (item.ShapeCells.Count == 0)
            {
                Debug.LogError($"[WeaponIconBaker] 대상 아이템의 모양(ShapeCells)이 비어 있습니다: {target.AssetPath}");
                continue;
            }

            GenerationSO gen2 = null;
            if (target.Gen2)
            {
                gen2 = AssetDatabase.LoadAssetAtPath<GenerationSO>(GEN2_PATH);
                if (gen2 == null)
                {
                    Debug.LogError($"[WeaponIconBaker] 2세대 에셋을 찾지 못했습니다: {GEN2_PATH} (키 {target.Key})");
                    continue;
                }
                if (item is not WeaponItemSO)
                {
                    Debug.LogError($"[WeaponIconBaker] 세대 외형은 무기에만 연결할 수 있습니다: {target.AssetPath}");
                    continue;
                }
            }

            (int cellsWide, int cellsHigh) = GetShapeSize(item.ShapeCells);
            int linkedForTarget = 0;
            foreach ((string suffix, RarityType rarity) in rarities)
            {
                string fileName = $"{target.Key}{suffix}.png";
                string sourcePath = $"{SOURCE_FOLDER}/{fileName}";
                if (!File.Exists(sourcePath))
                {
                    Debug.LogError($"[WeaponIconBaker] 원본이 없습니다: {sourcePath}");
                    continue;
                }

                Pixels cropped = Crop(LoadPixels(sourcePath));
                if (cropped == null)
                {
                    Debug.LogError($"[WeaponIconBaker] 원본에 보이는 픽셀이 없습니다: {sourcePath}");
                    continue;
                }
                if (target.Rotate180) cropped = Rotate180(cropped);

                Pixels grid = FitToCanvas(cropped, cellsWide * CELL_PIXELS, cellsHigh * CELL_PIXELS, 0f);
                Pixels slot = FitToCanvas(GetSlotSource(cropped), SLOT_SIZE, SLOT_SIZE, SLOT_MARGIN);

                string gridPath = $"{GRID_FOLDER}/{fileName}";
                string slotPath = $"{SLOT_FOLDER}/{fileName}";
                WritePng(gridPath, grid);
                WritePng(slotPath, slot);
                Sprite gridSprite = ImportAsSprite(gridPath);
                Sprite slotSprite = ImportAsSprite(slotPath);
                bakedCount += 2;

                AssignRarityIcon(item, gen2, rarity, gridSprite, slotSprite);
                linkedForTarget++;
                linkedCount++;
            }

            if (linkedForTarget > 0)
            {
                linkedTargets.Add(target.Gen2 ? $"{item.name}(Gen2 외형)" : item.name);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[WeaponIconBaker] PNG {bakedCount}장(격자용·한 칸용)을 굽고 등급별 아이콘 {linkedCount}개를 연결했습니다. 연결 대상: {string.Join(", ", linkedTargets)}");
    }

    //Privates
    private static Pixels LoadPixels(string path)
    {
        Texture2D texture = new(2, 2, TextureFormat.RGBA32, false);
        texture.LoadImage(File.ReadAllBytes(path));
        Color[] raw = texture.GetPixels();
        int width = texture.width;
        int height = texture.height;
        Object.DestroyImmediate(texture);

        Pixels pixels = new(width, height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[x, y] = raw[(height - 1 - y) * width + x];
            }
        }
        return pixels;
    }

    //알파가 기준을 넘는 픽셀의 사각 영역으로 자른다. 보이는 픽셀이 없으면 null
    private static Pixels Crop(Pixels src)
    {
        int x0 = src.Width, y0 = src.Height, x1 = -1, y1 = -1;
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                if (src[x, y].a <= ALPHA_THRESHOLD) continue;
                x0 = Mathf.Min(x0, x);
                y0 = Mathf.Min(y0, y);
                x1 = Mathf.Max(x1, x);
                y1 = Mathf.Max(y1, y);
            }
        }
        if (x1 < 0) return null;

        Pixels result = new(x1 - x0 + 1, y1 - y0 + 1);
        for (int y = 0; y < result.Height; y++)
        {
            for (int x = 0; x < result.Width; x++)
            {
                result[x, y] = src[x0 + x, y0 + y];
            }
        }
        return result;
    }

    private static Pixels Rotate180(Pixels src)
    {
        Pixels result = new(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                result[x, y] = src[src.Width - 1 - x, src.Height - 1 - y];
            }
        }
        return result;
    }

    //한 칸용 원본: 가로/세로 비율이 긴 무기면 45° 돌린 뒤 다시 자른 그림, 아니면 그대로
    private static Pixels GetSlotSource(Pixels cropped)
    {
        float ratio = (float)cropped.Width / cropped.Height;
        bool isLong = ratio < LONG_RATIO || ratio > 1f / LONG_RATIO;
        if (!isLong) return cropped;

        Pixels rotated = Crop(RotateCounterClockwise(cropped, SLOT_ROTATE_DEGREES));
        return rotated ?? cropped;
    }

    //화면에서 시계 반대 방향으로 degrees만큼 돌린다. 결과 캔버스는 돌린 사각형이 모두 들어가는 크기(이중선형 샘플링)
    private static Pixels RotateCounterClockwise(Pixels src, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        int width = Mathf.CeilToInt(Mathf.Abs(src.Width * cos) + Mathf.Abs(src.Height * sin));
        int height = Mathf.CeilToInt(Mathf.Abs(src.Width * sin) + Mathf.Abs(src.Height * cos));

        Pixels result = new(width, height);
        float destCenterX = width * 0.5f;
        float destCenterY = height * 0.5f;
        float srcCenterX = src.Width * 0.5f;
        float srcCenterY = src.Height * 0.5f;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                //화면 좌표(y 아래쪽)에서 시계 반대 방향 회전의 역변환으로 원본 위치를 구한다
                float dx = x + 0.5f - destCenterX;
                float dy = y + 0.5f - destCenterY;
                float sx = dx * cos - dy * sin + srcCenterX - 0.5f;
                float sy = dx * sin + dy * cos + srcCenterY - 0.5f;
                result[x, y] = SampleOrClear(src, sx, sy);
            }
        }
        return result;
    }

    //그림을 가로세로 같은 배율로 캔버스 안쪽(여백 margin 비율) 안에 최대한 크게 맞추고 가운데 정렬한다. 바깥은 투명
    private static Pixels FitToCanvas(Pixels src, int canvasWidth, int canvasHeight, float margin)
    {
        float availableWidth = canvasWidth * (1f - margin * 2f);
        float availableHeight = canvasHeight * (1f - margin * 2f);
        float scale = Mathf.Min(availableWidth / src.Width, availableHeight / src.Height);
        float drawWidth = src.Width * scale;
        float drawHeight = src.Height * scale;
        float left = (canvasWidth - drawWidth) * 0.5f;
        float top = (canvasHeight - drawHeight) * 0.5f;

        Pixels result = new(canvasWidth, canvasHeight);
        int fromX = Mathf.Max(0, Mathf.FloorToInt(left));
        int toX = Mathf.Min(canvasWidth - 1, Mathf.CeilToInt(left + drawWidth));
        int fromY = Mathf.Max(0, Mathf.FloorToInt(top));
        int toY = Mathf.Min(canvasHeight - 1, Mathf.CeilToInt(top + drawHeight));
        for (int y = fromY; y <= toY; y++)
        {
            for (int x = fromX; x <= toX; x++)
            {
                float sx = (x + 0.5f - left) / scale - 0.5f;
                float sy = (y + 0.5f - top) / scale - 0.5f;
                result[x, y] = SampleOrClear(src, sx, sy);
            }
        }
        return result;
    }

    //그림 영역(픽셀 중심 기준 -0.5 ~ 크기-0.5) 밖이면 투명, 안이면 알파를 곱한 값으로 이중선형 보간
    private static Color SampleOrClear(Pixels src, float x, float y)
    {
        if (x < -0.5f || y < -0.5f || x > src.Width - 0.5f || y > src.Height - 0.5f) return new Color(0, 0, 0, 0);
        return SampleBilinear(src, Mathf.Clamp(x, 0f, src.Width - 1), Mathf.Clamp(y, 0f, src.Height - 1));
    }

    private static Color SampleBilinear(Pixels src, float x, float y)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int x1 = Mathf.Min(x0 + 1, src.Width - 1);
        int y1 = Mathf.Min(y0 + 1, src.Height - 1);
        float tx = x - x0;
        float ty = y - y0;

        Vector4 sum = Premultiply(src[x0, y0]) * (1 - tx) * (1 - ty)
                    + Premultiply(src[x1, y0]) * tx * (1 - ty)
                    + Premultiply(src[x0, y1]) * (1 - tx) * ty
                    + Premultiply(src[x1, y1]) * tx * ty;

        if (sum.w <= 0f) return new Color(0, 0, 0, 0);
        return new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, sum.w);
    }

    private static Vector4 Premultiply(Color c)
    {
        return new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
    }

    //회전 0 모양의 사각 영역 칸 수(가로, 세로)
    private static (int width, int height) GetShapeSize(List<Vector2Int> shapeCells)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in shapeCells)
        {
            minX = Mathf.Min(minX, c.x);
            minY = Mathf.Min(minY, c.y);
            maxX = Mathf.Max(maxX, c.x);
            maxY = Mathf.Max(maxY, c.y);
        }
        return (maxX - minX + 1, maxY - minY + 1);
    }

    private static void WritePng(string path, Pixels pixels)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        Texture2D texture = new(pixels.Width, pixels.Height, TextureFormat.RGBA32, false);
        Color[] flipped = new Color[pixels.Data.Length];
        for (int y = 0; y < pixels.Height; y++)
        {
            System.Array.Copy(pixels.Data, y * pixels.Width, flipped, (pixels.Height - 1 - y) * pixels.Width, pixels.Width);
        }
        texture.SetPixels(flipped);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    //단일 스프라이트(피벗 가운데)로 임포트한다. 덮어쓴 파일은 GUID가 그대로라 SO 참조가 유지된다
    private static Sprite ImportAsSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;

        TextureImporterSettings settings = new();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(0.5f, 0.5f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    //gen2가 있으면 무기의 그 세대 외형(없으면 새로 추가)의 RarityIcons에, 없으면 아이템의 RarityIcons에서 같은 등급 항목을 갱신(없으면 추가)한다
    private static void AssignRarityIcon(ItemDataSO item, GenerationSO gen2, RarityType rarity, Sprite gridIcon, Sprite slotIcon)
    {
        SerializedObject serialized = new(item);
        SerializedProperty list;
        if (gen2 != null)
        {
            list = FindOrAddVariant(serialized.FindProperty("<Variants>k__BackingField"), gen2)
                .FindPropertyRelative("<RarityIcons>k__BackingField");
        }
        else
        {
            list = serialized.FindProperty("<RarityIcons>k__BackingField");
        }

        SerializedProperty entry = null;
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("<Rarity>k__BackingField").intValue == (int)rarity)
            {
                entry = element;
                break;
            }
        }
        if (entry == null)
        {
            list.arraySize++;
            entry = list.GetArrayElementAtIndex(list.arraySize - 1);
        }

        entry.FindPropertyRelative("<Rarity>k__BackingField").intValue = (int)rarity;
        entry.FindPropertyRelative("<GridIcon>k__BackingField").objectReferenceValue = gridIcon;
        entry.FindPropertyRelative("<SlotIcon>k__BackingField").objectReferenceValue = slotIcon;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
    }

    private static SerializedProperty FindOrAddVariant(SerializedProperty variants, GenerationSO generation)
    {
        for (int i = 0; i < variants.arraySize; i++)
        {
            SerializedProperty element = variants.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("<Generation>k__BackingField").objectReferenceValue == generation) return element;
        }

        //배열을 늘리면 마지막 항목이 복사되므로 새 항목은 값을 모두 비운다
        variants.arraySize++;
        SerializedProperty added = variants.GetArrayElementAtIndex(variants.arraySize - 1);
        added.FindPropertyRelative("<Generation>k__BackingField").objectReferenceValue = generation;
        added.FindPropertyRelative("<Icon>k__BackingField").objectReferenceValue = null;
        added.FindPropertyRelative("<RarityIcons>k__BackingField").arraySize = 0;
        return added;
    }
}
