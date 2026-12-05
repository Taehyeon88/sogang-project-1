using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//유물 석판 굽기 에디터 도구. 아트 원본 시트(유물타일.png)를 48px 쿼터 타일로 자르고,
//서로 다른 모양(ShapeCells)마다 인벤토리 1칸 = 쿼터 2×2로 조립한 석판 PNG를 하나씩 만들고,
//유물마다 그 석판 위에 룬(RelicItemSO.Runes)을 얹은 아이콘 PNG를 만들어 RelicItemSO.Icon에 연결한다(룬이 없으면 석판을 그대로 쓴다).
public static class RelicTileBaker
{
    //원본 시트 배치: 95px 조각 8개가 가로 한 줄(조각 0 단독, 1 채움, 2 오른쪽 위 모서리, 3 모서리+왼쪽 아래 안쪽 꺾임,
    //4 오른쪽 끝, 5 세로 중간, 6 왼쪽 변, 7 윗변+아래 양쪽 안쪽 꺾임). 좌표는 이미지 왼쪽 위 기준
    private const string SHEET_PATH = "Assets/Art/Relics/유물타일.png";
    private const string OUTPUT_FOLDER = "Assets/Art/Relics";
    private const string ICON_FOLDER = "Assets/Art/Relics/Icons";
    private const int SHEET_X = 3;
    private const int SHEET_Y = 23;
    private const int PIECE_SIZE = 95;
    private const int PIECE_INSET = 1;      //열린 변의 1px 안티앨리어싱 줄 제외
    private const int QUARTER = 48;          //인벤토리 1칸 = 96px = 쿼터 2×2
    private const float BACKGROUND_LUMA = 245f;
    private const float EDGE_LUMA = 150f;    //바깥과 이어진 이보다 밝은 픽셀은 배경(부드러운 가장자리는 반투명)
    private const float PIXELS_PER_UNIT = 100f;
    private const float RUNE_GLYPH_PIXELS = 480f; //룬 스프라이트(384×576)에서 글자 높이(획 데이터 100단위)의 픽셀 수. 글자 중심 = 스프라이트 중심
    private const int RUNE_BORDER_INSET = 30;     //석판 바깥 변에서 룬을 띄우는 픽셀(테두리 밝은 선 안쪽 끝 ≈ 26px)
    private const int RUNE_SHARED_INSET = 6;      //이웃 칸과 이어진 변에서 룬을 띄우는 픽셀
    private const float RUNE_VISIBLE_ALPHA = 0.25f; //룬 크기·정렬에 쓰는 보이는 영역(빛 번짐 포함)의 알파 기준
    private const float RUNE_LINE_LUMA = 90f;      //석판에서 이보다 밝으면 외곽선(룬이 닿으면 안 됨). 안쪽 바탕은 ≈ 25
    private const float RUNE_OPAQUE_ALPHA = 0.95f; //석판에서 이보다 투명하면 바깥(룬이 닿으면 안 됨)
    private const int RUNE_CLEAR_GAP = 2;          //외곽선과 룬 사이에 비워 둘 픽셀
    private const int RUNE_MAX_SHIFT = 18;         //외곽선을 피하려고 룬을 옮겨 볼 최대 픽셀(가로·세로 각각)
    private const int RUNE_SHIFT_STEP = 2;
    private const float RUNE_SHRINK_STEP = 0.97f;  //어디로 옮겨도 닿으면 이 비율로 줄여 다시 찾는다
    private const float RUNE_MIN_SHRINK = 0.3f;    //처음 크기의 이 비율까지만 줄인다

