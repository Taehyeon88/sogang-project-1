using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F12 화면 좌표 판정 검증. 격자 아이템·대기 슬롯·부대 패널 줄의 화면 사각형과 마우스 위치 판정, 부대 줄 강조 바를 확인한다(UI를 월드 원점에 두면 화면 좌표 = 월드 좌표).
public class HoverHitTests
{
    private const float delta = 0.01f;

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

    //왼쪽 위 기준으로 월드 원점에 놓아 자식의 좌표를 계산하기 쉽게 만든다
    private static void PlaceAtOrigin(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    //격자
    [Test]
    public void 격자_아이템의_화면_사각형은_점유_셀을_감싼다()
    {
        GameObject gridObject = new("GridForHit", typeof(RectTransform));
        created.Add(gridObject);
        GridUI gridUI = gridObject.AddComponent<GridUI>();
        gridUI.Initialize(8, 8);
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
        PlacedItem item = new(1, new ItemShape(bow.ShapeCells), new Vector2Int(3, 3), 0, bow);

        Rect rect = gridUI.GetItemScreenRect(item);

        //셀 (3,3)~(4,4): 피치 84, 셀 80, 격자 중심이 원점이므로 −82 ~ 82
        Assert.AreEqual(-82f, rect.xMin, delta);
        Assert.AreEqual(82f, rect.xMax, delta);
        Assert.AreEqual(-82f, rect.yMin, delta);
        Assert.AreEqual(82f, rect.yMax, delta);
    }

    //대기 슬롯
    [Test]
    public void 대기_슬롯의_화면_사각형을_돌려주고_범위_밖은_빈_사각형이다()
    {
        GameObject panelObject = new("TrayForHit", typeof(RectTransform));
        created.Add(panelObject);
        TrayPanelUI panel = panelObject.AddComponent<TrayPanelUI>();
        PlaceAtOrigin((RectTransform)panelObject.transform, new Vector2(330f, 400f));
        panel.Render(new ItemInstance[7]);

        Rect rect = panel.GetSlotScreenRect(0);

        Assert.AreEqual(20f, rect.xMin, delta);
        Assert.AreEqual(160f, rect.xMax, delta);
        Assert.AreEqual(-140f, rect.yMin, delta);
        Assert.AreEqual(-70f, rect.yMax, delta);
        Assert.AreEqual(0f, panel.GetSlotScreenRect(99).width);
    }

    //부대 패널
    private SquadPanelUI MakeSquadPanel(out LayoutSnapshot snapshot)
    {
        GameObject panelObject = new("SquadForHit", typeof(RectTransform));
        created.Add(panelObject);
        SquadPanelUI panel = panelObject.AddComponent<SquadPanelUI>();
        PlaceAtOrigin((RectTransform)panelObject.transform, new Vector2(440f, 500f));

        GridModel grid = new(8, 8);
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(className: "궁수"), displayName: "활");
        WeaponItemSO sword = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(className: "검사"), displayName: "검");
        grid.Place(new PlacedItem(1, new ItemShape(bow.ShapeCells), new Vector2Int(3, 3), 0, bow));
        grid.Place(new PlacedItem(2, new ItemShape(sword.ShapeCells), new Vector2Int(0, 0), 0, sword));
        BingoResult bingo = new(new List<BingoLine>(), new List<StatBuff>());
        snapshot = new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid, 4), bingo);
        panel.Render(snapshot);
        return panel;
    }

    [Test]
    public void 부대_패널_줄_위의_좌표는_그_줄의_무기로_판정된다()
    {
        SquadPanelUI panel = MakeSquadPanel(out _);

        //첫 줄: x 58~418, y −116~−70 / 둘째 줄: y −162~−116
        Assert.IsTrue(panel.TryGetWeaponAtScreenPoint(new Vector2(100f, -90f), out int firstId, out Rect firstRect));
        Assert.IsTrue(panel.TryGetWeaponAtScreenPoint(new Vector2(100f, -140f), out int secondId, out _));

        Assert.AreNotEqual(firstId, secondId);
        Assert.AreEqual(58f, firstRect.xMin, delta);
        Assert.AreEqual(-70f, firstRect.yMax, delta);
    }

    [Test]
    public void 줄_밖이거나_패널이_꺼져_있으면_판정이_실패한다()
    {
        SquadPanelUI panel = MakeSquadPanel(out _);

        Assert.IsFalse(panel.TryGetWeaponAtScreenPoint(new Vector2(100f, 300f), out int weaponId, out _));
        Assert.AreEqual(-1, weaponId);

        panel.SetVisible(false);
        Assert.IsFalse(panel.TryGetWeaponAtScreenPoint(new Vector2(100f, -90f), out _, out _));
    }

    [Test]
    public void 호버_강조는_해당_무기_줄의_바만_켠다()
    {
        SquadPanelUI panel = MakeSquadPanel(out LayoutSnapshot snapshot);
        int firstWeaponId = snapshot.Synergy.Weapons[0].Weapon.InstanceId;

        panel.SetHighlightedWeapon(firstWeaponId);

        Assert.IsTrue(panel.IsRowHighlighted(0));
        Assert.IsFalse(panel.IsRowHighlighted(1));

        panel.SetHighlightedWeapon(-1);
        Assert.IsFalse(panel.IsRowHighlighted(0));
    }

    [Test]
    public void 호버_이벤트로_부대_줄_강조가_켜지고_대기_슬롯이면_꺼진다()
    {
        SquadPanelUI panel = MakeSquadPanel(out LayoutSnapshot snapshot);
        GameObject highlightObject = new("HighlightForSquadPanel");
        created.Add(highlightObject);
        HighlightSystem highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject so = new(panel);
        so.FindProperty("highlightSystem").objectReferenceValue = highlight;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(panel);
        int firstWeaponId = snapshot.Synergy.Weapons[0].Weapon.InstanceId;

        highlight.SetHover(HoverTarget.GridItem(firstWeaponId, new Rect(0f, 0f, 1f, 1f)));
        Assert.IsTrue(panel.IsRowHighlighted(0));

        highlight.SetHover(HoverTarget.TrayItem(0, new Rect(0f, 0f, 1f, 1f)));
        Assert.IsFalse(panel.IsRowHighlighted(0));

        TestLifecycle.Disable(panel);
        highlight.SetHover(HoverTarget.GridItem(firstWeaponId, new Rect(0f, 0f, 1f, 1f)));
        Assert.IsFalse(panel.IsRowHighlighted(0));
    }
}
