using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F06 DragDropSystem 검증. 집기·커서 이동·회전·놓기·취소의 상태 전환과 이벤트 발행을 확인한다(입력 폴링 대신 공개 메서드 호출).
public class DragDropSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Vector2Int[] bar2 = { new Vector2Int(0, 0), new Vector2Int(0, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private DragDropSystem drag;
    private readonly List<bool> stateEvents = new();
    private readonly List<PlacementPreview> previewEvents = new();

    [SetUp]
    public void SetUp()
    {
        stateEvents.Clear();
        previewEvents.Clear();

        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
        WeaponItemSO bar = TestSoFactory.Weapon(bar2, TestSoFactory.UnitClass());
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        StartingLayoutSO layout = TestSoFactory.StartingLayout(
            (bow, new Vector2Int(3, 3), 0),
            (relic, new Vector2Int(6, 6), 0),
            (bar, new Vector2Int(0, 0), 0));

        GameObject inventoryObject = new("InventoryForDrag");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, startingLayout: layout);
        TestDataSystem.Start(inventory);

        GameObject dragObject = new("DragDropForTest");
        created.Add(dragObject);
        drag = dragObject.AddComponent<DragDropSystem>();
        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("inventory").objectReferenceValue = inventory;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        drag.OnDragStateChanged += state => stateEvents.Add(state);
        drag.OnPreviewChanged += preview => previewEvents.Add(preview);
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

    [Test]
    public void 빈_칸에서_집으면_무시한다()
    {
        Assert.IsFalse(drag.BeginDrag(new Vector2Int(7, 0)));

        Assert.IsFalse(drag.IsDragging);
        Assert.AreEqual(0, stateEvents.Count);
        Assert.AreEqual(0, previewEvents.Count);
    }

    [Test]
    public void 아이템을_집으면_드래그가_시작되고_미리보기가_발행된다()
    {
        Assert.IsTrue(drag.BeginDrag(new Vector2Int(3, 3)));

        Assert.IsTrue(drag.IsDragging);
        CollectionAssert.AreEqual(new[] { true }, stateEvents);
        Assert.AreEqual(1, previewEvents.Count);
        Assert.IsNotNull(previewEvents[0]);
        Assert.AreEqual(1, previewEvents[0].Original.InstanceId);
    }

    [Test]
    public void 이미_드래그_중이면_다시_집을_수_없다()
    {
        drag.BeginDrag(new Vector2Int(3, 3));

        Assert.IsFalse(drag.BeginDrag(new Vector2Int(6, 6)));
        Assert.AreEqual(1, stateEvents.Count);
    }

    [Test]
    public void 커서가_다른_셀로_가면_미리보기를_발행하고_같은_셀이면_발행하지_않는다()
    {
        drag.BeginDrag(new Vector2Int(3, 3));
        previewEvents.Clear();

        drag.MoveCursor(new Vector2Int(3, 3));
        Assert.AreEqual(0, previewEvents.Count);

        drag.MoveCursor(new Vector2Int(5, 5));
        Assert.AreEqual(1, previewEvents.Count);

        drag.MoveCursor(new Vector2Int(5, 5));
        Assert.AreEqual(1, previewEvents.Count);
    }

    [Test]
    public void 드래그_중이_아니면_커서_이동과_회전은_무시된다()
    {
        drag.MoveCursor(new Vector2Int(5, 5));
        drag.Rotate();

        Assert.AreEqual(0, previewEvents.Count);
    }

    [Test]
    public void 회전하면_후보_회전이_바뀌어_미리보기를_발행한다()
    {
        drag.BeginDrag(new Vector2Int(0, 0));
        previewEvents.Clear();

        drag.Rotate();

        Assert.AreEqual(1, previewEvents.Count);
        Assert.AreEqual(1, previewEvents[0].Candidate.Rotation);
    }

    [Test]
    public void 유효한_위치에서_놓으면_이동하고_드래그가_끝난다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(2, 3));

        bool moved = drag.Confirm();