    private enum QuarterCornerType { TOP_LEFT, TOP_RIGHT, BOTTOM_LEFT, BOTTOM_RIGHT }
    private enum QuarterShapeType { OUTER, HORIZONTAL, VERTICAL, INNER, FILL }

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
    [MenuItem("Tools/유물 석판 굽기")]
    public static void Bake()
    {
        if (!File.Exists(SHEET_PATH))
        {
            Debug.LogError($"[RelicTileBaker] 원본 시트가 없습니다: {SHEET_PATH}");
            return;
        }

        Pixels sheet = LoadSheet(SHEET_PATH);
        Dictionary<(QuarterCornerType, QuarterShapeType), Pixels> tiles = BuildQuarterTiles(sheet);

        //같은 모양(회전 0 기준 칸 집합)의 유물은 석판 하나를 함께 쓰고, 룬을 얹은 아이콘으로 서로 구분한다
        Dictionary<string, (Pixels pixels, Sprite sprite)> stones = new();
        Dictionary<Sprite, Pixels> runeCache = new();
        int iconCount = 0;
        int relicCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:RelicItemSO"))
        {
            RelicItemSO relic = AssetDatabase.LoadAssetAtPath<RelicItemSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (relic == null || relic.ShapeCells.Count == 0) continue;

            string shapeName = GetShapeName(relic.ShapeCells);
            if (!stones.TryGetValue(shapeName, out var stone))
            {
                string path = $"{OUTPUT_FOLDER}/{shapeName}.png";
                Pixels pixels = BakeShape(relic.ShapeCells, tiles);
                WritePng(path, pixels);
                ImportAsSprite(path);
                stone = (pixels, AssetDatabase.LoadAssetAtPath<Sprite>(path));
                stones[shapeName] = stone;
            }

            Sprite icon = stone.sprite;
            if (HasRunes(relic))
            {
                string iconPath = $"{ICON_FOLDER}/{relic.name}.png";
                WritePng(iconPath, ComposeRunes(stone.pixels, relic.ShapeCells, relic.Runes, runeCache));
                ImportAsSprite(iconPath);
                icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                iconCount++;
            }

            AssignIcon(relic, icon);
            relicCount++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[RelicTileBaker] 석판 {stones.Count}종, 룬 아이콘 {iconCount}개를 굽고 유물 {relicCount}개에 연결했습니다.");
    }

    //Privates
    private static Pixels LoadSheet(string path)
    {
        Pixels sheet = LoadPixels(path);
        RemoveBackground(sheet);
        return sheet;
    }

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

    //왼쪽 위 구석에서 밝은 픽셀을 따라 번져, 바깥과 이어진 배경만 투명하게 한다(안쪽 홈은 바깥과 이어져 있어 함께 빠진다)
    private static void RemoveBackground(Pixels sheet)
    {
        bool[] outside = new bool[sheet.Data.Length];
        Queue<Vector2Int> queue = new();
        outside[0] = true;
        queue.Enqueue(Vector2Int.zero);

        while (queue.Count > 0)
        {
            Vector2Int p = queue.Dequeue();
            foreach (Vector2Int step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
            {
                Vector2Int n = p + step;
                if (n.x < 0 || n.x >= sheet.Width || n.y < 0 || n.y >= sheet.Height) continue;

                int index = n.y * sheet.Width + n.x;
                if (outside[index] || Luma(sheet.Data[index]) <= EDGE_LUMA) continue;

                outside[index] = true;
                queue.Enqueue(n);
            }
        }

        for (int i = 0; i < sheet.Data.Length; i++)
        {
            if (!outside[i]) continue;

            Color c = sheet.Data[i];
            c.a = Mathf.Clamp01((BACKGROUND_LUMA - Luma(c)) / (BACKGROUND_LUMA - EDGE_LUMA));
            sheet.Data[i] = c;
        }
    }

    private static float Luma(Color c)
    {
        return (c.r + c.g + c.b) / 3f * 255f;
    }

    //모서리·변은 조각 2(위 변 | 오른쪽 위 모서리 / 채움 | 오른쪽 변)를 반전해 만들어 이음새를 맞추고, 안쪽 꺾임은 조각 3의 왼쪽 아래를 반전한다
    private static Dictionary<(QuarterCornerType, QuarterShapeType), Pixels> BuildQuarterTiles(Pixels sheet)
    {
        Pixels corner = GetPiece(sheet, 2);
        Pixels fill = GetPiece(sheet, 1);
        Pixels outerTopRight = GetQuarter(corner, QuarterCornerType.TOP_RIGHT);
        Pixels top = GetQuarter(corner, QuarterCornerType.TOP_LEFT);
        Pixels right = GetQuarter(corner, QuarterCornerType.BOTTOM_RIGHT);
        Pixels innerBottomLeft = GetQuarter(GetPiece(sheet, 3), QuarterCornerType.BOTTOM_LEFT);

        Dictionary<(QuarterCornerType, QuarterShapeType), Pixels> tiles = new()
        {
            [(QuarterCornerType.TOP_LEFT, QuarterShapeType.OUTER)] = Flip(outerTopRight, true, false),
            [(QuarterCornerType.TOP_LEFT, QuarterShapeType.HORIZONTAL)] = top,
            [(QuarterCornerType.TOP_LEFT, QuarterShapeType.VERTICAL)] = Flip(right, true, true),
            [(QuarterCornerType.TOP_LEFT, QuarterShapeType.INNER)] = Flip(innerBottomLeft, false, true),

            [(QuarterCornerType.TOP_RIGHT, QuarterShapeType.OUTER)] = outerTopRight,
            [(QuarterCornerType.TOP_RIGHT, QuarterShapeType.HORIZONTAL)] = Flip(top, true, false),
            [(QuarterCornerType.TOP_RIGHT, QuarterShapeType.VERTICAL)] = Flip(right, false, true),
            [(QuarterCornerType.TOP_RIGHT, QuarterShapeType.INNER)] = Flip(innerBottomLeft, true, true),

            [(QuarterCornerType.BOTTOM_LEFT, QuarterShapeType.OUTER)] = Flip(outerTopRight, true, true),
            [(QuarterCornerType.BOTTOM_LEFT, QuarterShapeType.HORIZONTAL)] = Flip(top, false, true),
            [(QuarterCornerType.BOTTOM_LEFT, QuarterShapeType.VERTICAL)] = Flip(right, true, false),
            [(QuarterCornerType.BOTTOM_LEFT, QuarterShapeType.INNER)] = innerBottomLeft,

            [(QuarterCornerType.BOTTOM_RIGHT, QuarterShapeType.OUTER)] = Flip(outerTopRight, false, true),
            [(QuarterCornerType.BOTTOM_RIGHT, QuarterShapeType.HORIZONTAL)] = Flip(top, true, true),
            [(QuarterCornerType.BOTTOM_RIGHT, QuarterShapeType.VERTICAL)] = right,
            [(QuarterCornerType.BOTTOM_RIGHT, QuarterShapeType.INNER)] = Flip(innerBottomLeft, true, false),
        };

        foreach (QuarterCornerType c in System.Enum.GetValues(typeof(QuarterCornerType)))
        {
            tiles[(c, QuarterShapeType.FILL)] = GetQuarter(fill, c);
        }
        return tiles;
    }

    //조각을 1px 안쪽으로 잘라 96px로 늘린다(알파를 곱한 값으로 보간해 가장자리 번짐을 막는다)
    private static Pixels GetPiece(Pixels sheet, int index)
    {
        int left = SHEET_X + index * PIECE_SIZE + PIECE_INSET;
        int topY = SHEET_Y + PIECE_INSET;
        int source = PIECE_SIZE - PIECE_INSET * 2;
        int size = QUARTER * 2;
        float scale = (float)source / size;

        Pixels piece = new(size, size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float sx = Mathf.Clamp((x + 0.5f) * scale - 0.5f, 0f, source - 1);
                float sy = Mathf.Clamp((y + 0.5f) * scale - 0.5f, 0f, source - 1);
                piece[x, y] = SampleBilinear(sheet, left + sx, topY + sy);
            }
        }
        return piece;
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

    private static Pixels GetQuarter(Pixels piece, QuarterCornerType corner)
    {
        int ox = corner == QuarterCornerType.TOP_RIGHT || corner == QuarterCornerType.BOTTOM_RIGHT ? QUARTER : 0;
        int oy = corner == QuarterCornerType.BOTTOM_LEFT || corner == QuarterCornerType.BOTTOM_RIGHT ? QUARTER : 0;

        Pixels quarter = new(QUARTER, QUARTER);
        for (int y = 0; y < QUARTER; y++)
        {
            for (int x = 0; x < QUARTER; x++)
            {
                quarter[x, y] = piece[ox + x, oy + y];
            }
        }
        return quarter;
    }

    private static Pixels Flip(Pixels src, bool horizontal, bool vertical)
    {
        Pixels result = new(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                int sx = horizontal ? src.Width - 1 - x : x;
                int sy = vertical ? src.Height - 1 - y : y;
                result[x, y] = src[sx, sy];
            }
        }
        return result;
    }

    //모양 칸마다 네 쿼터를 이웃 유무로 골라 붙인다. 격자 좌표는 (0,0) = 왼쪽 아래, y 위쪽
    private static Pixels BakeShape(List<Vector2Int> shapeCells, Dictionary<(QuarterCornerType, QuarterShapeType), Pixels> tiles)
    {
        HashSet<Vector2Int> cells = new(shapeCells);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in cells)
        {
            minX = Mathf.Min(minX, c.x);
            minY = Mathf.Min(minY, c.y);
            maxX = Mathf.Max(maxX, c.x);
            maxY = Mathf.Max(maxY, c.y);
        }

        int cellPixels = QUARTER * 2;
        Pixels result = new((maxX - minX + 1) * cellPixels, (maxY - minY + 1) * cellPixels);
        foreach (Vector2Int c in cells)
        {
            int px = (c.x - minX) * cellPixels;
            int py = (maxY - c.y) * cellPixels;
            Paste(result, tiles[(QuarterCornerType.TOP_LEFT, GetKind(cells, c, -1, 1))], px, py);
            Paste(result, tiles[(QuarterCornerType.TOP_RIGHT, GetKind(cells, c, 1, 1))], px + QUARTER, py);
            Paste(result, tiles[(QuarterCornerType.BOTTOM_LEFT, GetKind(cells, c, -1, -1))], px, py + QUARTER);
            Paste(result, tiles[(QuarterCornerType.BOTTOM_RIGHT, GetKind(cells, c, 1, -1))], px + QUARTER, py + QUARTER);
        }
        return result;
    }

