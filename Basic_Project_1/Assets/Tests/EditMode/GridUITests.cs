using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F05 GridUI 검증. 셀 생성 수, 빈칸·아이템 칸 색, 0명 무기 흑백, 효과 꺼진 유물 깜빡임, 라벨 수·문구, 아이콘 표시(크기·위치·회전), 좌표 변환, 재렌더링을 확인한다.
public class GridUITests
{
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    //등급 표가 없을 때의 아이템 칸 색(GridUI 기본 아이템 색)
    private static readonly Color tint = Color.white;

    private readonly List<GameObject> created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private GridUI MakeGridUI()
    {
        GameObject go = new("GridUITest", typeof(RectTransform));
        created.Add(go);
        return go.AddComponent<GridUI>();
    }

    private static LayoutSnapshot Snapshot(GridModel grid)
    {
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
    }

    private static PlacedItem Bow(int id, int x, int y, string name = "활")
    {
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(), displayName: name);
        return new PlacedItem(id, new ItemShape(bow.ShapeCells), new Vector2Int(x, y), 0, bow);
    }

    [Test]
    public void Initialize하면_가로_곱하기_세로_셀이_만들어진다()
    {
        GridUI ui = MakeGridUI();

        ui.Initialize(8, 8);

        Assert.AreEqual(64, ui.transform.childCount);
    }

    [Test]
    public void 빈칸과_아이템_칸의_색이_구분된다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 2, 2));

        ui.Render(Snapshot(grid));

        Color empty = ui.GetCellImage(new Vector2Int(0, 0)).color;
        Assert.AreEqual(tint, ui.GetCellImage(new Vector2Int(2, 2)).color);
        Assert.AreEqual(tint, ui.GetCellImage(new Vector2Int(3, 3)).color);
        Assert.AreNotEqual(tint, empty);
    }

    [Test]
    public void 인원이_0명인_무기는_흑백으로_그린다()
    {
        GridUI ui = MakeGridUI();
        SerializedObject so = new(ui);
        so.FindProperty("defaultItemColor").colorValue = Color.red;
        so.ApplyModifiedPropertiesWithoutUndo();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 2, 2));
        grid.Place(Bow(2, 5, 5));
        RelicItemSO minus = TestSoFactory.Relic(new[] { new Vector2Int(0, 0) }, (new Vector2Int(1, 0), -1));
        grid.Place(new PlacedItem(3, new ItemShape(minus.ShapeCells), new Vector2Int(1, 2), 0, minus));

        ui.Render(Snapshot(grid));

        Color zero = ui.GetCellImage(new Vector2Int(2, 2)).color;
        Assert.AreEqual(zero.r, zero.g, 0.0001f);
        Assert.AreEqual(zero.g, zero.b, 0.0001f);
        Assert.AreEqual(Color.red, ui.GetCellImage(new Vector2Int(5, 5)).color);
    }

    [Test]
    public void 조건을_어겨_효과가_꺼진_유물만_깜빡인다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        RelicItemSO wallOnly = TestSoFactory.WithRules(TestSoFactory.Relic(new[] { new Vector2Int(0, 0) }), condition: RelicConditionType.TOUCH_WALL);
        grid.Place(new PlacedItem(1, new ItemShape(wallOnly.ShapeCells), new Vector2Int(3, 3), 0, wallOnly));
        grid.Place(new PlacedItem(2, new ItemShape(wallOnly.ShapeCells), new Vector2Int(0, 0), 0, wallOnly));

        ui.Render(Snapshot(grid));

        Assert.AreEqual(1, ui.BlinkingCellCount);
        Color bright = ui.GetCellImage(new Vector2Int(3, 3)).color;
        Color wall = ui.GetCellImage(new Vector2Int(0, 0)).color;

        ui.SetBlinkDimmed(true);
        Assert.AreNotEqual(bright, ui.GetCellImage(new Vector2Int(3, 3)).color);
        Assert.AreEqual(wall, ui.GetCellImage(new Vector2Int(0, 0)).color);

        ui.SetBlinkDimmed(false);
        Assert.AreEqual(bright, ui.GetCellImage(new Vector2Int(3, 3)).color);
    }

    [Test]
    public void 아이템마다_라벨_한_개가_생기고_문구는_이름이다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 0, 0, "활"));
        grid.Place(Bow(2, 4, 4, "검"));

        ui.Render(Snapshot(grid));

        Assert.AreEqual(2, ui.LabelCount);
        Text label = ui.GetCellImage(new Vector2Int(0, 0)).GetComponentInChildren<Text>();
        Assert.IsNotNull(label);
        Assert.AreEqual("활", label.text);
    }

    [Test]
    public void 다시_그려도_라벨이_중복되지_않는다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 0, 0));

        ui.Render(Snapshot(grid));
        ui.Render(Snapshot(grid));

        Assert.AreEqual(1, ui.LabelCount);
        Assert.AreEqual(1, ui.GetCellImage(new Vector2Int(0, 0)).GetComponentsInChildren<Text>().Length);
    }

    [Test]
    public void 아이템을_제거한_스냅샷을_그리면_칸이_다시_빈칸_색이_된다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 2, 2));
        ui.Render(Snapshot(grid));

        grid.Remove(1);
        ui.Render(Snapshot(grid));

        Assert.AreNotEqual(tint, ui.GetCellImage(new Vector2Int(2, 2)).color);
        Assert.AreEqual(0, ui.LabelCount);
    }

    [Test]
    public void 격자_크기가_바뀌면_셀을_다시_만든다()
    {
        GridUI ui = MakeGridUI();

        ui.Render(Snapshot(new GridModel(8, 8)));
        ui.Render(Snapshot(new GridModel(4, 3)));

        Assert.AreEqual(12, ui.transform.childCount);
    }

    [Test]
    public void 셀_좌표는_왼쪽_아래가_원점이고_y가_위로_증가한다()
    {
        GridUI ui = MakeGridUI();

        Vector2 origin = ui.CellToAnchoredPosition(new Vector2Int(0, 0));
        Vector2 right = ui.CellToAnchoredPosition(new Vector2Int(1, 0));
        Vector2 up = ui.CellToAnchoredPosition(new Vector2Int(0, 1));

        Assert.AreEqual(Vector2.zero, origin);
        Assert.Greater(right.x, origin.x);
        Assert.AreEqual(origin.y, right.y);
        Assert.Greater(up.y, origin.y);
        Assert.AreEqual(origin.x, up.x);
    }

    [Test]
    public void 라벨은_점유_셀_중_가장_아래_왼쪽_셀에_붙는다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(Bow(1, 3, 2));

        ui.Render(Snapshot(grid));

        Assert.AreEqual(1, ui.GetCellImage(new Vector2Int(3, 2)).GetComponentsInChildren<Text>().Length);
        Assert.AreEqual(0, ui.GetCellImage(new Vector2Int(4, 3)).GetComponentsInChildren<Text>().Length);
    }

    //화면 좌표 → 셀 좌표. 격자 8×8, 칸 80 + 간격 4 → 한 칸 pitch 84, 전체 668, 중심 기준 왼쪽 아래 모서리 (-334, -334)
    [Test]
    public void 셀_중앙의_화면_좌표는_해당_셀로_변환된다()
    {
        GridUI ui = MakeGridUI();
        ui.Initialize(8, 8);

        Assert.AreEqual(new Vector2Int(0, 0), ui.ScreenPointToCell(new Vector2(-334f + 40f, -334f + 40f)));
        Assert.AreEqual(new Vector2Int(1, 0), ui.ScreenPointToCell(new Vector2(-334f + 84f + 40f, -334f + 40f)));
        Assert.AreEqual(new Vector2Int(3, 5), ui.ScreenPointToCell(new Vector2(-334f + 84f * 3 + 40f, -334f + 84f * 5 + 40f)));
        Assert.AreEqual(new Vector2Int(7, 7), ui.ScreenPointToCell(new Vector2(-334f + 84f * 7 + 40f, -334f + 84f * 7 + 40f)));
    }

    [Test]
    public void 격자_밖의_화면_좌표는_범위_밖_셀_좌표로_변환된다()
    {
        GridUI ui = MakeGridUI();
        ui.Initialize(8, 8);

        Assert.AreEqual(new Vector2Int(-1, 0), ui.ScreenPointToCell(new Vector2(-340f, -334f + 40f)));
        Assert.AreEqual(new Vector2Int(8, 0), ui.ScreenPointToCell(new Vector2(334f + 10f, -334f + 40f)));
        Assert.AreEqual(new Vector2Int(0, -1), ui.ScreenPointToCell(new Vector2(-334f + 40f, -340f)));
    }

    [Test]
    public void TryGetCellAtScreenPoint는_격자_안일_때만_true이다()
    {
        GridUI ui = MakeGridUI();
        ui.Initialize(8, 8);

        Assert.IsTrue(ui.TryGetCellAtScreenPoint(new Vector2(0f, 0f), out Vector2Int inside));
        Assert.AreEqual(new Vector2Int(3, 3), inside);
        Assert.IsFalse(ui.TryGetCellAtScreenPoint(new Vector2(-340f, 0f), out _));
        Assert.IsFalse(ui.TryGetCellAtScreenPoint(new Vector2(0f, 400f), out _));
    }

    [Test]
    public void IsInside는_격자_범위를_판정한다()
    {
        GridUI ui = MakeGridUI();
        ui.Initialize(8, 8);

        Assert.IsTrue(ui.IsInside(new Vector2Int(0, 0)));
        Assert.IsTrue(ui.IsInside(new Vector2Int(7, 7)));
        Assert.IsFalse(ui.IsInside(new Vector2Int(8, 0)));
        Assert.IsFalse(ui.IsInside(new Vector2Int(0, -1)));
    }

    //세로 1×2 모양에 아이콘이 있는 유물
    private static PlacedItem IconRelic(int id, int x, int y, int rotation, RelicConditionType condition = RelicConditionType.NONE)
    {
        RelicItemSO relic = TestSoFactory.Relic(new[] { new Vector2Int(0, 0), new Vector2Int(0, 1) });
        TestSoFactory.WithRules(relic, condition: condition);
        TestSoFactory.WithIcon(relic, TestSoFactory.TestSprite());
        return new PlacedItem(id, new ItemShape(relic.ShapeCells), new Vector2Int(x, y), rotation, relic);
    }

    //셀 80 + 간격 4 = 84. 1×2 아이콘은 84×168, 중심은 점유 영역(80×164)의 가운데
    [Test]
    public void 아이콘이_있는_아이템은_칸_색과_라벨_대신_모양_크기의_아이콘_한_장으로_그린다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(IconRelic(1, 2, 3, 0));

        ui.Render(Snapshot(grid));

        Color empty = ui.GetCellImage(new Vector2Int(0, 0)).color;
        Assert.AreEqual(empty, ui.GetCellImage(new Vector2Int(2, 3)).color);
        Assert.AreEqual(empty, ui.GetCellImage(new Vector2Int(2, 4)).color);
        Assert.AreEqual(0, ui.LabelCount);
        Assert.AreEqual(1, ui.ActiveIconCount);

        Image icon = ui.GetIconImage(0);
        RectTransform rect = (RectTransform)icon.transform;
        Assert.IsNotNull(icon.sprite);
        Assert.IsFalse(icon.raycastTarget);
        Assert.AreEqual(new Vector2(84f, 168f), rect.sizeDelta);
        Assert.AreEqual(new Vector2(2 * 84f + 40f, 3 * 84f + 82f), rect.anchoredPosition);
        Assert.AreEqual(0f, rect.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 회전한_아이콘은_크기는_그대로_두고_시계_방향으로_돌려_점유_영역_중심에_놓는다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(IconRelic(1, 2, 3, 1));

        ui.Render(Snapshot(grid));

        RectTransform rect = (RectTransform)ui.GetIconImage(0).transform;
        Assert.AreEqual(new Vector2(84f, 168f), rect.sizeDelta);
        Assert.AreEqual(new Vector2(2 * 84f + 82f, 3 * 84f + 40f), rect.anchoredPosition);
        Assert.AreEqual(270f, rect.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 효과가_꺼진_유물은_아이콘이_깜빡인다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(IconRelic(1, 3, 3, 0, RelicConditionType.TOUCH_WALL));

        ui.Render(Snapshot(grid));

        Assert.AreEqual(0, ui.BlinkingCellCount);
        Color bright = ui.GetIconImage(0).color;

        ui.SetBlinkDimmed(true);
        Assert.AreNotEqual(bright, ui.GetIconImage(0).color);

        ui.SetBlinkDimmed(false);
        Assert.AreEqual(bright, ui.GetIconImage(0).color);
    }

    [Test]
    public void 아이콘_아이템을_제거하고_다시_그리면_아이콘이_숨겨지고_다시_쓰인다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);
        grid.Place(IconRelic(1, 2, 3, 0));
        ui.Render(Snapshot(grid));

        grid.Remove(1);
        ui.Render(Snapshot(grid));
        Assert.AreEqual(0, ui.ActiveIconCount);
        Assert.IsFalse(ui.GetIconImage(0).gameObject.activeSelf);

        grid.Place(IconRelic(2, 0, 0, 0));
        ui.Render(Snapshot(grid));
        Assert.AreEqual(1, ui.ActiveIconCount);
        Assert.AreEqual(1, ui.GetComponentsInChildren<Image>(true).Length - 64);
    }

    //칸 타일(GridCellSkinSO)
    private static readonly string[] skinFields = { "LightInner", "LightLeftEdge", "LightCorner", "DarkInner", "DarkLeftEdge", "DarkCorner" };

    private GridCellSkinSO MakeSkin()
    {
        GridCellSkinSO skin = ScriptableObject.CreateInstance<GridCellSkinSO>();
        SerializedObject so = new(skin);
        foreach (string field in skinFields)
        {
            Texture2D texture = new(4, 4);
            so.FindProperty($"<{field}>k__BackingField").objectReferenceValue = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return skin;
    }

    private GridUI MakeSkinnedGridUI(out GridCellSkinSO skin)
    {
        GridUI ui = MakeGridUI();
        skin = MakeSkin();
        SerializedObject so = new(ui);
        so.FindProperty("cellSkin").objectReferenceValue = skin;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    [Test]
    public void 칸_스킨이_있으면_Tiles_아래에_칸마다_타일이_만들어진다()
    {
        GridUI ui = MakeSkinnedGridUI(out _);

        ui.Initialize(4, 3);

        Transform tiles = ui.transform.Find("Tiles");
        Assert.IsNotNull(tiles);
        Assert.AreEqual(0, tiles.GetSiblingIndex(), "셀 아래에 그리도록 첫 자식");
        Assert.AreEqual(12, tiles.childCount);
        Assert.AreEqual(12, tiles.GetComponentsInChildren<Image>().Length);
        Assert.IsFalse(ui.GetTileImage(new Vector2Int(1, 1)).raycastTarget);
    }

    [Test]
    public void 왼쪽_위_칸은_밝은_모서리_타일이고_회전이_없다()
    {
        GridUI ui = MakeSkinnedGridUI(out GridCellSkinSO skin);
        ui.Initialize(5, 5);

        Image corner = ui.GetTileImage(new Vector2Int(0, 4));

        Assert.AreSame(skin.LightCorner, corner.sprite);
        Assert.AreEqual(0f, corner.rectTransform.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 윗줄은_왼쪽_선_타일을_시계_방향_90도_돌려_쓴다()
    {
        GridUI ui = MakeSkinnedGridUI(out GridCellSkinSO skin);
        ui.Initialize(5, 5);

        Image top = ui.GetTileImage(new Vector2Int(1, 4));
        Image topLight = ui.GetTileImage(new Vector2Int(2, 4));

        Assert.AreSame(skin.DarkLeftEdge, top.sprite);
        Assert.AreEqual(270f, top.rectTransform.localEulerAngles.z, 0.01f);
        Assert.AreSame(skin.LightLeftEdge, topLight.sprite);
        Assert.AreEqual(270f, topLight.rectTransform.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 왼쪽_열은_왼쪽_선_타일이고_체스판_무늬가_왼쪽_위부터_센다()
    {
        GridUI ui = MakeSkinnedGridUI(out GridCellSkinSO skin);
        ui.Initialize(5, 5);

        Image bottom = ui.GetTileImage(new Vector2Int(0, 0));
        Image above = ui.GetTileImage(new Vector2Int(0, 1));

        //(0,0): 0 + (4-0) = 4 짝수 = 밝음, (0,1): 3 = 어두움
        Assert.AreSame(skin.LightLeftEdge, bottom.sprite);
        Assert.AreEqual(0f, bottom.rectTransform.localEulerAngles.z, 0.01f);
        Assert.AreSame(skin.DarkLeftEdge, above.sprite);
        Assert.AreEqual(0f, above.rectTransform.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 안쪽_칸은_선_없는_타일이고_이웃과_밝기가_엇갈린다()
    {
        GridUI ui = MakeSkinnedGridUI(out GridCellSkinSO skin);
        ui.Initialize(5, 5);

        Image a = ui.GetTileImage(new Vector2Int(2, 2));
        Image b = ui.GetTileImage(new Vector2Int(3, 2));
        Image c = ui.GetTileImage(new Vector2Int(2, 3));

        //(2,2): 2+2 = 4 밝음
        Assert.AreSame(skin.LightInner, a.sprite);
        Assert.AreSame(skin.DarkInner, b.sprite);
        Assert.AreSame(skin.DarkInner, c.sprite);
        Assert.AreEqual(0f, a.rectTransform.localEulerAngles.z, 0.01f);
    }

    [Test]
    public void 타일은_칸_중심에_칸_크기로_놓인다()
    {
        GridUI ui = MakeSkinnedGridUI(out _);
        ui.Initialize(5, 5);
        Vector2Int cell = new(3, 2);

        RectTransform rect = ui.GetTileImage(cell).rectTransform;

        Assert.AreEqual(new Vector2(ui.CellSize, ui.CellSize), rect.sizeDelta);
        Assert.AreEqual(ui.CellToAnchoredPosition(cell) + new Vector2(ui.CellSize, ui.CellSize) / 2f, rect.anchoredPosition);
    }

    [Test]
    public void 칸_스킨이_있으면_열린_빈칸은_투명하고_외곽선이_꺼진다()
    {
        GridUI ui = MakeSkinnedGridUI(out _);
        GridModel grid = new(8, 8);

        ui.Render(Snapshot(grid));

        Vector2Int cell = new(3, 3);
        Assert.AreEqual(Color.clear, ui.GetCellImage(cell).color);
        Assert.IsFalse(ui.GetCellImage(cell).GetComponent<Outline>().enabled);
    }

    [Test]
    public void 칸_스킨이_있어도_잠긴_칸은_외곽선이_켜져_있다()
    {
        GridUI ui = MakeSkinnedGridUI(out _);
        SerializedObject so = new(ui);
        so.FindProperty("lockedSkin").objectReferenceValue = ScriptableObject.CreateInstance<LockedCellSkinSO>();
        so.ApplyModifiedPropertiesWithoutUndo();
        GridModel grid = new(10, 10, cell => cell.x >= 1 && cell.x <= 8 && cell.y >= 1 && cell.y <= 8);

        ui.Render(Snapshot(grid));

        Assert.IsTrue(ui.IsLockedCell(new Vector2Int(0, 5)));
        Assert.IsTrue(ui.GetCellImage(new Vector2Int(0, 5)).GetComponent<Outline>().enabled);
        Assert.IsFalse(ui.GetCellImage(new Vector2Int(4, 4)).GetComponent<Outline>().enabled);
    }

    [Test]
    public void 칸_스킨이_없으면_타일을_만들지_않고_빈칸_색과_외곽선은_그대로다()
    {
        GridUI ui = MakeGridUI();
        GridModel grid = new(8, 8);

        ui.Render(Snapshot(grid));

        Assert.IsNull(ui.GetTileImage(new Vector2Int(0, 0)));
        Assert.IsNull(ui.transform.Find("Tiles"));
        Assert.AreEqual(64, ui.transform.childCount);
        Assert.AreNotEqual(Color.clear, ui.GetCellImage(new Vector2Int(3, 3)).color);
        Assert.IsTrue(ui.GetCellImage(new Vector2Int(3, 3)).GetComponent<Outline>().enabled);
    }
}
