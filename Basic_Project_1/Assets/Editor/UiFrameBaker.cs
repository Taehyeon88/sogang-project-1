using System.IO;
using UnityEditor;
using UnityEngine;

//UI 프레임 굽기 에디터 도구. 다크 판타지 UI용 9-slice 스프라이트(패널·슬롯·버튼·툴팁·구분선·비네트)를 코드로 그려 Assets/Art/UI에 저장하고 Sprite로 임포트한다.
//색을 스프라이트에 직접 굽기 때문에 쓸 때 Image.color는 흰색으로 둔다. 다시 실행하면 덮어쓴다(GUID가 그대로라 프리팹 참조 유지)
public static class UiFrameBaker
{
    private const string OUTPUT_FOLDER = "Assets/Art/UI";
    private const float PIXELS_PER_UNIT = 100f;

    //팔레트(확정)
    private static readonly Color PANEL_BACK = Hex(0x050505);
    private static readonly Color IRON_LINE = Hex(0x2A2725);
    private static readonly Color INNER_LINE = Hex(0x1A1816);
    private static readonly Color BRONZE = Hex(0x7A6440, 0.8f);
    private static readonly Color BUTTON_BACK = Hex(0x0A0908);
    private static readonly Color BUTTON_INNER_LINE = Hex(0x161412);
    private static readonly Color PRESSED_BACK = Hex(0x000000);
    private static readonly Color TOOLTIP_BACK = Hex(0x000000);
    private static readonly Color SLOT_BACK = Hex(0x000000);
    private static readonly Color SLOT_LINE = Hex(0x1C1A18);
    private static readonly Color DIVIDER = Hex(0x2E2924);
    private static readonly Color BLOOD_BACK = Hex(0x1A0505);
    private static readonly Color BLOOD_LINE = Hex(0x8A1010);
    private static readonly Color BLACK = Hex(0x000000);