    //모양 이름: RelicShape_{가로}x{세로}_{위 줄부터 칸 유무(1/0)를 줄마다 -로 이음}. 예: U자 = RelicShape_3x2_101-111
    private static string GetShapeName(List<Vector2Int> shapeCells)
    {
        HashSet<Vector2Int> cells = new(shapeCells);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in cells)
        {
            minX = Mathf.Min(minX, c.x);
            minY = Mathf.Min(minY, c.y);
            maxX = Mathf.Max(maxX, c.x);
            maxY = Mathf.Max(maxY, c.y);
        }

        List<string> rows = new();
        for (int y = maxY; y >= minY; y--)
        {
            char[] row = new char[maxX - minX + 1];
            for (int x = minX; x <= maxX; x++)
            {
                row[x - minX] = cells.Contains(new Vector2Int(x, y)) ? '1' : '0';
            }
            rows.Add(new string(row));
        }
        return $"RelicShape_{maxX - minX + 1}x{maxY - minY + 1}_{string.Join("-", rows)}";
    }

    private static bool HasRunes(RelicItemSO relic)
    {
        foreach (RelicRune rune in relic.Runes)
        {
            if (rune != null && rune.Sprite != null) return true;
        }
        return false;
    }

    //석판 위에 룬을 얹는다. 룬이 덮는 칸들의 테두리 안쪽 상자에 들어가도록 줄이고(최대 글자 높이 = Height × 칸 크기), 세운 것과 눕힌 것 중 더 크게 들어가는 방향을 골라 보이는 영역의 중심을 상자 중심에 맞춘다.
    //꺾인 안쪽 모서리처럼 상자 안으로 들어온 외곽선에 닿으면 조금 옮기거나 줄인다
    private static Pixels ComposeRunes(Pixels stone, List<Vector2Int> shapeCells, List<RelicRune> runes, Dictionary<Sprite, Pixels> runeCache)
    {
        Pixels result = new(stone.Width, stone.Height);
        System.Array.Copy(stone.Data, result.Data, stone.Data.Length);
        bool[,] blocked = GetBlockedMask(stone);
        int cellPixels = QUARTER * 2;

        //룬 Center는 모양의 왼쪽 아래 칸 기준이므로 칸 좌표를 (0,0)부터로 옮긴다
        int minX = int.MaxValue, minY = int.MaxValue;
        foreach (Vector2Int c in shapeCells)
        {
            minX = Mathf.Min(minX, c.x);
            minY = Mathf.Min(minY, c.y);
        }
        HashSet<Vector2Int> cells = new();
        foreach (Vector2Int c in shapeCells) cells.Add(new Vector2Int(c.x - minX, c.y - minY));

        foreach (RelicRune rune in runes)
        {
            if (rune == null || rune.Sprite == null) continue;
            if (!runeCache.TryGetValue(rune.Sprite, out Pixels glyph))
            {
                glyph = LoadPixels(AssetDatabase.GetAssetPath(rune.Sprite));
                runeCache[rune.Sprite] = glyph;
            }

            Rect box = GetRuneBox(cells, rune.Center, result.Height, cellPixels);
            RectInt visible = GetVisibleBounds(glyph, rune.Mirror);
            float maxScale = rune.Height * cellPixels / RUNE_GLYPH_PIXELS;
            (float uprightScale, Vector2 uprightShift) = FitClear(blocked, glyph, visible, rune.Mirror, false, box.center,
                Mathf.Min(box.width / visible.width, box.height / visible.height, maxScale));
            (float sidewaysScale, Vector2 sidewaysShift) = FitClear(blocked, glyph, visible, rune.Mirror, true, box.center,
                Mathf.Min(box.width / visible.height, box.height / visible.width, maxScale));

            //눕혀야(시계 방향 90°, 글자 위쪽이 오른쪽) 더 크게 들어가면 눕힌다. 눕힌 이미지는 가로 glyph.Height × 세로 glyph.Width
            bool sideways = sidewaysScale > uprightScale + 0.0001f;
            float scale = sideways ? sidewaysScale : uprightScale;
            Vector2 center = box.center + (sideways ? sidewaysShift : uprightShift);
            int drawWidth = sideways ? glyph.Height : glyph.Width;
            int drawHeight = sideways ? glyph.Width : glyph.Height;
            Vector2 visibleCenter = GetDrawCenter(glyph, visible, sideways);
            float left = center.x - visibleCenter.x * scale;
            float top = center.y - visibleCenter.y * scale;

            int fromX = Mathf.Max(0, Mathf.FloorToInt(left));
            int toX = Mathf.Min(result.Width - 1, Mathf.CeilToInt(left + drawWidth * scale));
            int fromY = Mathf.Max(0, Mathf.FloorToInt(top));
            int toY = Mathf.Min(result.Height - 1, Mathf.CeilToInt(top + drawHeight * scale));
            for (int y = fromY; y <= toY; y++)
            {
                for (int x = fromX; x <= toX; x++)
                {
                    float u = (x + 0.5f - left) / scale - 0.5f;
                    float v = (y + 0.5f - top) / scale - 0.5f;
                    float sx = sideways ? v : u;
                    float sy = sideways ? glyph.Height - 1 - u : v;
                    if (rune.Mirror) sx = glyph.Width - 1 - sx;
                    if (sx < 0f || sy < 0f || sx > glyph.Width - 1 || sy > glyph.Height - 1) continue;

                    result[x, y] = AlphaOver(SampleBilinear(glyph, sx, sy), result[x, y]);
                }
            }
        }
        return result;
    }

    //룬 중심에서 0.5칸 이내인 칸들을 합친 사각형(위에서부터 픽셀). 석판 바깥 변은 테두리만큼, 이웃 칸과 이어진 변은 조금만 안으로 줄인다
    //석판의 밝은 외곽선과 투명한 바깥을 막힌 픽셀로 보고, RUNE_CLEAR_GAP만큼 넓힌다
    private static bool[,] GetBlockedMask(Pixels stone)
    {
        bool[,] line = new bool[stone.Width, stone.Height];
        for (int y = 0; y < stone.Height; y++)
        {
            for (int x = 0; x < stone.Width; x++)
            {
                Color c = stone[x, y];
                line[x, y] = c.a < RUNE_OPAQUE_ALPHA || Luma(c) > RUNE_LINE_LUMA;
            }
        }

        bool[,] blocked = new bool[stone.Width, stone.Height];
        for (int y = 0; y < stone.Height; y++)
        {
            for (int x = 0; x < stone.Width; x++)
            {
                if (!line[x, y]) continue;
                for (int dy = -RUNE_CLEAR_GAP; dy <= RUNE_CLEAR_GAP; dy++)
                {
                    for (int dx = -RUNE_CLEAR_GAP; dx <= RUNE_CLEAR_GAP; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < stone.Width && ny < stone.Height) blocked[nx, ny] = true;
                    }
                }
            }
        }
        return blocked;
    }

    //그리는 방향(세움·눕힘)에서 보이는 영역의 중심
    private static Vector2 GetDrawCenter(Pixels glyph, RectInt visible, bool sideways)
    {
        return sideways ? new Vector2(glyph.Height - visible.center.y, visible.center.x) : visible.center;
    }

    //보이는 룬 픽셀이 막힌 픽셀에 닿지 않는 가장 큰 크기와 그때의 위치 보정. 크기마다 상자 중심에서 가까운 위치부터 옮겨 보고, 안 되면 조금씩 줄인다
    private static (float scale, Vector2 shift) FitClear(bool[,] blocked, Pixels glyph, RectInt visible, bool mirror, bool sideways, Vector2 boxCenter, float startScale)
    {
        List<Vector2> points = new();
        for (int y = 0; y < glyph.Height; y++)
        {
            for (int x = 0; x < glyph.Width; x++)
            {
                if (glyph[x, y].a < RUNE_VISIBLE_ALPHA) continue;
                int mx = mirror ? glyph.Width - 1 - x : x;
                points.Add(sideways ? new Vector2(glyph.Height - 1 - y + 0.5f, mx + 0.5f) : new Vector2(mx + 0.5f, y + 0.5f));
            }
        }

        List<Vector2> shifts = new();
        for (int dy = -RUNE_MAX_SHIFT; dy <= RUNE_MAX_SHIFT; dy += RUNE_SHIFT_STEP)
        {
            for (int dx = -RUNE_MAX_SHIFT; dx <= RUNE_MAX_SHIFT; dx += RUNE_SHIFT_STEP) shifts.Add(new Vector2(dx, dy));
        }
        shifts.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));

        Vector2 drawCenter = GetDrawCenter(glyph, visible, sideways);
        int width = blocked.GetLength(0), height = blocked.GetLength(1);
        for (float scale = startScale; scale > startScale * RUNE_MIN_SHRINK; scale *= RUNE_SHRINK_STEP)
        {
            foreach (Vector2 shift in shifts)
            {
                bool clear = true;
                foreach (Vector2 p in points)
                {
                    int px = Mathf.FloorToInt(boxCenter.x + shift.x + (p.x - drawCenter.x) * scale);
                    int py = Mathf.FloorToInt(boxCenter.y + shift.y + (p.y - drawCenter.y) * scale);
                    if (px < 0 || py < 0 || px >= width || py >= height || blocked[px, py])
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) return (scale, shift);
            }
        }
        return (startScale * RUNE_MIN_SHRINK, Vector2.zero);
    }

    private static Rect GetRuneBox(HashSet<Vector2Int> cells, Vector2 center, int height, int cellPixels)
    {
        List<Vector2Int> covered = new();
        foreach (Vector2Int c in cells)
        {
            if (Mathf.Abs(c.x - center.x) <= 0.5f && Mathf.Abs(c.y - center.y) <= 0.5f) covered.Add(c);
        }
        if (covered.Count == 0) covered.Add(Vector2Int.RoundToInt(center));

        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        foreach (Vector2Int c in covered)
        {
            x0 = Mathf.Min(x0, c.x);
            y0 = Mathf.Min(y0, c.y);
            x1 = Mathf.Max(x1, c.x);
            y1 = Mathf.Max(y1, c.y);
        }

        float left = x0 * cellPixels + GetRuneInset(cells, covered, Vector2Int.left, x0);
        float right = (x1 + 1) * cellPixels - GetRuneInset(cells, covered, Vector2Int.right, x1);
        float top = height - (y1 + 1) * cellPixels + GetRuneInset(cells, covered, Vector2Int.up, y1);
        float bottom = height - y0 * cellPixels - GetRuneInset(cells, covered, Vector2Int.down, y0);
        return Rect.MinMaxRect(left, top, right, bottom);
    }

    //덮은 칸 중 그 방향 끝줄에 이웃 칸이 하나라도 없으면 석판 바깥 변이다
    private static int GetRuneInset(HashSet<Vector2Int> cells, List<Vector2Int> covered, Vector2Int direction, int edge)
    {
        foreach (Vector2Int c in covered)
        {
            int line = direction.x != 0 ? c.x : c.y;
            if (line == edge && !cells.Contains(c + direction)) return RUNE_BORDER_INSET;
        }
        return RUNE_SHARED_INSET;
    }

    //룬 스프라이트에서 보이는 영역(위에서부터 픽셀). 좌우 반전이면 반전된 위치를 돌려준다
    private static RectInt GetVisibleBounds(Pixels glyph, bool mirror)
    {
        int x0 = glyph.Width, y0 = glyph.Height, x1 = -1, y1 = -1;
        for (int y = 0; y < glyph.Height; y++)
        {
            for (int x = 0; x < glyph.Width; x++)
            {
                if (glyph[x, y].a < RUNE_VISIBLE_ALPHA) continue;
                x0 = Mathf.Min(x0, x);
                y0 = Mathf.Min(y0, y);
                x1 = Mathf.Max(x1, x);
                y1 = Mathf.Max(y1, y);
            }
        }
        if (x1 < 0) return new RectInt(0, 0, glyph.Width, glyph.Height);
        if (mirror) (x0, x1) = (glyph.Width - 1 - x1, glyph.Width - 1 - x0);
        return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    private static Color AlphaOver(Color top, Color bottom)
    {
        float alpha = top.a + bottom.a * (1f - top.a);
        if (alpha <= 0f) return new Color(0, 0, 0, 0);

        Color c = (top * top.a + bottom * bottom.a * (1f - top.a)) / alpha;
        c.a = alpha;
        return c;
    }

    //쿼터가 향한 쪽의 가로 이웃·세로 이웃·대각 이웃으로 종류를 정한다
    private static QuarterShapeType GetKind(HashSet<Vector2Int> cells, Vector2Int cell, int dx, int dy)
    {
        bool horizontal = cells.Contains(new Vector2Int(cell.x + dx, cell.y));
        bool vertical = cells.Contains(new Vector2Int(cell.x, cell.y + dy));
        bool diagonal = cells.Contains(new Vector2Int(cell.x + dx, cell.y + dy));

        if (!horizontal && !vertical) return QuarterShapeType.OUTER;
        if (horizontal && !vertical) return QuarterShapeType.HORIZONTAL;
        if (!horizontal) return QuarterShapeType.VERTICAL;
        return diagonal ? QuarterShapeType.FILL : QuarterShapeType.INNER;
    }

    private static void Paste(Pixels target, Pixels src, int left, int top)
    {
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                target[left + x, top + y] = src[x, y];
            }
        }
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

    //기존 Art 규칙(PPU 100, 피벗 하단 중앙)으로 단일 스프라이트 임포트. 덮어쓴 파일은 GUID가 그대로라 SO 참조가 유지된다
    private static void ImportAsSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;

        TextureImporterSettings settings = new();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.spritePivot = new Vector2(0.5f, 0f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static void AssignIcon(RelicItemSO relic, Sprite sprite)
    {
        SerializedObject serialized = new(relic);
        serialized.FindProperty("<Icon>k__BackingField").objectReferenceValue = sprite;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(relic);
    }
}
