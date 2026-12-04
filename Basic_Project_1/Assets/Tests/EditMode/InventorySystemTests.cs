using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

//F05 InventorySystem(읽기 전용 버전) 검증. 격자 생성, 잠긴 칸·시작 배치 적용, 이벤트 발행, 스냅샷 독립성, 시너지·빙고 포함을 확인한다.
public class InventorySystemTests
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

    private InventorySystem Make(StartingLayoutSO layout)
    {
        GameObject go = new("InventorySystemTest");
        created.Add(go);
        InventorySystem system = go.AddComponent<InventorySystem>();

        SerializedObject obj = new(system);
        obj.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        obj.FindProperty("startingLayout").objectReferenceValue = layout;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return system;
    }

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
    }

    [Test]
    public void 격자_크기는_GameBalanceSO와_같다()
    {
        InventorySystem system = Make(null);

        system.Initialize();

        Assert.AreEqual(8, system.Current.Grid.Width);
        Assert.AreEqual(8, system.Current.Grid.Height);
        Assert.AreEqual(0, system.Current.Grid.Items.Count);
    }

    [Test]
    public void 잠긴_칸이_적용된다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new[] { new Vector2Int(7, 7), new Vector2Int(0, 7) }));

        system.Initialize();

        Assert.IsTrue(system.Current.Grid.IsLocked(new Vector2Int(7, 7)));
        Assert.IsTrue(system.Current.Grid.IsLocked(new Vector2Int(0, 7)));
        Assert.IsFalse(system.Current.Grid.IsLocked(new Vector2Int(1, 1)));
    }

    [Test]
    public void 시작_배치_아이템이_격자에_놓인다()
    {
        WeaponItemSO bow = Bow();
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (bow, new Vector2Int(2, 2), 0)));

        system.Initialize();

        PlacedItem placed = system.Current.Grid.GetItemAt(new Vector2Int(3, 3));
        Assert.IsNotNull(placed);
        Assert.AreSame(bow, placed.Data);
        Assert.AreEqual(1, placed.InstanceId);
    }

    [Test]
    public void 잘못된_시작_배치는_건너뛰고_나머지는_정상_배치된다()
    {
        WeaponItemSO bow = Bow();
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(7, 7), 0),
            (bow, new Vector2Int(0, 0), 0)));

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("시작 배치 실패"));
        system.Initialize();

        Assert.AreEqual(1, system.Current.Grid.Items.Count);
        Assert.IsNotNull(system.Current.Grid.GetItemAt(new Vector2Int(0, 0)));
    }

    [Test]
    public void OnLayoutChanged가_발행되고_Current가_갱신된다()
    {
        InventorySystem system = Make(null);
        int raised = 0;
        LayoutSnapshot received = null;
        system.OnLayoutChanged += snapshot =>
        {
            raised++;
            received = snapshot;
        };

        system.Initialize();

        Assert.AreEqual(1, raised);
        Assert.AreSame(system.Current, received);

        system.Recalculate();
        Assert.AreEqual(2, raised);
        Assert.AreSame(system.Current, received);
    }

    [Test]
    public void 스냅샷의_격자를_바꿔도_원본에_영향이_없다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (Bow(), new Vector2Int(0, 0), 0)));
        system.Initialize();
        LayoutSnapshot first = system.Current;

        first.Grid.Remove(1);
        system.Recalculate();

        Assert.IsNotNull(system.Current.Grid.GetItemAt(new Vector2Int(0, 0)));
        Assert.AreEqual(0, first.Grid.Items.Count);
    }

    [Test]
    public void 스냅샷에_시너지와_빙고_결과가_포함된다()
    {
        WeaponItemSO bow = Bow();
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0),
            (relic, new Vector2Int(2, 3), 0)));

        system.Initialize();

        Assert.AreEqual(3, system.Current.Synergy.Get(1).Headcount);
        Assert.AreEqual(0, system.Current.Bingo.Count);
    }

    [Test]
    public void 시작_배치가_없어도_오류_없이_빈_격자를_만든다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));

        Assert.DoesNotThrow(() => system.Initialize());
        Assert.AreEqual(0, system.Current.Synergy.Weapons.Count);
    }

    //TryMove
    [Test]
    public void TryMove가_유효하면_이동하고_이벤트를_한_번_발행한다()
    {
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0],
            (Bow(), new Vector2Int(3, 3), 0),
            (relic, new Vector2Int(6, 6), 0)));
        system.Initialize();
        int raised = 0;
        system.OnLayoutChanged += _ => raised++;

        bool moved = system.TryMove(2, new Vector2Int(2, 3), 0);

        Assert.IsTrue(moved);
        Assert.AreEqual(1, raised);
        Assert.AreEqual(2, system.Current.Grid.GetItemAt(new Vector2Int(2, 3)).InstanceId);
        Assert.IsNull(system.Current.Grid.GetItemAt(new Vector2Int(6, 6)));
        Assert.AreEqual(3, system.Current.Synergy.Get(1).Headcount);
    }

    [Test]
    public void TryMove가_불가한_위치면_원상_복구하고_이벤트가_없다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new[] { new Vector2Int(7, 7) },
            (Bow(), new Vector2Int(0, 0), 0),
            (Bow(), new Vector2Int(4, 4), 0)));
        system.Initialize();
        int raised = 0;
        system.OnLayoutChanged += _ => raised++;

        Assert.IsFalse(system.TryMove(1, new Vector2Int(7, 7), 0));
        Assert.IsFalse(system.TryMove(1, new Vector2Int(4, 4), 0));
        Assert.IsFalse(system.TryMove(1, new Vector2Int(6, 6), 0));

        Assert.AreEqual(0, raised);
        Assert.AreEqual(1, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).InstanceId);
        Assert.AreEqual(2, system.Current.Grid.Items.Count);
    }

    [Test]
    public void TryMove가_같은_위치_회전이면_성공하지만_이벤트가_없다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (Bow(), new Vector2Int(2, 2), 0)));
        system.Initialize();
        int raised = 0;
        system.OnLayoutChanged += _ => raised++;

        Assert.IsTrue(system.TryMove(1, new Vector2Int(2, 2), 0));

        Assert.AreEqual(0, raised);
    }

    [Test]
    public void TryMove가_회전만_바꿔도_이벤트를_발행한다()
    {
        WeaponItemSO bar = TestSoFactory.Weapon(new[] { new Vector2Int(0, 0), new Vector2Int(0, 1) }, TestSoFactory.UnitClass());
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (bar, new Vector2Int(2, 2), 0)));
        system.Initialize();
        int raised = 0;
        system.OnLayoutChanged += _ => raised++;

        Assert.IsTrue(system.TryMove(1, new Vector2Int(2, 2), 1));

        Assert.AreEqual(1, raised);
        Assert.AreEqual(1, system.Current.Grid.GetItemAt(new Vector2Int(2, 2)).Rotation);
    }

    [Test]
    public void TryMove는_없는_InstanceId면_실패한다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (Bow(), new Vector2Int(2, 2), 0)));
        system.Initialize();

        Assert.IsFalse(system.TryMove(99, new Vector2Int(0, 0), 0));
    }

    //Acquire (F10a)
    private static WeaponItemSO Cell()
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
    }

    //격자를 1칸 아이템으로 가득 채운 InventorySystem(잠긴 칸 없음)
    private InventorySystem MakeFull()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();

        List<ItemDataSO> fillers = new();
        for (int i = 0; i < 64; i++) fillers.Add(Cell());
        system.Acquire(TestSoFactory.Specs(fillers));
        return system;
    }

    [Test]
    public void 획득하면_빈칸에_자동_배치되고_이벤트가_발행된다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        List<AcquireResult> results = new();
        int layoutRaised = 0;
        system.OnItemAcquired += results.Add;
        system.OnLayoutChanged += _ => layoutRaised++;
        WeaponItemSO item = Cell();

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { item }));

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(AcquireOutcomeType.PLACED, results[0].Outcome);
        Assert.AreSame(item, results[0].Item.Data);
        Assert.AreEqual(1, layoutRaised);
        Assert.AreSame(item, system.Current.Grid.GetItemAt(results[0].Position).Data);
    }

    [Test]
    public void 여러_개를_한_번에_획득해도_레이아웃_이벤트는_한_번이다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        int layoutRaised = 0;
        system.OnLayoutChanged += _ => layoutRaised++;

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Cell(), Cell(), Cell() }));

        Assert.AreEqual(1, layoutRaised);
        Assert.AreEqual(3, system.Current.Grid.Items.Count);
    }

    [Test]
    public void 격자가_가득_차면_대기_슬롯으로_가고_레이아웃_이벤트는_없다()
    {
        InventorySystem system = MakeFull();
        List<AcquireResult> results = new();
        int layoutRaised = 0;
        int trayRaised = 0;
        system.OnItemAcquired += results.Add;
        system.OnLayoutChanged += _ => layoutRaised++;
        system.OnTrayChanged += _ => trayRaised++;
        WeaponItemSO item = Cell();

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { item }));

        Assert.AreEqual(AcquireOutcomeType.TRAY, results[0].Outcome);
        Assert.AreEqual(0, results[0].SlotIndex);
        Assert.AreEqual(0, layoutRaised);
        Assert.AreEqual(1, trayRaised);
        Assert.AreEqual(1, system.TrayCount);
        Assert.AreSame(item, system.TrayItems[0].Data);
    }

    [Test]
    public void 대기_슬롯도_가득_차면_버려진다()
    {
        InventorySystem system = MakeFull();
        List<ItemDataSO> items = new();
        for (int i = 0; i < 7; i++) items.Add(Cell());
        system.Acquire(TestSoFactory.Specs(items));
        List<AcquireResult> results = new();
        system.OnItemAcquired += results.Add;

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Cell() }));

        Assert.AreEqual(AcquireOutcomeType.DISCARDED, results[0].Outcome);
        Assert.AreEqual(7, system.TrayCount);
    }

    [Test]
    public void 등급_높은_아이템이_먼저_배치된다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        WeaponItemSO common = Cell();
        WeaponItemSO epic = Cell();

        system.Acquire(new[] { new ItemSpec(common), new ItemSpec(epic, null, RarityType.EPIC) });

        Assert.AreSame(epic, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).Data);
        Assert.AreEqual(RarityType.EPIC, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).Item.Rarity);
        Assert.AreSame(common, system.Current.Grid.GetItemAt(new Vector2Int(1, 0)).Data);
    }

    [Test]
    public void 큰_아이템이_실패해도_작은_아이템은_빈칸에_들어간다()
    {
        //격자를 1칸만 남기고 채운 뒤, 2×2(희귀)와 1칸(일반)을 함께 획득 — 희귀한 큰 아이템이 먼저 처리되어 대기로 가고, 1칸 아이템은 남은 칸에 들어간다
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        system.Acquire(TestSoFactory.Specs(FillAllButOne()));
        Assert.AreEqual(63, system.Current.Grid.Items.Count);
        List<AcquireResult> results = new();
        system.OnItemAcquired += results.Add;

        system.Acquire(new[] { new ItemSpec(Cell()), new ItemSpec(TestSoFactory.Weapon(square2, TestSoFactory.UnitClass()), null, RarityType.RARE) });

        Assert.AreEqual(AcquireOutcomeType.TRAY, results[0].Outcome);
        Assert.AreEqual(AcquireOutcomeType.PLACED, results[1].Outcome);
    }

    private static List<ItemDataSO> FillAllButOne()
    {
        List<ItemDataSO> items = new();
        for (int i = 0; i < 63; i++) items.Add(Cell());
        return items;
    }

    [Test]
    public void 획득은_기존_아이템을_옮기지_않는다()
    {
        WeaponItemSO existing = Bow();
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0], (existing, new Vector2Int(0, 0), 0)));
        system.Initialize();

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Cell() }));

        PlacedItem original = system.Current.Grid.GetItemAt(new Vector2Int(0, 0));
        Assert.AreSame(existing, original.Data);
        Assert.AreEqual(1, original.InstanceId);
        Assert.AreEqual(new Vector2Int(0, 0), original.Position);
    }

    [Test]
    public void 획득한_무기가_시너지에_반영된다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        Assert.AreEqual(0, system.Current.Synergy.Weapons.Count);

        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Bow() }));

        Assert.AreEqual(1, system.Current.Synergy.Weapons.Count);
    }

    [Test]
    public void Initialize는_대기_슬롯을_비운다()
    {
        InventorySystem system = MakeFull();
        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { Cell(), Cell() }));
        Assert.AreEqual(2, system.TrayCount);

        system.Initialize();

        Assert.AreEqual(0, system.TrayCount);
    }

    [Test]
    public void 모양이_빈_아이템은_오류를_남기고_건너뛴다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        WeaponItemSO empty = TestSoFactory.Weapon(new Vector2Int[0], TestSoFactory.UnitClass());
        int raised = 0;
        system.OnItemAcquired += _ => raised++;

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("모양이 비어 있는"));
        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { empty }));

        Assert.AreEqual(0, raised);
    }

    [Test]
    public void TrayWarningCount가_GameBalanceSO_값을_노출한다()
    {
        InventorySystem system = Make(null);

        Assert.AreEqual(5, system.TrayWarningCount);
    }

    //교체·대기 이동·버리기 (F10b)
    //활(2×2) (0,0), 1칸 아이템 (4,4)에 있는 배치. InstanceId 1 = 활, 2 = 1칸 아이템
    private InventorySystem MakeTwoItems(out WeaponItemSO bow, out WeaponItemSO single)
    {
        bow = Bow();
        single = Cell();
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(0, 0), 0),
            (single, new Vector2Int(4, 4), 0)));
        system.Initialize();
        return system;
    }

    private static List<ItemDataSO> Many(int count)
    {
        List<ItemDataSO> items = new();
        for (int i = 0; i < count; i++) items.Add(Cell());
        return items;
    }

    [Test]
    public void TryReplace는_밀려난_아이템을_대기로_보내고_이벤트를_각_한_번_발행한다()
    {
        InventorySystem system = MakeTwoItems(out WeaponItemSO bow, out WeaponItemSO single);
        int layoutRaised = 0;
        int trayRaised = 0;
        List<AcquireResult> results = new();
        system.OnLayoutChanged += _ => layoutRaised++;
        system.OnTrayChanged += _ => trayRaised++;
        system.OnItemAcquired += results.Add;

        bool replaced = system.TryReplace(2, new Vector2Int(0, 0), 0);

        Assert.IsTrue(replaced);
        Assert.AreEqual(2, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).InstanceId);
        Assert.IsNull(system.Current.Grid.GetItemAt(new Vector2Int(1, 1)));
        Assert.AreSame(bow, system.TrayItems[0].Data);
        Assert.AreEqual(1, layoutRaised);
        Assert.AreEqual(1, trayRaised);
        Assert.AreEqual(AcquireOutcomeType.TRAY, results[0].Outcome);
        Assert.AreSame(bow, results[0].Item.Data);
        Assert.AreSame(single, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).Data);
    }

    [Test]
    public void TryReplace는_대기가_가득이면_실패하고_상태가_그대로다()
    {
        InventorySystem system = MakeFull();
        system.Acquire(TestSoFactory.Specs(Many(7)));
        int layoutRaised = 0;
        system.OnLayoutChanged += _ => layoutRaised++;

        bool replaced = system.TryReplace(1, new Vector2Int(1, 0), 0);

        Assert.IsFalse(replaced);
        Assert.AreEqual(0, layoutRaised);
        Assert.AreEqual(64, system.Current.Grid.Items.Count);
        Assert.AreEqual(7, system.TrayCount);
        Assert.AreEqual(1, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).InstanceId);
    }

    [Test]
    public void TryReplace는_교체가_아닌_위치나_없는_ID면_실패하고_원위치한다()
    {
        InventorySystem system = MakeTwoItems(out _, out _);

        Assert.IsFalse(system.TryReplace(2, new Vector2Int(6, 6), 0));
        Assert.IsFalse(system.TryReplace(99, new Vector2Int(0, 0), 0));

        Assert.AreEqual(2, system.Current.Grid.GetItemAt(new Vector2Int(4, 4)).InstanceId);
        Assert.AreEqual(0, system.TrayCount);
    }

    [Test]
    public void PlaceFromTray는_빈칸에_개체_ID_그대로_배치하고_슬롯을_비운다()
    {
        InventorySystem system = MakeFull();
        WeaponItemSO item = Cell();
        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { item }));
        ItemInstance trayItem = system.TrayItems[0];
        PlacedItem freed = system.Current.Grid.GetItemAt(new Vector2Int(7, 7));
        system.DiscardFromGrid(freed.InstanceId);
        int layoutRaised = 0;
        int trayRaised = 0;
        system.OnLayoutChanged += _ => layoutRaised++;
        system.OnTrayChanged += _ => trayRaised++;

        bool placed = system.PlaceFromTray(0, new Vector2Int(7, 7), 0);

        Assert.IsTrue(placed);
        PlacedItem result = system.Current.Grid.GetItemAt(new Vector2Int(7, 7));
        Assert.AreSame(item, result.Data);
        Assert.AreSame(trayItem, result.Item);
        Assert.AreEqual(trayItem.Id, result.InstanceId);
        Assert.AreEqual(0, system.TrayCount);
        Assert.AreEqual(1, layoutRaised);
        Assert.AreEqual(1, trayRaised);
    }

    [Test]
    public void PlaceFromTray가_교체이면_밀려난_아이템이_방금_빈_슬롯으로_간다()
    {
        InventorySystem system = MakeTwoItems(out WeaponItemSO bow, out _);
        WeaponItemSO item = Cell();
        system.Acquire(TestSoFactory.Specs(new ItemDataSO[] { item }));
        system.MoveToTray(system.Current.Grid.GetItemAt(new Vector2Int(2, 0)).InstanceId);
        Assert.AreEqual(1, system.TrayCount);
        ItemInstance moved = system.TrayItems[0];

        bool placed = system.PlaceFromTray(0, new Vector2Int(0, 0), 0);

        Assert.IsTrue(placed);
        Assert.AreSame(moved, system.Current.Grid.GetItemAt(new Vector2Int(0, 0)).Item);
        Assert.AreSame(bow, system.TrayItems[0].Data);
        Assert.AreEqual(1, system.TrayCount);
    }

    [Test]
    public void PlaceFromTray는_불가_위치나_빈_슬롯이면_실패하고_상태가_그대로다()
    {
        InventorySystem system = MakeTwoItems(out _, out _);
        system.MoveToTray(2);
        int layoutRaised = 0;
        system.OnLayoutChanged += _ => layoutRaised++;

        Assert.IsFalse(system.PlaceFromTray(0, new Vector2Int(-1, 0), 0));
        Assert.IsFalse(system.PlaceFromTray(3, new Vector2Int(5, 5), 0));
        Assert.IsFalse(system.PlaceFromTray(-1, new Vector2Int(5, 5), 0));

        Assert.AreEqual(1, system.TrayCount);
        Assert.AreEqual(0, layoutRaised);
    }

    [Test]
    public void MoveToTray는_격자에서_빼서_대기_첫_빈_칸에_넣는다()
    {
        InventorySystem system = MakeTwoItems(out _, out WeaponItemSO single);
        List<AcquireResult> results = new();
        system.OnItemAcquired += results.Add;

        bool moved = system.MoveToTray(2);

        Assert.IsTrue(moved);
        Assert.IsNull(system.Current.Grid.GetItemAt(new Vector2Int(4, 4)));
        Assert.AreSame(single, system.TrayItems[0].Data);
        Assert.AreEqual(AcquireOutcomeType.TRAY, results[0].Outcome);
    }

    [Test]
    public void MoveToTray는_대기가_가득이거나_없는_ID면_실패한다()
    {
        InventorySystem system = MakeFull();
        system.Acquire(TestSoFactory.Specs(Many(7)));

        Assert.IsFalse(system.MoveToTray(1));
        Assert.AreEqual(64, system.Current.Grid.Items.Count);

        InventorySystem other = MakeTwoItems(out _, out _);
        Assert.IsFalse(other.MoveToTray(99));
    }

    [Test]
    public void DiscardFromGrid는_아이템을_없애고_이벤트를_발행한다()
    {
        InventorySystem system = MakeTwoItems(out _, out WeaponItemSO single);
        int layoutRaised = 0;
        List<ItemInstance> discarded = new();
        system.OnLayoutChanged += _ => layoutRaised++;
        system.OnItemDiscarded += discarded.Add;

        bool result = system.DiscardFromGrid(2);

        Assert.IsTrue(result);
        Assert.IsNull(system.Current.Grid.GetItemAt(new Vector2Int(4, 4)));
        Assert.AreEqual(1, layoutRaised);
        Assert.AreSame(single, discarded[0].Data);
        Assert.IsFalse(system.DiscardFromGrid(2));
    }

    [Test]
    public void DiscardFromTray는_슬롯을_비우고_이벤트를_발행한다()
    {
        InventorySystem system = MakeTwoItems(out _, out WeaponItemSO single);
        system.MoveToTray(2);
        int trayRaised = 0;
        List<ItemInstance> discarded = new();
        system.OnTrayChanged += _ => trayRaised++;
        system.OnItemDiscarded += discarded.Add;

        bool result = system.DiscardFromTray(0);

        Assert.IsTrue(result);
        Assert.AreEqual(0, system.TrayCount);
        Assert.AreEqual(1, trayRaised);
        Assert.AreSame(single, discarded[0].Data);
        Assert.IsFalse(system.DiscardFromTray(0));
        Assert.IsFalse(system.DiscardFromTray(99));
    }

    [Test]
    public void 확인이_필요한_등급은_GameBalanceSO_기준_이상이다()
    {
        InventorySystem system = Make(null);

        Assert.IsFalse(system.RequiresDiscardConfirm(new ItemInstance(1, Cell(), null, RarityType.COMMON)));
        Assert.IsTrue(system.RequiresDiscardConfirm(new ItemInstance(1, Cell(), null, RarityType.RARE)));
        Assert.IsTrue(system.RequiresDiscardConfirm(new ItemInstance(1, Cell(), null, RarityType.EPIC)));
        Assert.IsFalse(system.RequiresDiscardConfirm(null));
    }

    //경험치·개체 유지
    private static GenerationSO Gen(int cap = 10)
    {
        return TestSoFactory.Generation(1, 1, cap, 100f, 4f, 0.79f, 10, 13, 15, 18, 20, 23, 25, 28, 30);
    }

    [Test]
    public void GrantExp는_격자의_부대원_있는_무기에_경험치를_주고_레이아웃_이벤트를_낸다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        system.Acquire(new List<ItemSpec> { new(Bow(), Gen()) });
        ItemInstance item = System.Linq.Enumerable.First(system.Current.Grid.Items).Item;
        int layoutRaised = 0;
        system.OnLayoutChanged += _ => layoutRaised++;

        system.GrantExp(15);

        Assert.AreEqual(2, item.Level);
        Assert.AreEqual(5, item.Exp);
        Assert.AreEqual(1, layoutRaised);
    }

    [Test]
    public void GrantExp는_대기_슬롯의_무기에는_주지_않는다()
    {
        InventorySystem system = MakeFull();
        system.Acquire(new List<ItemSpec> { new(Cell(), Gen()) });
        ItemInstance trayItem = system.TrayItems[0];

        system.GrantExp(100);

        Assert.AreEqual(1, trayItem.Level);
        Assert.AreEqual(0, trayItem.Exp);
    }

    [Test]
    public void GrantExp는_레벨_상한에서_남은_경험치를_버린다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        system.Acquire(new List<ItemSpec> { new(Bow(), Gen(3)) });
        ItemInstance item = System.Linq.Enumerable.First(system.Current.Grid.Items).Item;

        system.GrantExp(1000);

        Assert.AreEqual(3, item.Level);
        Assert.AreEqual(0, item.Exp);
    }

    [Test]
    public void 격자에서_대기로_갔다가_돌아와도_같은_개체와_ID를_유지한다()
    {
        InventorySystem system = Make(TestSoFactory.StartingLayout(new Vector2Int[0]));
        system.Initialize();
        system.Acquire(new List<ItemSpec> { new(Bow(), Gen(), RarityType.EPIC) });
        PlacedItem placed = System.Linq.Enumerable.First(system.Current.Grid.Items);
        ItemInstance item = placed.Item;
        system.GrantExp(15);

        Assert.IsTrue(system.MoveToTray(placed.InstanceId));
        Assert.AreSame(item, system.TrayItems[0]);
        Assert.IsTrue(system.PlaceFromTray(0, new Vector2Int(4, 4), 0));

        PlacedItem back = system.Current.Grid.GetItemAt(new Vector2Int(4, 4));
        Assert.AreSame(item, back.Item);
        Assert.AreEqual(item.Id, back.InstanceId);
        Assert.AreEqual(RarityType.EPIC, back.Item.Rarity);
        Assert.AreEqual(2, back.Item.Level);
        Assert.AreEqual(5, back.Item.Exp);
    }
}
