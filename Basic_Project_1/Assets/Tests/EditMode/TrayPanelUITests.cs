using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F10a TrayPanelUI 검증. 슬롯 칸 생성, 페이지 나눔, 이름·색 표시, 칸의 아이콘 표시, 빈 슬롯, 갱신 시 중복 없음, 구독 대칭, 표시/숨김을 확인한다.
public class TrayPanelUITests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private TrayPanelUI panel;

    [SetUp]
    public void SetUp()
    {
        panel = TestPrefabs.Instantiate<TrayPanelUI>(TestPrefabs.TrayPanel, created);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        TestDataSystem.Clear();
    }

    private static ItemInstance[] Slots(int capacity, params ItemDataSO[] items)
    {
        ItemInstance[] slots = new ItemInstance[capacity];
        for (int i = 0; i < items.Length; i++) slots[i] = new ItemInstance(i + 1, items[i]);
        return slots;
    }

    private static WeaponItemSO Named(string name)
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name);
    }

    [Test]
    public void 슬롯_칸이_만들어진다()
    {
        panel.Render(Slots(6));

        Assert.AreEqual(6, panel.SlotCount);
        Assert.AreEqual(1, panel.PageCount);
    }

    //한 화면 6칸(기본값) 기준: 18칸 = 6 + 6 + 6
    [Test]
    public void 창고_18칸은_한_화면_칸_수만큼_페이지로_나뉜다()
    {
        ItemInstance[] slots = Slots(18);
        slots[6] = new ItemInstance(50, Named("둘째"));
        slots[17] = new ItemInstance(51, Named("마지막"));
        panel.Render(slots);

        Assert.AreEqual(3, panel.PageCount);
        Assert.AreEqual(6, panel.SlotCount);
        Assert.AreEqual("1 / 3", panel.PageMessage);

        panel.NextPage();
        Assert.AreEqual(1, panel.Page);
        Assert.AreEqual("2 / 3", panel.PageMessage);
        Assert.AreEqual("둘째", panel.GetSlotText(6));

        panel.NextPage();
        Assert.AreEqual(6, panel.SlotCount);
        Assert.AreEqual("마지막", panel.GetSlotText(17));

        panel.NextPage();
        Assert.AreEqual(2, panel.Page);

        panel.PrevPage();
        panel.PrevPage();
        panel.PrevPage();
        Assert.AreEqual(0, panel.Page);
        Assert.AreEqual(6, panel.SlotCount);
    }

    [Test]
    public void 다른_페이지에서는_화면_판정과_강조가_전체_슬롯_번호를_쓴다()
    {
        PlacePanelAtOrigin();
        panel.Render(Slots(18));
        panel.NextPage();

        bool hit = panel.TryGetTargetAtScreenPoint(SlotCenter(3), out DropTarget target);
        panel.SetSourceDim(9);

        Assert.IsTrue(hit);
        Assert.AreEqual(9, target.SlotIndex);
        Assert.IsTrue(panel.IsSlotOverlayVisible(9));
        Assert.AreEqual(0f, panel.GetSlotScreenRect(0).width);
    }

    [Test]
    public void 아이템_이름과_등급_색이_표시되고_빈_슬롯은_비어_있다()
    {
        panel.Render(Slots(7, Named("활")));

        Assert.AreEqual("활", panel.GetSlotText(0));
        Assert.AreEqual(Color.white, panel.GetSlotColor(0));
        Assert.AreEqual(string.Empty, panel.GetSlotText(1));
        Assert.AreNotEqual(Color.white, panel.GetSlotColor(1));
    }

    [Test]
    public void 다시_그려도_칸이_중복_생성되지_않는다()
    {
        panel.Render(Slots(7));
        panel.Render(Slots(7, Named("활")));
        panel.Render(Slots(7));

        Assert.AreEqual(6, panel.SlotCount);
        Assert.AreEqual(string.Empty, panel.GetSlotText(0));
        Assert.AreEqual(6 + 6, panel.transform.childCount); //고정 자식(Backing·Board·Title·PrevButton·PageText·NextButton) + 칸 6
    }

    [Test]
    public void SetVisible은_활성_상태를_바꾼다()
    {
        panel.SetVisible(false);
        Assert.IsFalse(panel.gameObject.activeSelf);

        panel.SetVisible(true);
        Assert.IsTrue(panel.gameObject.activeSelf);
    }

    [Test]
    public void 켜지면_현재_대기_상태로_그리고_이후_변경을_따라간다_끄면_구독이_해제된다()
    {
        GameObject inventoryObject = new("InventoryForTrayPanel");
        created.Add(inventoryObject);
        InventorySystem inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created);
        TestDataSystem.Start(inventory);

        SerializedObject panelSo = new(panel);
        panelSo.FindProperty("inventory").objectReferenceValue = inventory;
        panelSo.ApplyModifiedPropertiesWithoutUndo();

        TestLifecycle.Enable(panel);
        Assert.AreEqual(6, panel.SlotCount);
        Assert.AreEqual(3, panel.PageCount);

        List<ItemDataSO> fillers = new();
        for (int i = 0; i < 64; i++) fillers.Add(Named("채움"));
        inventory.Acquire(TestSoFactory.Specs(fillers));
        inventory.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Named("활") }));
        Assert.AreEqual("활", panel.GetSlotText(0));

        TestLifecycle.Disable(panel);
        inventory.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Named("검") }));
        Assert.AreEqual(string.Empty, panel.GetSlotText(1));
    }

    //화면 좌표 판정·강조 (F10b)
    //패널을 (0,0) 왼쪽 위 기준으로 두면 캔버스 없이도 로컬=화면 좌표로 계산된다
    private void PlacePanelAtOrigin()
    {
        RectTransform rect = (RectTransform)panel.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(311f, 434f);
    }

    //슬롯 i의 중심 화면 좌표(창고 판 그림 기준: 패딩 55, 제목 0, 칸 96×96 정사각형, 간격 20, 2열)
    private static Vector2 SlotCenter(int index)
    {
        float x = 55f + (index % 2) * 116f + 48f;
        float yFromTop = 55f + (index / 2) * 116f + 48f;
        return new Vector2(x, -yFromTop);
    }

    [Test]
    public void 화면_좌표가_슬롯_칸_위면_그_슬롯으로_판정한다()
    {
        PlacePanelAtOrigin();
        panel.Render(Slots(7));

        bool hit = panel.TryGetTargetAtScreenPoint(SlotCenter(3), out DropTarget target);

        Assert.IsTrue(hit);
        Assert.AreEqual(DropTargetType.TRAY_SLOT, target.Type);
        Assert.AreEqual(3, target.SlotIndex);
    }

    [Test]
    public void 칸_밖이거나_패널이_꺼져_있으면_판정이_실패한다()
    {
        PlacePanelAtOrigin();
        panel.Render(Slots(7));

        Assert.IsFalse(panel.TryGetTargetAtScreenPoint(new Vector2(-500f, 500f), out DropTarget outside));
        Assert.AreEqual(DropTargetType.NONE, outside.Type);

        panel.SetVisible(false);
        Assert.IsFalse(panel.TryGetTargetAtScreenPoint(SlotCenter(0), out _));
    }

    [Test]
    public void 놓을_칸_강조는_가능_초록_불가_빨강이다()
    {
        panel.Render(Slots(7));

        panel.SetDropHighlight(DropTarget.TraySlot(2), true);
        Color valid = panel.GetSlotOverlayColor(2);
        panel.SetDropHighlight(DropTarget.TraySlot(2), false);
        Color invalid = panel.GetSlotOverlayColor(2);

        Assert.Greater(valid.g, valid.r);
        Assert.Greater(invalid.r, invalid.g);
        Assert.IsTrue(panel.IsSlotOverlayVisible(2));
        Assert.IsFalse(panel.IsSlotOverlayVisible(1));
    }

    [Test]
    public void 집은_슬롯은_어둡게_표시되고_해제하면_사라진다()
    {
        panel.Render(Slots(7));

        panel.SetSourceDim(4);
        Assert.IsTrue(panel.IsSlotOverlayVisible(4));
        Assert.AreEqual(0f, panel.GetSlotOverlayColor(4).r);

        panel.ClearHighlights();
        Assert.IsFalse(panel.IsSlotOverlayVisible(4));
    }

    //부품을 코드로 붙인 창고 칸. withIcon이 false면 아이콘 칸을 비워 둔다(프리팹 연결 전 상태)
    private TraySlotUI MakeSlot(bool withIcon)
    {
        GameObject slotObject = new("TraySlotForTest", typeof(RectTransform));
        created.Add(slotObject);
        TraySlotUI slot = slotObject.AddComponent<TraySlotUI>();

        SerializedObject so = new(slot);
        so.FindProperty("background").objectReferenceValue = MakePart<Image>(slotObject, "Background");
        so.FindProperty("overlay").objectReferenceValue = MakePart<Image>(slotObject, "Overlay");
        so.FindProperty("label").objectReferenceValue = MakePart<Text>(slotObject, "Label");
        if (withIcon) so.FindProperty("icon").objectReferenceValue = MakePart<Image>(slotObject, "Icon");
        so.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }

    private static T MakePart<T>(GameObject parent, string name) where T : Component
    {
        GameObject part = new(name, typeof(RectTransform), typeof(T));
        part.transform.SetParent(parent.transform, false);
        return part.GetComponent<T>();
    }

    [Test]
    public void 칸은_아이콘이_있으면_아이콘만_보이고_배경은_빈_칸_색_이름은_숨긴다()
    {
        TraySlotUI slot = MakeSlot(true);
        Sprite sprite = TestSoFactory.TestSprite();

        slot.SetContent(Color.red, "불씨", sprite, Color.gray);

        Assert.AreEqual(sprite, slot.IconSprite);
        Assert.AreEqual(Color.gray, slot.BackgroundColor);
        Assert.AreEqual(string.Empty, slot.Label);

        slot.SetContent(Color.red, "활", null, Color.gray);

        Assert.IsNull(slot.IconSprite);
        Assert.AreEqual(Color.red, slot.BackgroundColor);
        Assert.AreEqual("활", slot.Label);
    }

    [Test]
    public void 칸에_아이콘_부품이_연결되지_않았으면_색과_이름으로_표시한다()
    {
        TraySlotUI slot = MakeSlot(false);

        slot.SetContent(Color.red, "불씨", TestSoFactory.TestSprite(), Color.gray);

        Assert.IsNull(slot.IconSprite);
        Assert.AreEqual(Color.red, slot.BackgroundColor);
        Assert.AreEqual("불씨", slot.Label);
    }
}