    private const int BRACKET_LENGTH = 14;
    private const int BRACKET_THICKNESS = 2;
    private const float BLOOD_GLOW_ALPHA = 0.4f; //붉은 기운이 테두리 바로 안쪽에서 가지는 진하기
    private const int BLOOD_GLOW_DEPTH = 7;      //붉은 기운이 옅어져 사라지는 픽셀 수
    private const float VIGNETTE_CLEAR_RADIUS = 0.45f; //반지름 비율(변 중앙 = 1). 이 안쪽은 알파 0
    private const float VIGNETTE_MID_RADIUS = 0.8f;
    private const float VIGNETTE_MID_ALPHA = 0.55f;
    private const float VIGNETTE_CORNER_ALPHA = 0.85f; //모서리(반지름 비율 √2)의 알파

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
    }

    //Publics
    [MenuItem("Tools/UI 프레임 굽기")]
    public static void Bake()
    {
        Directory.CreateDirectory(OUTPUT_FOLDER);

        //(파일 이름, 픽셀, 9-slice 보더 left·bottom·right·top, 필터)
        (string name, Pixels pixels, Vector4 border, FilterMode filter)[] sprites =
        {
            ("UiPanel", BakePanel(64), new Vector4(16, 16, 16, 16), FilterMode.Point),
            ("UiSlot", BakeSlot(32), new Vector4(4, 4, 4, 4), FilterMode.Point),
            ("UiButton", BakeButton(32, BUTTON_BACK), new Vector4(6, 6, 6, 6), FilterMode.Point),
            ("UiButtonPressed", BakeButton(32, PRESSED_BACK), new Vector4(6, 6, 6, 6), FilterMode.Point),
            ("UiButtonBlood", BakeBlood(32), new Vector4(8, 8, 8, 8), FilterMode.Point),
            ("UiTooltip", BakeTooltip(32), new Vector4(4, 4, 4, 4), FilterMode.Point),
            ("UiDivider", BakeDivider(128, 2), new Vector4(32, 0, 32, 0), FilterMode.Point),
            ("UiVignette", BakeVignette(256), Vector4.zero, FilterMode.Bilinear),
        };

        foreach (var sprite in sprites)
        {
            WritePng($"{OUTPUT_FOLDER}/{sprite.name}.png", sprite.pixels);
        }
        AssetDatabase.Refresh();

        foreach (var sprite in sprites)
        {
            ImportAsSprite($"{OUTPUT_FOLDER}/{sprite.name}.png", sprite.border, sprite.filter);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[UiFrameBaker] UI 프레임 스프라이트 {sprites.Length}개를 {OUTPUT_FOLDER}에 굽고 임포트했습니다.");
    }

    //Privates
    private static Color Hex(int rgb, float alpha = 1f)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }

    //바깥 1px 철색선 → 3px 검정 → 1px 보조선 → 바탕, 네 모서리에 청동 꺾쇠
    private static Pixels BakePanel(int size)
    {
        Pixels p = NewFilled(size, size, PANEL_BACK);
        DrawRing(p, 0, 1, IRON_LINE);
        DrawRing(p, 1, 3, BLACK);
        DrawRing(p, 4, 1, INNER_LINE);

        int l = BRACKET_LENGTH, t = BRACKET_THICKNESS;
        FillRect(p, 0, 0, l, t, BRONZE);
        FillRect(p, 0, 0, t, l, BRONZE);
        FillRect(p, size - l, 0, l, t, BRONZE);
        FillRect(p, size - t, 0, t, l, BRONZE);
        FillRect(p, 0, size - t, l, t, BRONZE);
        FillRect(p, 0, size - l, t, l, BRONZE);
        FillRect(p, size - l, size - t, l, t, BRONZE);
        FillRect(p, size - t, size - l, t, l, BRONZE);
        return p;
    }

    private static Pixels BakeSlot(int size)
    {
        Pixels p = NewFilled(size, size, SLOT_BACK);
        DrawRing(p, 0, 1, SLOT_LINE);
        DrawRing(p, 1, 1, BLACK);
        return p;
    }

    //1px 철색선 → 2px 검정 → 1px 안쪽선 → 바탕(눌림은 바탕만 다름)
    private static Pixels BakeButton(int size, Color back)
    {
        Pixels p = NewFilled(size, size, back);
        DrawRing(p, 0, 1, IRON_LINE);
        DrawRing(p, 1, 2, BLACK);
        DrawRing(p, 3, 1, BUTTON_INNER_LINE);
        return p;
    }

    //1px 붉은 테두리, 안쪽으로 갈수록 옅어지는 붉은 기운
    private static Pixels BakeBlood(int size)
    {
        Pixels p = NewFilled(size, size, BLOOD_BACK);
        for (int depth = 1; depth <= BLOOD_GLOW_DEPTH; depth++)
        {
            Color glow = BLOOD_LINE;
            glow.a = BLOOD_GLOW_ALPHA * (1f - (depth - 1f) / BLOOD_GLOW_DEPTH);
            DrawRing(p, depth, 1, glow);
        }
        DrawRing(p, 0, 1, BLOOD_LINE);
        return p;
    }

    private static Pixels BakeTooltip(int size)
    {
        Pixels p = NewFilled(size, size, TOOLTIP_BACK);
        DrawRing(p, 0, 1, IRON_LINE);
        return p;
    }

    //가운데 구분선 색, 양 끝으로 갈수록 투명
    private static Pixels BakeDivider(int width, int height)
    {
        Pixels p = new(width, height);
        float fade = 32f;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color c = DIVIDER;
                c.a = Mathf.Clamp01((Mathf.Min(x, width - 1 - x) + 0.5f) / fade);
                p.Data[y * width + x] = c;
            }
        }
        return p;
    }

    //중앙 투명 → 가장자리 검정. 반지름 비율(변 중앙 = 1)에 따라 알파를 구간별로 이어 준다
    private static Pixels BakeVignette(int size)
    {
        Pixels p = new(size, size);
        float half = size / 2f;
        float cornerRadius = Mathf.Sqrt(2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                float alpha = r <= VIGNETTE_MID_RADIUS
                    ? Mathf.Lerp(0f, VIGNETTE_MID_ALPHA, Mathf.InverseLerp(VIGNETTE_CLEAR_RADIUS, VIGNETTE_MID_RADIUS, r))
                    : Mathf.Lerp(VIGNETTE_MID_ALPHA, VIGNETTE_CORNER_ALPHA, Mathf.InverseLerp(VIGNETTE_MID_RADIUS, cornerRadius, r));
                p.Data[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }
        return p;
    }

    private static Pixels NewFilled(int width, int height, Color color)
    {
        Pixels p = new(width, height);
        System.Array.Fill(p.Data, color);
        return p;
    }

    //가장자리에서 inset만큼 떨어진 곳부터 thickness 두께의 테두리 고리를 그린다(알파 블렌딩)
    private static void DrawRing(Pixels p, int inset, int thickness, Color color)
    {
        for (int y = 0; y < p.Height; y++)
        {
            for (int x = 0; x < p.Width; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, p.Width - 1 - x), Mathf.Min(y, p.Height - 1 - y));
                if (edge >= inset && edge < inset + thickness) Blend(p, x, y, color);
            }
        }
    }

    private static void FillRect(Pixels p, int left, int top, int width, int height, Color color)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++) Blend(p, x, y, color);
        }
    }

    private static void Blend(Pixels p, int x, int y, Color src)
    {
        int index = y * p.Width + x;
        Color dst = p.Data[index];
        Color result = Color.Lerp(dst, src, src.a);
        result.a = Mathf.Max(dst.a, src.a);
        p.Data[index] = result;
    }

    private static void WritePng(string path, Pixels pixels)
    {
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

    //Sprite(Single) + 9-slice 보더, PPU 100, 밉맵·압축 없음, Clamp
    private static void ImportAsSprite(string path, Vector4 border, FilterMode filter)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
        importer.spriteBorder = border;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = filter;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
    }
}
