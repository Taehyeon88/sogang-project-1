using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F12 PopupSystem 검증. 호버 지연 후 표시, 대상 변경 시 타이머 리셋, 우클릭 고정·대체·해제, 드래그·창 닫힘 처리, 레이아웃 변경 시 내용 갱신, 대기 슬롯 팝업을 확인한다.
public class PopupSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private WindowSystem window;
    private DragDropSystem drag;
    private HighlightSystem highlight;
    private PopupSystem popupSystem;
    private ItemPopupUI hoverPopup;
    private ItemPopupUI pinnedPopup;
    private float originalTimeScale;

    [SetUp]
    public void SetUp()
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 1f;

        UnitClassSO archer = TestSoFactory.UnitClass(className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        Rename(relic, "양육");
        Rename(banner, "기수");

        GameObject inventoryObject = new("InventoryForPopup");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.FindProperty("balance").objectReferenceValue = balance;
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0), (relic, new Vector2Int(6, 6), 0), (banner, new Vector2Int(0, 0), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();
        inventory.MoveToTray(3);

        GameObject dragObject = new("DragForPopup");
        created.Add(dragObject);
        drag = dragObject.AddComponent<DragDropSystem>();
        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("inventory").objectReferenceValue = inventory;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject windowObject = new("WindowForPopup");
        created.Add(windowObject);
        window = windowObject.AddComponent<WindowSystem>();

        GameObject highlightObject = new("HighlightForPopup");
        created.Add(highlightObject);
        highlight = highlightObject.AddComponent<HighlightSystem>();

        hoverPopup = MakePopup("HoverPopup");
        pinnedPopup = MakePopup("PinnedPopup");

        GameObject popupObject = new("PopupSystemTest");
        created.Add(popupObject);
        popupSystem = popupObject.AddComponent<PopupSystem>();
        SerializedObject popupSo = new(popupSystem);
        popupSo.FindProperty("highlight").objectReferenceValue = highlight;
        popupSo.FindProperty("inventory").objectReferenceValue = inventory;
        popupSo.FindProperty("dragDrop").objectReferenceValue = drag;
        popupSo.FindProperty("window").objectReferenceValue = window;
        popupSo.FindProperty("balance").objectReferenceValue = balance;
        popupSo.FindProperty("hoverPopup").objectReferenceValue = hoverPopup;
        popupSo.FindProperty("pinnedPopup").objectReferenceValue = pinnedPopup;
        popupSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(popupSystem);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = originalTimeScale;
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private static void Rename(ItemDataSO item, string name)
    {
        SerializedObject obj = new(item);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = name;
        obj.ApplyModifiedPropertiesWithoutUndo();
    }

    private ItemPopupUI MakePopup(string name)
    {
        GameObject textObject = new(name + "Text", typeof(RectTransform), typeof(Text));
        created.Add(textObject);

        GameObject popupObject = new(name, typeof(RectTransform));
        created.Add(popupObject);
        ItemPopupUI popup = popupObject.AddComponent<ItemPopupUI>();
        SerializedObject so = new(popup);
        so.FindProperty("bodyText").objectReferenceValue = textObject.GetComponent<Text>();
        so.ApplyModifiedPropertiesWithoutUndo();
        popup.Hide();
        return popup;
    }

    //지연
    [Test]
    public void 호버_지연이_지나야_팝업이_표시된다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));

        popupSystem.Tick(0.2f);
        Assert.IsFalse(hoverPopup.IsVisible);

        popupSystem.Tick(0.2f);
        Assert.IsTrue(hoverPopup.IsVisible);
        Assert.IsTrue(popupSystem.IsHoverPopupVisible);
        StringAssert.Contains("활", hoverPopup.BodyText);
    }

    [Test]
    public void 지연_도중에_벗어나면_표시되지_않고_표시된_뒤_벗어나면_숨겨진다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.2f);
        highlight.SetHover(HoverTarget.None);
        popupSystem.Tick(1f);
        Assert.IsFalse(hoverPopup.IsVisible);

        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        Assert.IsTrue(hoverPopup.IsVisible);

        highlight.SetHover(HoverTarget.None);
        Assert.IsFalse(hoverPopup.IsVisible);
    }

    [Test]
    public void 다른_대상으로_바뀌면_타이머가_다시_시작된다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.25f);
        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.25f);
        Assert.IsFalse(hoverPopup.IsVisible);

        popupSystem.Tick(0.1f);
        Assert.IsTrue(hoverPopup.IsVisible);
        StringAssert.Contains("양육", hoverPopup.BodyText);
    }

    [Test]
    public void 대기_슬롯_아이템_팝업은_대기_중_문구를_보여_준다()
    {
        highlight.SetHover(HoverTarget.TrayItem(0, rect));

        popupSystem.Tick(0.4f);

        Assert.IsTrue(hoverPopup.IsVisible);
        StringAssert.Contains("대기 중", hoverPopup.BodyText);
        StringAssert.Contains("기수", hoverPopup.BodyText);
    }

    [Test]
    public void 유닛과_부대_줄_대상은_원본_무기의_팝업을_보여_준다()
    {
        highlight.SetHover(HoverTarget.Unit(1, rect));
        popupSystem.Tick(0.4f);
        StringAssert.Contains("활", hoverPopup.BodyText);

        highlight.SetHover(HoverTarget.SquadRow(1, rect));
        popupSystem.Tick(0.4f);
        StringAssert.Contains("활", hoverPopup.BodyText);
    }

    //고정
    [Test]
    public void 우클릭하면_호버_팝업이_고정되고_호버_팝업은_사라진다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);

        popupSystem.OnRightClick();

        Assert.IsTrue(popupSystem.IsPinned);
        Assert.IsTrue(pinnedPopup.IsPinned);
        StringAssert.Contains("(고정)", pinnedPopup.BodyText);
        Assert.IsFalse(hoverPopup.IsVisible);
    }

    [Test]
    public void 고정한_뒤_다른_아이템을_호버하면_두_팝업이_동시에_뜬다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();

        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.4f);

        Assert.IsTrue(pinnedPopup.IsVisible);
        Assert.IsTrue(hoverPopup.IsVisible);
        StringAssert.Contains("활", pinnedPopup.BodyText);
        StringAssert.Contains("양육", hoverPopup.BodyText);
    }

    [Test]
    public void 새로_고정하면_이전_고정이_대체된다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();
        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.4f);

        popupSystem.OnRightClick();

        StringAssert.Contains("양육", pinnedPopup.BodyText);
        Assert.AreEqual(2, popupSystem.PinnedTarget.InstanceId);
    }

    [Test]
    public void 호버_팝업이_없을_때_우클릭하면_고정이_해제된다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();
        highlight.SetHover(HoverTarget.None);

        popupSystem.OnRightClick();

        Assert.IsFalse(popupSystem.IsPinned);
        Assert.IsFalse(pinnedPopup.IsVisible);
    }

    //숨김·갱신
    [Test]
    public void 드래그를_시작하면_호버_팝업은_숨겨지고_고정은_유지된다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();
        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.4f);

        drag.BeginDrag(new Vector2Int(6, 6));

        Assert.IsFalse(hoverPopup.IsVisible);
        Assert.IsTrue(pinnedPopup.IsVisible);
    }

    [Test]
    public void 창을_닫으면_호버와_고정_팝업이_모두_닫힌다()
    {
        window.OpenInventory();
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();
        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.4f);

        window.CloseInventory();

        Assert.IsFalse(hoverPopup.IsVisible);
        Assert.IsFalse(pinnedPopup.IsVisible);
        Assert.IsFalse(popupSystem.IsPinned);
    }

    [Test]
    public void 레이아웃이_바뀌면_고정_팝업의_내용이_다시_만들어진다()
    {
        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();
        StringAssert.Contains("부대원 1명 활성화", pinnedPopup.BodyText);

        inventory.TryMove(2, new Vector2Int(2, 3), 0);

        StringAssert.Contains("부대원 3명 활성화", pinnedPopup.BodyText);
    }

    [Test]
    public void 대상_아이템이_사라지면_고정_팝업이_닫힌다()
    {
        highlight.SetHover(HoverTarget.GridItem(2, rect));
        popupSystem.Tick(0.4f);
        popupSystem.OnRightClick();

        inventory.DiscardFromGrid(2);

        Assert.IsFalse(pinnedPopup.IsVisible);
        Assert.IsFalse(popupSystem.IsPinned);
    }

    [Test]
    public void 비활성화하면_구독이_해제된다()
    {
        TestLifecycle.Disable(popupSystem);

        highlight.SetHover(HoverTarget.GridItem(1, rect));
        popupSystem.Tick(1f);

        Assert.IsFalse(hoverPopup.IsVisible);
    }
}