        Assert.IsTrue(moved);
        Assert.IsFalse(drag.IsDragging);
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(2, 3)).InstanceId);
        Assert.AreEqual(3, inventory.Current.Synergy.Get(1).Headcount);
        Assert.IsFalse(stateEvents[stateEvents.Count - 1]);
        Assert.IsNull(previewEvents[previewEvents.Count - 1]);
    }

    [Test]
    public void 불가한_위치에서_놓으면_원위치하고_드래그가_끝난다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(-3, 6));

        bool moved = drag.Confirm();

        Assert.IsFalse(moved);
        Assert.IsFalse(drag.IsDragging);
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)).InstanceId);
    }

    [Test]
    public void 다른_아이템_위에_놓으면_교체하고_밀려난_아이템은_대기_슬롯으로_간다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(3, 3));

        PlacementPreview preview = previewEvents[previewEvents.Count - 1];
        Assert.AreEqual(PlaceCheckType.REPLACE, preview.Type);
        Assert.IsTrue(preview.CanDrop);

        Assert.IsTrue(drag.Confirm());
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(3, 3)).InstanceId);
        Assert.IsNull(inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)));
        Assert.IsNull(inventory.Current.Grid.GetItemAt(new Vector2Int(4, 4)));
        Assert.AreEqual(1, inventory.TrayCount);
    }

    [Test]
    public void 취소하면_아무것도_바뀌지_않고_드래그가_끝난다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(2, 3));
        int layoutEvents = 0;
        inventory.OnLayoutChanged += _ => layoutEvents++;

        drag.Cancel();

        Assert.IsFalse(drag.IsDragging);
        Assert.AreEqual(0, layoutEvents);
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)).InstanceId);
        Assert.IsFalse(stateEvents[stateEvents.Count - 1]);
        Assert.IsNull(previewEvents[previewEvents.Count - 1]);
    }

    [Test]
    public void 회전한_채_놓으면_회전이_반영된다()
    {
        drag.BeginDrag(new Vector2Int(0, 0));
        drag.Rotate();
        drag.MoveCursor(new Vector2Int(0, 5));

        Assert.IsTrue(drag.Confirm());

        PlacedItem item = inventory.Current.Grid.GetItemAt(new Vector2Int(0, 5));
        Assert.AreEqual(3, item.InstanceId);
        Assert.AreEqual(1, item.Rotation);
    }

    [Test]
    public void 입력은_기본적으로_켜져_있고_SetInputEnabled로_바꿀_수_있다()
    {
        Assert.IsTrue(drag.InputEnabled);

        drag.SetInputEnabled(false);
        Assert.IsFalse(drag.InputEnabled);

        drag.SetInputEnabled(true);
        Assert.IsTrue(drag.InputEnabled);
    }

    [Test]
    public void 입력을_꺼도_공개_메서드로는_드래그할_수_있다()
    {
        drag.SetInputEnabled(false);

        Assert.IsTrue(drag.BeginDrag(new Vector2Int(3, 3)));
        drag.MoveCursor(new Vector2Int(0, 6));
        Assert.IsTrue(drag.Confirm());
    }

    //대기 슬롯·교체 (F10b). 시작 배치: InstanceId 1 = 활(3,3), 2 = 유물(6,6), 3 = 막대(0,0)
    private ConfirmPopupUI AttachPopup()
    {
        GameObject popupObject = new("PopupForDrag");
        created.Add(popupObject);
        ConfirmPopupUI popup = popupObject.AddComponent<ConfirmPopupUI>();
        popupObject.SetActive(false);

        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("popup").objectReferenceValue = popup;
        dragSo.ApplyModifiedPropertiesWithoutUndo();
        return popup;
    }

    //격자를 가득 채우고 대기 슬롯도 가득 채운다(시작 아이템은 그대로)
    private void FillGridAndTray()
    {
        WeaponItemSO filler = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        List<ItemDataSO> items = new();
        for (int i = 0; i < 100; i++) items.Add(filler);
        inventory.Acquire(TestSoFactory.Specs(items));
    }

    [Test]
    public void 대기_슬롯_아이템을_집어_격자_빈칸에_놓으면_배치된다()
    {
        inventory.MoveToTray(3);

        Assert.IsTrue(drag.BeginDragFromTray(0));
        Assert.IsTrue(drag.IsDragging);
        Assert.AreEqual(0, drag.SourceSlotIndex);
        drag.MoveCursor(new Vector2Int(0, 5));

        Assert.IsTrue(drag.Confirm());
        Assert.IsNotNull(inventory.Current.Grid.GetItemAt(new Vector2Int(0, 5)));
        Assert.AreEqual(0, inventory.TrayCount);
        Assert.IsFalse(drag.IsDragging);
    }

    [Test]
    public void 빈_대기_슬롯이나_범위_밖은_집을_수_없다()
    {
        Assert.IsFalse(drag.BeginDragFromTray(0));
        Assert.IsFalse(drag.BeginDragFromTray(-1));
        Assert.IsFalse(drag.BeginDragFromTray(99));
        Assert.IsFalse(drag.IsDragging);
    }

    [Test]
    public void 대기_출신이_아이템_위에_놓으면_교체하고_밀려난_아이템이_그_슬롯으로_간다()
    {
        inventory.MoveToTray(3);
        drag.BeginDragFromTray(0);
        drag.MoveCursor(new Vector2Int(3, 3));

        Assert.IsTrue(drag.Confirm());

        Assert.IsNull(inventory.Current.Grid.GetItemAt(new Vector2Int(4, 4)));
        Assert.AreEqual(1, inventory.TrayCount);
        Assert.AreEqual(4, inventory.TrayItems[0].Data.ShapeCells.Count);
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(3, 3)).Data.ShapeCells.Count);
    }

    [Test]
    public void 격자_아이템을_대기_슬롯_칸에_놓으면_대기로_돌아간다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveToTraySlot(0);

        Assert.IsTrue(drag.Confirm());

        Assert.IsNull(inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)));
        Assert.AreEqual(1, inventory.TrayCount);
    }

    [Test]
    public void 대기가_가득_차면_격자_출신은_대기_칸과_교체_모두_거부된다()
    {
        FillGridAndTray();
        Assert.AreEqual(18, inventory.TrayCount);

        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveToTraySlot(0);
        Assert.IsFalse(drag.Confirm());
        Assert.IsNotNull(inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)));

        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(3, 3));
        Assert.IsFalse(previewEvents[previewEvents.Count - 1].CanDrop);
        Assert.IsFalse(drag.Confirm());
        Assert.AreEqual(1, inventory.Current.Grid.GetItemAt(new Vector2Int(3, 3)).InstanceId);
        Assert.AreEqual(18, inventory.TrayCount);
    }

    [Test]
    public void 대기에서_집어_대기_칸에_놓으면_아무_일도_없다()
    {
        inventory.MoveToTray(3);
        drag.BeginDragFromTray(0);
        drag.MoveToTraySlot(1);

        Assert.IsFalse(drag.Confirm());

        Assert.AreEqual(1, inventory.TrayCount);
        Assert.IsNotNull(inventory.TrayItems[0]);
        Assert.IsFalse(drag.IsDragging);
    }

    [Test]
    public void Cancel은_열려_있는_확인_팝업도_닫는다()
    {
        ConfirmPopupUI popup = AttachPopup();
        popup.Show("?", null);
        Assert.IsTrue(drag.IsConfirmOpen);

        drag.Cancel();

        Assert.IsFalse(popup.IsOpen);
        Assert.IsFalse(drag.IsConfirmOpen);
    }

    [Test]
    public void 설정_창이_열려_있는_동안만_IsSettingsOpen이_참이다()
    {
        GameObject settingsObject = new("SettingsForDrag");
        created.Add(settingsObject);
        SettingsWindowUI settings = settingsObject.AddComponent<SettingsWindowUI>();
        SerializedObject dragSo = new(drag);
        dragSo.FindProperty("settingsWindow").objectReferenceValue = settings;
        dragSo.ApplyModifiedPropertiesWithoutUndo();

        Assert.IsTrue(drag.IsSettingsOpen);

        settingsObject.SetActive(false);
        Assert.IsFalse(drag.IsSettingsOpen);
    }

    [Test]
    public void 놓을_곳이_바뀌면_대상_이벤트가_발행된다()
    {
        List<(DropTarget target, bool valid)> events = new();
        drag.OnDropTargetChanged += (t, valid) => events.Add((t, valid));
        drag.BeginDrag(new Vector2Int(6, 6));
        events.Clear();

        drag.MoveToNone();
        drag.MoveToTraySlot(2);
        drag.MoveToNone();

        Assert.AreEqual(3, events.Count);
        Assert.AreEqual(DropTargetType.NONE, events[0].target.Type);
        Assert.IsFalse(events[0].valid);
        Assert.AreEqual(DropTargetType.TRAY_SLOT, events[1].target.Type);
        Assert.AreEqual(2, events[1].target.SlotIndex);
        Assert.IsTrue(events[1].valid);

        drag.MoveToNone();
        Assert.AreEqual(3, events.Count);
    }

    [Test]
    public void 대기_출신이_대기_칸_위에_있으면_유효하지_않다고_알린다()
    {
        inventory.MoveToTray(3);
        List<(DropTarget target, bool valid)> events = new();
        drag.OnDropTargetChanged += (t, valid) => events.Add((t, valid));
        drag.BeginDragFromTray(0);

        drag.MoveToTraySlot(1);

        Assert.IsFalse(events[events.Count - 1].valid);
    }

    [Test]
    public void 대기_칸_위에서는_격자_오버레이를_숨기는_null_미리보기를_발행한다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));

        drag.MoveToTraySlot(0);

        Assert.IsNull(previewEvents[previewEvents.Count - 1]);
    }

    //창이 열려도 전투가 계속되므로, 드래그 중 회수 등으로 격자가 바뀔 수 있다
    //1칸 아이템이 자동 배치될 칸(획득 전 격자 기준)
    private Vector2Int NextAutoPlaceCell()
    {
        Assert.IsTrue(AutoPlacer.TryFind(inventory.Current.Grid, new ItemShape(cell1), out AutoPlacement placement));
        return placement.Position;
    }

    private void AcquireOneCell()
    {
        inventory.Acquire(TestSoFactory.Specs(new ItemDataSO[] { TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass()) }));
    }

    [Test]
    public void 드래그_중_획득으로_목표_칸이_차면_드래그를_유지한_채_새_격자로_미리보기를_다시_낸다()
    {
        TestLifecycle.Enable(drag);
        Vector2Int cell = NextAutoPlaceCell();
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(cell);
        Assert.AreEqual(PlaceCheckType.VALID, previewEvents[previewEvents.Count - 1].Type);
        previewEvents.Clear();

        AcquireOneCell();

        Assert.IsTrue(drag.IsDragging);
        Assert.AreEqual(1, previewEvents.Count);
        Assert.AreEqual(PlaceCheckType.REPLACE, previewEvents[0].Type);
        Assert.AreEqual(cell, previewEvents[0].Candidate.Position);
    }

    [Test]
    public void 대기_출신_드래그도_획득_후_유지된다()
    {
        TestLifecycle.Enable(drag);
        inventory.MoveToTray(3);
        ItemInstance trayItem = inventory.TrayItems[0];
        drag.BeginDragFromTray(0);
        drag.MoveCursor(new Vector2Int(7, 7));
        previewEvents.Clear();

        AcquireOneCell();

        Assert.IsTrue(drag.IsDragging);
        Assert.AreEqual(1, previewEvents.Count);
        Assert.AreSame(trayItem, previewEvents[0].Original.Item);
    }

    [Test]
    public void 구독_중에도_자기_드롭은_미리보기를_다시_내지_않고_드래그를_끝낸다()
    {
        TestLifecycle.Enable(drag);
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(7, 0));

        Assert.IsTrue(drag.Confirm());

        Assert.IsFalse(drag.IsDragging);
        CollectionAssert.AreEqual(new[] { true, false }, stateEvents);
        Assert.IsNull(previewEvents[previewEvents.Count - 1]);
    }

    [Test]
    public void 비활성화하면_레이아웃_구독이_해제된다()
    {
        TestLifecycle.Enable(drag);
        TestLifecycle.Disable(drag);
        drag.BeginDrag(new Vector2Int(6, 6));
        previewEvents.Clear();

        AcquireOneCell();

        Assert.AreEqual(0, previewEvents.Count);
    }

    //F22 효과음용 알림 이벤트(집기·회전·놓기 결과)
    private List<(ItemInstance item, DropOutcomeType outcome)> CollectDrops()
    {
        List<(ItemInstance, DropOutcomeType)> drops = new();
        drag.OnDropped += (item, outcome) => drops.Add((item, outcome));
        return drops;
    }

    [Test]
    public void 집으면_OnPickedUp이_아이템과_함께_발행된다()
    {
        List<ItemInstance> picked = new();
        drag.OnPickedUp += item => picked.Add(item);

        drag.BeginDrag(new Vector2Int(6, 6));

        Assert.AreEqual(1, picked.Count);
        Assert.AreEqual(2, picked[0].Id);

        drag.Cancel();
        inventory.MoveToTray(3);
        drag.BeginDragFromTray(0);

        Assert.AreEqual(2, picked.Count);
        Assert.AreEqual(3, picked[1].Id);
    }

    [Test]
    public void 집기에_실패하면_OnPickedUp이_발행되지_않는다()
    {
        int count = 0;
        drag.OnPickedUp += _ => count++;

        drag.BeginDrag(new Vector2Int(7, 0));
        drag.BeginDragFromTray(0);

        Assert.AreEqual(0, count);
    }

    [Test]
    public void 회전하면_OnRotated가_발행되고_드래그_중이_아니면_발행되지_않는다()
    {
        int count = 0;
        drag.OnRotated += () => count++;

        drag.Rotate();
        Assert.AreEqual(0, count);

        drag.BeginDrag(new Vector2Int(0, 0));
        drag.Rotate();
        Assert.AreEqual(1, count);
    }

    [Test]
    public void 격자_이동은_PLACED로_발행되고_발행_시점에_이미_이동이_끝나_있다()
    {
        bool movedAtEvent = false;
        drag.OnDropped += (item, outcome) =>
            movedAtEvent = inventory.Current.Grid.GetItemAt(new Vector2Int(2, 3)) != null && !drag.IsDragging;
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(2, 3));

        drag.Confirm();

        Assert.AreEqual(1, drops.Count);
        Assert.AreEqual(DropOutcomeType.PLACED, drops[0].outcome);
        Assert.AreEqual(2, drops[0].item.Id);
        Assert.IsTrue(movedAtEvent);
    }

    [Test]
    public void 창고에서_격자_빈칸에_놓으면_PLACED다()
    {
        inventory.MoveToTray(3);
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDragFromTray(0);
        drag.MoveCursor(new Vector2Int(0, 5));

        drag.Confirm();

        Assert.AreEqual(DropOutcomeType.PLACED, drops[0].outcome);
    }

    [Test]
    public void 다른_아이템_위에_놓으면_REPLACED다()
    {
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(3, 3));

        drag.Confirm();

        Assert.AreEqual(1, drops.Count);
        Assert.AreEqual(DropOutcomeType.REPLACED, drops[0].outcome);
        Assert.AreEqual(2, drops[0].item.Id);
    }

    [Test]
    public void 격자_아이템을_창고_칸에_놓으면_STORED다()
    {
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveToTraySlot(0);

        drag.Confirm();

        Assert.AreEqual(DropOutcomeType.STORED, drops[0].outcome);
    }

    [Test]
    public void 불가한_위치에_놓으면_FAILED다()
    {
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(-3, 6));

        Assert.IsFalse(drag.Confirm());

        Assert.AreEqual(1, drops.Count);
        Assert.AreEqual(DropOutcomeType.FAILED, drops[0].outcome);
    }

    [Test]
    public void 창고에서_집어_창고_칸에_놓으면_FAILED다()
    {
        inventory.MoveToTray(3);
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();
        drag.BeginDragFromTray(0);
        drag.MoveToTraySlot(1);

        drag.Confirm();

        Assert.AreEqual(DropOutcomeType.FAILED, drops[0].outcome);
    }

    [Test]
    public void 드래그_중_취소하면_CANCELLED이고_드래그_중이_아니면_발행되지_않는다()
    {
        List<(ItemInstance item, DropOutcomeType outcome)> drops = CollectDrops();

        drag.Cancel();
        Assert.AreEqual(0, drops.Count);

        drag.BeginDrag(new Vector2Int(6, 6));
        drag.Cancel();

        Assert.AreEqual(1, drops.Count);
        Assert.AreEqual(DropOutcomeType.CANCELLED, drops[0].outcome);
        Assert.AreEqual(2, drops[0].item.Id);
    }
}
