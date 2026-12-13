using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 '빙고 n줄' 글자 호버 검증. HoverTarget.BingoLabel 팩토리, SquadPanelUI의 글자 영역 판정, HighlightSystem.Resolve가 BINGO_LABEL을 돌려주는지(부대 줄이 우선, 밖은 없음)를 확인한다.
public class BingoLabelHoverTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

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

    //HoverHitTests와 같은 배치: 월드 원점 왼쪽 위에 두고 무기 줄 2개. 줄 둘이면 빙고 글자는 x 20~420, y −274~−238
    private SquadPanelUI MakePanel()
    {
        SquadPanelUI panel = TestPrefabs.Instantiate<SquadPanelUI>(TestPrefabs.SquadPanel, created);
        RectTransform rect = (RectTransform)panel.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(510f, 550f);

        GridModel grid = new(8, 8);
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(className: "궁수"), displayName: "활");
        WeaponItemSO sword = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(className: "검사"), displayName: "검");
        grid.Place(new PlacedItem(1, new ItemShape(bow.ShapeCells), new Vector2Int(3, 3), 0, bow));
        grid.Place(new PlacedItem(2, new ItemShape(sword.ShapeCells), new Vector2Int(0, 0), 0, sword));
        BingoResult bingo = new(new List<BingoLine>(), new List<StatBuff>());
        panel.Render(new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid), bingo));
        return panel;
    }

    [Test]
    public void BingoLabel은_종류만_담고_ID와_슬롯이_없다()
    {
        HoverTarget label = HoverTarget.BingoLabel(new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(HoverTargetType.BINGO_LABEL, label.Type);
        Assert.AreEqual(-1, label.InstanceId);
        Assert.AreEqual(-1, label.HighlightId);
        Assert.IsFalse(label.IsNone);
        Assert.IsTrue(label.IsSameTarget(HoverTarget.BingoLabel(new Rect(5f, 5f, 1f, 1f))));
        Assert.IsFalse(label.IsSameTarget(HoverTarget.None));
    }

    [Test]
    public void 부대_패널은_빙고_글자_위의_좌표만_참으로_판정한다()
    {
        SquadPanelUI panel = MakePanel();

        Assert.IsTrue(panel.TryGetBingoLabelAtScreenPoint(new Vector2(100f, -310f), out Rect labelRect));
        Assert.AreEqual(58f, labelRect.xMin, 0.01f);
        Assert.AreEqual(-292f, labelRect.yMax, 0.01f);
        Assert.IsFalse(panel.TryGetBingoLabelAtScreenPoint(new Vector2(120f, -147f), out _));

        panel.SetVisible(false);
        Assert.IsFalse(panel.TryGetBingoLabelAtScreenPoint(new Vector2(100f, -310f), out _));
    }

    [Test]
    public void Resolve는_빙고_글자_위면_BINGO_LABEL이고_부대_줄이_우선하며_밖은_없음이다()
    {
        SquadPanelUI panel = MakePanel();
        GameObject highlightObject = new("HighlightForBingoLabel");
        created.Add(highlightObject);
        HighlightSystem highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject so = new(highlight);
        so.FindProperty("squadPanel").objectReferenceValue = panel;
        so.ApplyModifiedPropertiesWithoutUndo();

        HoverTarget label = highlight.Resolve(new Vector2(100f, -310f));
        HoverTarget row = highlight.Resolve(new Vector2(120f, -147f));
        HoverTarget none = highlight.Resolve(new Vector2(100f, -400f));

        Assert.AreEqual(HoverTargetType.BINGO_LABEL, label.Type);
        Assert.Greater(label.ScreenRect.width, 0f);
        Assert.AreEqual(HoverTargetType.SQUAD_ROW, row.Type);
        Assert.IsTrue(none.IsNone);
    }
}
