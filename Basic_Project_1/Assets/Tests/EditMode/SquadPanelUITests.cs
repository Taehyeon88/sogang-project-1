using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F09 SquadPanelUI 검증. 무기별 줄(직업명·인원·색), 지원 아이템 목록, 빙고 줄 수, 드래그 중 변화량 표시를 확인한다.
public class SquadPanelUITests
{
    private const int maxUnits = 4;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private SquadPanelUI panel;

    [SetUp]
    public void SetUp()
    {
        GameObject go = new("SquadPanelUITest", typeof(RectTransform));
        created.Add(go);
        panel = go.AddComponent<SquadPanelUI>();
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

    private static WeaponItemSO Bow(string className = "궁수", Color? color = null)
    {
        UnitClassSO unit = TestSoFactory.UnitClass(className: className);
        if (color.HasValue)
        {
            UnityEditor.SerializedObject obj = new(unit);
            obj.FindProperty("<BodyColor>k__BackingField").colorValue = color.Value;
            obj.ApplyModifiedPropertiesWithoutUndo();
        }
        return TestSoFactory.Weapon(square2, unit, displayName: "활");
    }

    private static PlacedItem Put(GridModel grid, int id, ItemDataSO data, int x, int y)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), 0, data);
        Assert.IsTrue(grid.Place(item));
        return item;
    }

    private static LayoutSnapshot Snapshot(GridModel grid)
    {
        BingoResult bingo = new(new List<BingoLine>(), new List<StatBuff>());
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits), bingo);
    }

    private static RelicItemSO PlusTwoRelic()
    {
        return TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
    }

    //줄
    [Test]
    public void 무기마다_줄이_생기고_문구는_직업명과_인원이다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow("궁수"), 3, 3);
        Put(grid, 2, PlusTwoRelic(), 2, 3);
        Put(grid, 3, Bow("검사"), 0, 0);

        panel.Render(Snapshot(grid));

        Assert.AreEqual(2, panel.RowCount);
        Assert.AreEqual("궁수 ×3", panel.GetRowText(0));
        Assert.AreEqual("검사 ×1", panel.GetRowText(1));
    }

    [Test]
    public void 줄의_색칸은_직업_색이다()
    {
        GridModel grid = new(8, 8);
        Color blue = new(0.3f, 0.55f, 1f, 1f);
        Put(grid, 1, Bow("검사", blue), 3, 3);

        panel.Render(Snapshot(grid));

        Assert.AreEqual(blue, panel.GetRowSwatchColor(0));
    }

    [Test]
    public void 인원_0인_무기도_줄에_표시된다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1)), 2, 3);

        panel.Render(Snapshot(grid));

        Assert.AreEqual("궁수 ×0", panel.GetRowText(0));
    }

    [Test]
    public void 레이아웃이_바뀌면_줄이_갱신되고_중복_생성되지_않는다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        panel.Render(Snapshot(grid));
        int childCount = panel.transform.childCount;

        PlacedItem relic = Put(grid, 2, PlusTwoRelic(), 2, 3);
        panel.Render(Snapshot(grid));
        Assert.AreEqual("궁수 ×3", panel.GetRowText(0));

        grid.Remove(relic.InstanceId);
        panel.Render(Snapshot(grid));

        Assert.AreEqual("궁수 ×1", panel.GetRowText(0));
        Assert.AreEqual(1, panel.RowCount);
        Assert.AreEqual(childCount, panel.transform.childCount);
    }

    [Test]
    public void 무기가_줄어들면_남는_줄은_숨겨진다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        PlacedItem second = Put(grid, 2, Bow("검사"), 0, 0);
        panel.Render(Snapshot(grid));
        Assert.AreEqual(2, panel.RowCount);

        grid.Remove(second.InstanceId);
        panel.Render(Snapshot(grid));

        Assert.AreEqual(1, panel.RowCount);
    }

    //지원·빙고
    [Test]
    public void 지원_아이템_이름이_나열되고_없으면_없음이다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        panel.Render(Snapshot(grid));
        Assert.AreEqual("지원: 없음", panel.SupportMessage);

        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        UnityEditor.SerializedObject obj = new(banner);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = "기수";
        obj.ApplyModifiedPropertiesWithoutUndo();
        Put(grid, 2, banner, 6, 6);
        panel.Render(Snapshot(grid));

        Assert.AreEqual("지원: 기수", panel.SupportMessage);
    }

    [Test]
    public void 빙고_줄_수가_표시된다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        BingoLine line = new(BingoLineType.ROW, 0, new List<Vector2Int>());
        LayoutSnapshot snapshot = new(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits),
            new BingoResult(new List<BingoLine> { line, line }, new List<StatBuff>()));

        panel.Render(snapshot);

        Assert.AreEqual("빙고 2줄", panel.BingoMessage);
    }

    //변화량
    private PlacementPreview PreviewOf(GridModel grid, int draggedId, Vector2Int grabbed, Vector2Int cursor)
    {
        DragSession session = new(Snapshot(grid), draggedId, grabbed);
        return session.Preview(cursor, null, maxUnits, null);
    }

    [Test]
    public void 미리보기를_받으면_변화가_있는_줄에_변화량이_표시된다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, PlusTwoRelic(), 6, 6);
        panel.Render(Snapshot(grid));
        Assert.AreEqual("궁수 ×1", panel.GetRowText(0));

        panel.ShowPreview(PreviewOf(grid, 2, new Vector2Int(6, 6), new Vector2Int(2, 3)));

        StringAssert.Contains("궁수 ×1", panel.GetRowText(0));
        StringAssert.Contains("→ ×3 (+2)", panel.GetRowText(0));
    }

    [Test]
    public void 인원이_줄어드는_미리보기는_음수_부호로_표시된다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, PlusTwoRelic(), 2, 3);
        panel.Render(Snapshot(grid));

        panel.ShowPreview(PreviewOf(grid, 2, new Vector2Int(2, 3), new Vector2Int(6, 6)));

        StringAssert.Contains("→ ×1 (-2)", panel.GetRowText(0));
    }

    [Test]
    public void 널을_받거나_불가_미리보기는_변화량을_지운다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, PlusTwoRelic(), 6, 6);
        panel.Render(Snapshot(grid));
        panel.ShowPreview(PreviewOf(grid, 2, new Vector2Int(6, 6), new Vector2Int(2, 3)));
        StringAssert.Contains("→", panel.GetRowText(0));

        panel.ShowPreview(null);
        Assert.AreEqual("궁수 ×1", panel.GetRowText(0));

        panel.ShowPreview(PreviewOf(grid, 2, new Vector2Int(6, 6), new Vector2Int(-5, 6)));
        Assert.AreEqual("궁수 ×1", panel.GetRowText(0));
    }

    [Test]
    public void 변화가_없는_미리보기는_변화량을_표시하지_않는다()
    {
        GridModel grid = new(8, 8);
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, PlusTwoRelic(), 6, 6);
        panel.Render(Snapshot(grid));

        panel.ShowPreview(PreviewOf(grid, 2, new Vector2Int(6, 6), new Vector2Int(0, 0)));

        Assert.AreEqual("궁수 ×1", panel.GetRowText(0));
    }

    [Test]
    public void SetVisible은_활성_상태를_바꾼다()
    {
        panel.SetVisible(false);
        Assert.IsFalse(panel.gameObject.activeSelf);

        panel.SetVisible(true);
        Assert.IsTrue(panel.gameObject.activeSelf);
    }
}
