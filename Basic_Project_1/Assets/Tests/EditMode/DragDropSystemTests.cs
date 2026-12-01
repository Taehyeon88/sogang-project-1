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
        StartingLayoutSO layout = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0),
            (relic, new Vector2Int(6, 6), 0),
            (bar, new Vector2Int(0, 0), 0));

        GameObject inventoryObject = new("InventoryForDrag");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.FindProperty("startingLayout").objectReferenceValue = layout;
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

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
    public void 다른_아이템_위에_놓으면_교체가_없으므로_원위치한다()
    {
        drag.BeginDrag(new Vector2Int(6, 6));
        drag.MoveCursor(new Vector2Int(3, 3));

        Assert.AreEqual(PlaceCheckType.REPLACE, previewEvents[previewEvents.Count - 1].Type);
        Assert.IsFalse(drag.Confirm());
        Assert.AreEqual(2, inventory.Current.Grid.GetItemAt(new Vector2Int(6, 6)).InstanceId);
        Assert.AreEqual(1, inventory.Current.Grid.GetItemAt(new Vector2Int(3, 3)).InstanceId);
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
}
