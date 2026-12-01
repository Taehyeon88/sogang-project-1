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
}
