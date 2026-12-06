using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F06 PlacementPreviewUI 검증. 청크·고스트(아이콘 고스트 포함)·원래 자리·표식 개수와 색, 정보 문구(불가 사유·인원·변화량), 숨김 동작을 확인한다.
public class PlacementPreviewUITests
{

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private GridUI gridUI;
    private PlacementPreviewUI previewUI;
    private Text info;

    [SetUp]
    public void SetUp()
    {
        GameObject gridObject = new("GridForPreview", typeof(RectTransform));
        created.Add(gridObject);
        gridUI = gridObject.AddComponent<GridUI>();
        gridUI.Initialize(8, 8);

        GameObject infoObject = new("InfoForPreview", typeof(RectTransform), typeof(Text));
        created.Add(infoObject);
        info = infoObject.GetComponent<Text>();

        //실제 씬처럼 Canvas 아래에 둔다. 루트 Canvas는 overrideSorting을 인정하지 않아 고스트 Canvas가 중첩돼야 한다
        GameObject canvasObject = new("CanvasForPreview", typeof(RectTransform), typeof(Canvas));
        created.Add(canvasObject);

        GameObject previewObject = new("PreviewUI", typeof(RectTransform));
        created.Add(previewObject);
        previewObject.transform.SetParent(canvasObject.transform, false);
        previewUI = previewObject.AddComponent<PlacementPreviewUI>();
        SerializedObject so = new(previewUI);
        so.FindProperty("gridUI").objectReferenceValue = gridUI;
        so.FindProperty("infoText").objectReferenceValue = info;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private static PlacedItem Put(GridModel grid, int id, ItemDataSO data, int x, int y)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), 0, data);
        Assert.IsTrue(grid.Place(item));
        return item;
    }

    private static LayoutSnapshot Snapshot(GridModel grid)
    {
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
    }

    private static WeaponItemSO Bow()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(className: "궁수");
        AttackModeSO mode = TestSoFactory.AttackMode("관통 화살");
        return TestSoFactory.Weapon(square2, archer, mode, mode, displayName: "활");
    }

    //활(2×2)이 (3,3), 유물이 (6,6)에 있는 배치에서 드래그 미리보기를 만든다
    private static PlacementPreview PreviewOf(int draggedId, Vector2Int grabbed, Vector2Int cursor, bool trayHasRoom = false)
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1)), 6, 6);
        DragSession session = new(Snapshot(grid), draggedId, grabbed);
        return session.Preview(cursor, null, null, trayHasRoom);
    }

    [Test]
    public void 유효하면_격자_안_셀_수만큼_초록_청크가_생긴다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));

        Assert.AreEqual(4, previewUI.ActiveChunkCount);
        Assert.AreEqual(4, previewUI.ActiveGhostCount);
        Assert.AreEqual(4, previewUI.ActiveOriginCount);
        Assert.Greater(previewUI.GetChunkColor(0).g, previewUI.GetChunkColor(0).r);
    }

    [Test]
    public void 고스트_루트는_정렬_순서를_덮어써_다른_UI_위에_그려진다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));

        Canvas canvas = previewUI.transform.Find("Ghost").GetComponent<Canvas>();
        Assert.IsNotNull(canvas);
        Assert.IsTrue(canvas.overrideSorting);
        Assert.AreEqual(new SerializedObject(previewUI).FindProperty("ghostSortingOrder").intValue, canvas.sortingOrder);
    }

    [Test]
    public void 불가하면_청크가_빨강이고_격자_밖_셀은_청크에서_빠지지만_고스트에는_포함된다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(7, 7)));

        Assert.AreEqual(1, previewUI.ActiveChunkCount);
        Assert.AreEqual(4, previewUI.ActiveGhostCount);
        Assert.Greater(previewUI.GetChunkColor(0).r, previewUI.GetChunkColor(0).g);
    }

    [Test]
    public void 불가_사유가_정보_문구에_표시된다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(7, 7)));
        StringAssert.Contains("격자 밖", previewUI.InfoMessage);

        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(6, 6)));
        StringAssert.Contains("창고가 가득 참", previewUI.InfoMessage);
    }

    [Test]
    public void 교체가_허용되면_놓을_칸은_초록이고_밀려날_아이템에_외곽선이_그려지며_교체_문구가_나온다()
    {
        //유물(6,6)을 활(3,3) 위로: 놓을 칸 1칸은 초록, 밀려날 활(2×2)의 바깥 변 8개에 외곽선
        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(3, 3), true));

        Assert.AreEqual(1, previewUI.ActiveChunkCount);
        Color color = previewUI.GetChunkColor(0);
        Assert.Greater(color.g, color.r);
        Assert.AreEqual(8, previewUI.ActiveOutlineCount);
        StringAssert.Contains("교체: 활 → 창고", previewUI.InfoMessage);

        previewUI.Hide();
        Assert.AreEqual(0, previewUI.ActiveOutlineCount);
    }

    [Test]
    public void 대기_슬롯에서_집은_아이템은_원래_자리_어둡게_표시가_없다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        DragSession session = new(Snapshot(grid), new ItemInstance(99, Bow()), 0);

        previewUI.Show(session.Preview(new Vector2Int(0, 0), null, null));

        Assert.AreEqual(0, previewUI.ActiveOriginCount);
        Assert.AreEqual(4, previewUI.ActiveChunkCount);
    }

    [Test]
    public void 무기를_집으면_직업_인원과_공격_방식이_표시된다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));

        StringAssert.Contains("활 → 궁수 ×1", previewUI.InfoMessage);
        StringAssert.Contains("공격 방식: 관통 화살", previewUI.InfoMessage);
    }

    [Test]
    public void 유물을_옮길_때_표식은_그려지고_인원_변화량은_부대_패널이_맡아_정보_문구에는_없다()
    {
        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(2, 3)));

        Assert.AreEqual(2, previewUI.ActiveMarkerCount);
        StringAssert.DoesNotContain("→", previewUI.InfoMessage);
        StringAssert.DoesNotContain("(+2)", previewUI.InfoMessage);
        Assert.AreEqual(string.Empty, previewUI.InfoMessage);
    }

    [Test]
    public void 무기를_옮길_때도_인원_변화량은_정보_문구에_들어가지_않는다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));

        StringAssert.Contains("활 → 궁수 ×1", previewUI.InfoMessage);
        StringAssert.DoesNotContain("(+", previewUI.InfoMessage);
        StringAssert.DoesNotContain("(-", previewUI.InfoMessage);
    }

    [Test]
    public void 표식은_무기에_닿으면_초록_닿지_않으면_회색이다()
    {
        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(2, 3)));
        Text[] hit = previewUI.GetComponentsInChildren<Text>();
        Assert.AreEqual(2, previewUI.ActiveMarkerCount);
        Assert.Greater(hit[0].color.g, hit[0].color.r);
        Assert.AreEqual("+1", hit[0].text);

        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(0, 0)));
        Text[] miss = previewUI.GetComponentsInChildren<Text>();
        Assert.AreEqual(miss[0].color.r, miss[0].color.g, 0.01f);
    }

    [Test]
    public void 격자_밖으로_나간_표식은_그리지_않는다()
    {
        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(7, 7)));

        Assert.AreEqual(0, previewUI.ActiveMarkerCount);
    }

    [Test]
    public void 널을_받거나_Hide하면_모두_숨겨진다()
    {
        previewUI.Show(PreviewOf(2, new Vector2Int(6, 6), new Vector2Int(2, 3)));

        previewUI.Show(null);

        Assert.AreEqual(0, previewUI.ActiveChunkCount);
        Assert.AreEqual(0, previewUI.ActiveGhostCount);
        Assert.AreEqual(0, previewUI.ActiveOriginCount);
        Assert.AreEqual(0, previewUI.ActiveMarkerCount);
        Assert.AreEqual(string.Empty, previewUI.InfoMessage);
    }

    [Test]
    public void 다시_보여줘도_풀을_재사용하고_개수가_갱신된다()
    {
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));
        int childrenAfterFirst = previewUI.GetComponentsInChildren<Image>(true).Length;

        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(7, 7)));

        Assert.AreEqual(childrenAfterFirst, previewUI.GetComponentsInChildren<Image>(true).Length);
        Assert.AreEqual(1, previewUI.ActiveChunkCount);
    }

    //아이콘이 있는 1칸 유물이 (6,6)에 있는 배치에서 그 유물을 드래그한다
    private static PlacementPreview IconPreviewOf(Vector2Int cursor)
    {
        GridModel grid = new(8, 8);
        RelicItemSO relic = TestSoFactory.WithIcon(TestSoFactory.Relic(cell1), TestSoFactory.TestSprite());
        Put(grid, 1, relic, 6, 6);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(6, 6));
        return session.Preview(cursor, null, null, false);
    }

    [Test]
    public void 아이콘이_있는_아이템의_고스트는_칸별_사각형_대신_반투명_아이콘_한_장이다()
    {
        previewUI.Show(IconPreviewOf(new Vector2Int(1, 2)));

        Assert.AreEqual(0, previewUI.ActiveGhostCount);
        Assert.AreEqual(1, previewUI.ActiveChunkCount);
        Assert.IsTrue(previewUI.IsGhostIconVisible);

        Image icon = previewUI.GhostIcon;
        RectTransform rect = (RectTransform)icon.transform;
        Assert.IsNotNull(icon.sprite);
        Assert.Less(icon.color.a, 1f);
        Assert.AreEqual(new Vector2(84f, 84f), rect.sizeDelta);
        Assert.AreEqual(new Vector2(84f + 40f, 2 * 84f + 40f), rect.anchoredPosition);
    }

    [Test]
    public void 놓을_수_없으면_아이콘_고스트가_빨갛게_물든다()
    {
        previewUI.Show(IconPreviewOf(new Vector2Int(8, 8)));

        Assert.IsTrue(previewUI.IsGhostIconVisible);
        Assert.Greater(previewUI.GhostIcon.color.r, previewUI.GhostIcon.color.g);
    }

    [Test]
    public void 아이콘_고스트는_숨기거나_아이콘_없는_아이템을_집으면_사라진다()
    {
        previewUI.Show(IconPreviewOf(new Vector2Int(1, 2)));
        previewUI.Hide();
        Assert.IsFalse(previewUI.IsGhostIconVisible);

        previewUI.Show(IconPreviewOf(new Vector2Int(1, 2)));
        previewUI.Show(PreviewOf(1, new Vector2Int(3, 3), new Vector2Int(0, 0)));
        Assert.IsFalse(previewUI.IsGhostIconVisible);
        Assert.AreEqual(4, previewUI.ActiveGhostCount);
    }
}
