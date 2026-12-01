using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F09 WindowSystem 검증. 열기·닫기, 일시정지(timeScale) 저장·복원, 패널 상태 복원, 드래그 취소·입력 게이팅, I/Esc 키 동작을 확인한다.
public class WindowSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private WindowSystem window;
    private InventoryWindowUI inventoryUI;
    private SquadPanelUI squadUI;
    private DragDropSystem drag;
    private InventorySystem inventory;
    private float originalTimeScale;
    private readonly List<bool> toggles = new();

    [SetUp]
    public void SetUp()
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 1f;
        toggles.Clear();

        GameObject inventoryObject = new("InventoryForWindow");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (TestSoFactory.Weapon(square2, TestSoFactory.UnitClass()), new Vector2Int(3, 3), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject dragObject = new("DragForWindow");
        created.Add(dragObject);
        drag = dragObject.AddComponent<DragDropSystem>();
        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("inventory").objectReferenceValue = inventory;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject windowUiObject = new("InventoryWindowForTest");
        created.Add(windowUiObject);
        inventoryUI = windowUiObject.AddComponent<InventoryWindowUI>();

        GameObject squadObject = new("SquadPanelForTest", typeof(RectTransform));
        created.Add(squadObject);
        squadUI = squadObject.AddComponent<SquadPanelUI>();

        GameObject windowObject = new("WindowSystemTest");
        created.Add(windowObject);
        window = windowObject.AddComponent<WindowSystem>();
        SerializedObject windowSo = new(window);
        windowSo.FindProperty("inventoryWindow").objectReferenceValue = inventoryUI;
        windowSo.FindProperty("squadPanel").objectReferenceValue = squadUI;
        windowSo.FindProperty("dragDrop").objectReferenceValue = drag;
        windowSo.ApplyModifiedPropertiesWithoutUndo();

        window.OnInventoryWindowToggled += open => toggles.Add(open);
        inventoryUI.SetVisible(false);
        squadUI.SetVisible(false);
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

    //열기·닫기
    [Test]
    public void 열면_일시정지되고_이벤트와_창이_표시된다()
    {
        window.OpenInventory();

        Assert.IsTrue(window.IsInventoryOpen);
        Assert.AreEqual(0f, Time.timeScale);
        CollectionAssert.AreEqual(new[] { true }, toggles);
        Assert.IsTrue(inventoryUI.gameObject.activeSelf);
        Assert.IsTrue(squadUI.gameObject.activeSelf);
    }

    [Test]
    public void 닫으면_재개되고_이벤트와_창이_숨겨진다()
    {
        window.OpenInventory();

        window.CloseInventory();

        Assert.IsFalse(window.IsInventoryOpen);
        Assert.AreEqual(1f, Time.timeScale);
        CollectionAssert.AreEqual(new[] { true, false }, toggles);
        Assert.IsFalse(inventoryUI.gameObject.activeSelf);
        Assert.IsFalse(squadUI.gameObject.activeSelf);
    }

    [Test]
    public void 이미_열린_창을_다시_열거나_닫힌_창을_다시_닫아도_이벤트가_중복되지_않는다()
    {
        window.CloseInventory();
        window.OpenInventory();
        window.OpenInventory();
        window.CloseInventory();
        window.CloseInventory();

        CollectionAssert.AreEqual(new[] { true, false }, toggles);
    }

    [Test]
    public void ToggleInventory는_열고_닫는다()
    {
        window.ToggleInventory();
        Assert.IsTrue(window.IsInventoryOpen);

        window.ToggleInventory();
        Assert.IsFalse(window.IsInventoryOpen);
    }

    [Test]
    public void 열기_전_timeScale을_저장했다가_닫을_때_복원한다()
    {
        Time.timeScale = 0.5f;

        window.OpenInventory();
        Assert.AreEqual(0f, Time.timeScale);
        window.CloseInventory();

        Assert.AreEqual(0.5f, Time.timeScale);
    }

    //패널 상태
    [Test]
    public void 창이_닫혀_있으면_부대_패널_토글은_무시된다()
    {
        window.ToggleSquadPanel();

        Assert.IsTrue(window.SquadOpen);
        Assert.IsFalse(squadUI.gameObject.activeSelf);
    }

    [Test]
    public void 부대_패널_기본값은_열림이다()
    {
        Assert.IsTrue(window.SquadOpen);
    }

    [Test]
    public void 패널을_닫고_창을_닫았다_열면_패널은_닫힌_채_유지된다()
    {
        window.OpenInventory();
        window.ToggleSquadPanel();
        Assert.IsFalse(window.SquadOpen);
        Assert.IsFalse(squadUI.gameObject.activeSelf);

        window.CloseInventory();
        window.OpenInventory();

        Assert.IsFalse(window.SquadOpen);
        Assert.IsFalse(squadUI.gameObject.activeSelf);
        window.ToggleSquadPanel();
        Assert.IsTrue(squadUI.gameObject.activeSelf);
    }

    [Test]
    public void 패널이_열린_채_창을_닫았다_열면_패널이_복원된다()
    {
        window.OpenInventory();
        window.CloseInventory();
        Assert.IsFalse(squadUI.gameObject.activeSelf);
        Assert.IsTrue(window.SquadOpen);

        window.OpenInventory();

        Assert.IsTrue(squadUI.gameObject.activeSelf);
    }

    //대기 패널 (F10a)
    private TrayPanelUI AttachTrayPanel()
    {
        GameObject trayObject = new("TrayPanelForTest", typeof(RectTransform));
        created.Add(trayObject);
        TrayPanelUI trayUI = trayObject.AddComponent<TrayPanelUI>();
        trayUI.SetVisible(false);

        SerializedObject windowSo = new(window);
        windowSo.FindProperty("trayPanel").objectReferenceValue = trayUI;
        windowSo.ApplyModifiedPropertiesWithoutUndo();
        return trayUI;
    }

    [Test]
    public void 대기_패널_기본값은_열림이다()
    {
        Assert.IsTrue(window.TrayOpen);
    }

    [Test]
    public void 창이_닫혀_있으면_대기_패널_토글은_무시된다()
    {
        TrayPanelUI trayUI = AttachTrayPanel();

        window.ToggleTrayPanel();

        Assert.IsTrue(window.TrayOpen);
        Assert.IsFalse(trayUI.gameObject.activeSelf);
    }

    [Test]
    public void 창을_열면_대기_패널이_보이고_닫으면_숨겨진다()
    {
        TrayPanelUI trayUI = AttachTrayPanel();

        window.OpenInventory();
        Assert.IsTrue(trayUI.gameObject.activeSelf);

        window.CloseInventory();
        Assert.IsFalse(trayUI.gameObject.activeSelf);
    }

    [Test]
    public void 대기_패널을_닫고_창을_닫았다_열면_닫힌_채_유지된다()
    {
        TrayPanelUI trayUI = AttachTrayPanel();
        window.OpenInventory();
        window.ToggleTrayPanel();
        Assert.IsFalse(trayUI.gameObject.activeSelf);

        window.CloseInventory();
        window.OpenInventory();

        Assert.IsFalse(window.TrayOpen);
        Assert.IsFalse(trayUI.gameObject.activeSelf);
    }

    [Test]
    public void 대기_패널_상태는_부대_패널과_독립이다()
    {
        AttachTrayPanel();
        window.OpenInventory();

        window.ToggleTrayPanel();

        Assert.IsFalse(window.TrayOpen);
        Assert.IsTrue(window.SquadOpen);
        Assert.IsTrue(squadUI.gameObject.activeSelf);
    }

    //확인 팝업 (F10b)
    private ConfirmPopupUI AttachPopupAndOpenIt()
    {
        GameObject popupObject = new("PopupForWindow");
        created.Add(popupObject);
        ConfirmPopupUI popup = popupObject.AddComponent<ConfirmPopupUI>();
        popupObject.SetActive(false);

        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("popup").objectReferenceValue = popup;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        popup.Show("?", null);
        return popup;
    }

    [Test]
    public void Esc_키는_확인_팝업이_열려_있으면_팝업만_닫고_창은_유지한다()
    {
        window.OpenInventory();
        ConfirmPopupUI popup = AttachPopupAndOpenIt();

        window.OnEscapeKey();

        Assert.IsFalse(popup.IsOpen);
        Assert.IsTrue(window.IsInventoryOpen);
        Assert.AreEqual(0f, Time.timeScale);
    }

    [Test]
    public void 창을_닫으면_열려_있던_확인_팝업이_취소된다()
    {
        window.OpenInventory();
        ConfirmPopupUI popup = AttachPopupAndOpenIt();

        window.CloseInventory();

        Assert.IsFalse(popup.IsOpen);
    }

    //드래그 연동
    [Test]
    public void 열면_드래그_입력이_켜지고_닫으면_꺼진다()
    {
        drag.SetInputEnabled(false);

        window.OpenInventory();
        Assert.IsTrue(drag.InputEnabled);

        window.CloseInventory();
        Assert.IsFalse(drag.InputEnabled);
    }

    [Test]
    public void 닫을_때_진행_중인_드래그가_취소된다()
    {
        window.OpenInventory();
        drag.BeginDrag(new Vector2Int(3, 3));
        Assert.IsTrue(drag.IsDragging);

        window.CloseInventory();

        Assert.IsFalse(drag.IsDragging);
    }

    //키
    [Test]
    public void I_키는_토글이고_드래그_중이면_취소_후_닫는다()
    {
        window.OnToggleKey();
        Assert.IsTrue(window.IsInventoryOpen);

        drag.BeginDrag(new Vector2Int(3, 3));
        window.OnToggleKey();

        Assert.IsFalse(window.IsInventoryOpen);
        Assert.IsFalse(drag.IsDragging);
    }

    [Test]
    public void Esc_키는_드래그_중이면_드래그만_취소하고_창은_유지한다()
    {
        window.OpenInventory();
        drag.BeginDrag(new Vector2Int(3, 3));

        window.OnEscapeKey();

        Assert.IsFalse(drag.IsDragging);
        Assert.IsTrue(window.IsInventoryOpen);
        Assert.AreEqual(0f, Time.timeScale);
    }

    [Test]
    public void Esc_키는_드래그가_없으면_창을_닫는다()
    {
        window.OpenInventory();

        window.OnEscapeKey();

        Assert.IsFalse(window.IsInventoryOpen);
    }

    [Test]
    public void Esc_키는_창이_닫혀_있으면_무시된다()
    {
        window.OnEscapeKey();

        Assert.IsFalse(window.IsInventoryOpen);
        Assert.AreEqual(0, toggles.Count);
    }

    //일시정지 중 반영
    [Test]
    public void 일시정지_중에도_배치를_바꾸면_스냅샷과_인원이_즉시_갱신된다()
    {
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (TestSoFactory.Weapon(square2, TestSoFactory.UnitClass()), new Vector2Int(3, 3), 0),
            (relic, new Vector2Int(6, 6), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        window.OpenInventory();
        Assert.AreEqual(0f, Time.timeScale);
        Assert.AreEqual(1, inventory.Current.Synergy.Get(1).Headcount);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 3), 0));

        Assert.AreEqual(3, inventory.Current.Synergy.Get(1).Headcount);
        Assert.AreEqual(0f, Time.timeScale);
    }
}
