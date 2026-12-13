using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F08 SquadSystem 검증. 초기 적용, 인원 증감의 즉시 반영, 체력 낮은 순 제거, 스탯 갱신(체력 비율 유지), 발광 대상, 초기화를 확인한다.
public class SquadSystemTests
{
    private const float delta = 0.001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private SquadSystem squad;
    private UnitCreator creator;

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

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(className: "궁수"));
    }

    private static RelicItemSO PlusTwoRelic()
    {
        return TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
    }

    private void Setup(params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        GameObject inventoryObject = new("InventoryForSquad");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout(placements));
        TestDataSystem.Start(inventory);

        GameObject squadObject = new("SquadForTest");
        created.Add(squadObject);
        squad = squadObject.AddComponent<SquadSystem>();
        creator = TestCreators.Unit(created);
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = creator;
        squadSo.ApplyModifiedPropertiesWithoutUndo();

        inventory.OnLayoutChanged += squad.Apply; //EditMode에서는 OnEnable이 호출되지 않으므로 직접 구독
        squad.Apply(inventory.Current);
    }

    //초기 적용
    [Test]
    public void 초기_스냅샷을_적용하면_무기_인원만큼_유닛이_생긴다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));

        Assert.AreEqual(3, squad.Units.Count);
    }

    [Test]
    public void 유닛의_SourceWeaponId는_무기의_InstanceId이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (Bow(), new Vector2Int(0, 0), 0));

        Assert.AreEqual(1, squad.Units[0].SourceWeaponId);
        Assert.AreEqual(2, squad.Units[1].SourceWeaponId);
    }

    [Test]
    public void 직업이_없는_무기는_유닛을_만들지_않는다()
    {
        WeaponItemSO noClass = TestSoFactory.Weapon(square2, null);
        Setup((noClass, new Vector2Int(3, 3), 0));

        Assert.AreEqual(0, squad.Units.Count);
    }

    //즉시 반영
    [Test]
    public void 인원이_늘면_기존_유닛은_유지하고_새_유닛만_생긴다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(6, 6), 0));
        UnitView survivor = squad.Units[0];
        Assert.AreEqual(1, squad.Units.Count);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 3), 0));

        Assert.AreEqual(3, squad.Units.Count);
        Assert.AreSame(survivor, squad.Units[0]);
    }

    [Test]
    public void 인원이_줄면_체력이_낮은_유닛부터_제거된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        Assert.AreEqual(3, squad.Units.Count);
        UnitView healthy = squad.Units[0];
        UnitView weak = squad.Units[1];
        UnitView middle = squad.Units[2];
        weak.Actor.TakeDamage(70f);
        middle.Actor.TakeDamage(30f);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(6, 6), 0));

        Assert.AreEqual(1, squad.Units.Count);
        Assert.AreSame(healthy, squad.Units[0]);
    }

    [Test]
    public void 제거된_유닛은_비활성으로_풀에_반납된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        UnitView extra = squad.Units[2];

        inventory.TryMove(2, new Vector2Int(6, 6), 0);

        Assert.IsFalse(extra.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Pool"), extra.transform.parent);
    }

    [Test]
    public void 인원이_다시_늘면_반납된_유닛을_재사용한다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        UnitView extra = squad.Units[2];
        inventory.TryMove(2, new Vector2Int(6, 6), 0);

        inventory.TryMove(2, new Vector2Int(2, 3), 0);

        Assert.AreEqual(3, squad.Units.Count);
        CollectionAssert.Contains(new List<UnitView>(squad.Units), extra);
        Assert.IsTrue(extra.gameObject.activeSelf);
    }

    [Test]
    public void 무기를_옮겨도_인원이_그대로면_유닛은_그대로다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0));
        UnitView before = squad.Units[0];

        inventory.TryMove(1, new Vector2Int(0, 0), 0);

        Assert.AreEqual(1, squad.Units.Count);
        Assert.AreSame(before, squad.Units[0]);
    }

    //스탯 갱신
    [Test]
    public void 지원_아이템으로_스탯이_오르면_기존_유닛이_갱신되고_체력_비율은_유지된다()
    {
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 25f), (StatType.MAX_HP, 50f));
        Setup((Bow(), new Vector2Int(3, 3), 0), (banner, new Vector2Int(6, 6), 0));
        UnitView unit = squad.Units[0];
        unit.Actor.TakeDamage(40f);
        Assert.AreEqual(0.5f, unit.Actor.HP / unit.Actor.MaxHP, delta);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 3), 0));

        Assert.AreSame(unit, squad.Units[0]);
        Assert.AreEqual(15f, unit.Actor.Attack, delta);
        Assert.AreEqual(120f, unit.Actor.MaxHP, delta);
        Assert.AreEqual(0.5f, unit.Actor.HP / unit.Actor.MaxHP, delta);
    }

    //초기화
    [Test]
    public void ResetUnits는_체력_위치를_초기화한다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        squad.Units[1].Actor.TakeDamage(50f);
        squad.Units[0].Actor.ResetState(2f);

        squad.ResetUnits();

        for (int i = 0; i < squad.Units.Count; i++)
        {
            Assert.AreEqual(squad.Units[i].Actor.MaxHP, squad.Units[i].Actor.HP, delta);
            Assert.AreEqual(-6f - i * 0.5f, squad.Units[i].Actor.X, delta);
        }
    }

    //소환 알림
    [Test]
    public void 새_유닛이_생길_때마다_OnUnitSpawned를_한_번씩_알린다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(6, 6), 0));
        List<UnitView> spawned = new();
        squad.OnUnitSpawned += spawned.Add;

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 3), 0));

        Assert.AreEqual(2, spawned.Count);
        Assert.AreEqual(3, squad.Units.Count);
        CollectionAssert.Contains(new List<UnitView>(squad.Units), spawned[0]);
        CollectionAssert.Contains(new List<UnitView>(squad.Units), spawned[1]);
        Assert.AreNotSame(spawned[0], spawned[1]);
    }

    [Test]
    public void OnUnitSpawned는_유닛이_초기화된_뒤에_알린다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(6, 6), 0));
        bool inUnits = false;
        bool active = false;
        squad.OnUnitSpawned += unit =>
        {
            inUnits = new List<UnitView>(squad.Units).Contains(unit);
            active = unit.gameObject.activeSelf && unit.Actor != null;
        };

        inventory.TryMove(2, new Vector2Int(2, 3), 0);

        Assert.IsTrue(inUnits);
        Assert.IsTrue(active);
    }

    [Test]
    public void 스탯_갱신과_제거는_OnUnitSpawned를_알리지_않는다()
    {
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 25f));
        Setup((Bow(), new Vector2Int(3, 3), 0), (banner, new Vector2Int(6, 6), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        Assert.AreEqual(3, squad.Units.Count);
        int spawned = 0;
        squad.OnUnitSpawned += _ => spawned++;

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 4), 0));
        Assert.IsTrue(inventory.TryMove(3, new Vector2Int(6, 0), 0));

        Assert.AreEqual(1, squad.Units.Count);
        Assert.AreEqual(0, spawned);
    }
}
