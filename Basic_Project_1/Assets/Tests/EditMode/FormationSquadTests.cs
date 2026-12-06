using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//배치 타원 연동 검증. SquadSystem이 새 유닛마다 타원 안의 자리를 주고 모든 유닛끼리 최소 거리를 띄우는지, 유닛이 자리의 dy만큼 위아래에 서는지, 겹친 곳을 가리키면 가장 아래(앞)에 선 유닛이 호버되는지, 아래에 선 개체가 통째로 앞에 그려지고(부품 순서 유지) 드랍·피해 숫자보다는 아래에 남는지 확인한다.
public class FormationSquadTests
{
    private const float delta = 0.001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private SquadSystem squad;
    private GameBalanceSO balance;
    private GameBalanceSO balanceOverride;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        if (balanceOverride != null) Object.DestroyImmediate(balanceOverride);
        balanceOverride = null;
        TestDataSystem.Clear();
    }

    private void Setup(params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        GameObject inventoryObject = new("InventoryForFormation");
        created.Add(inventoryObject);
        InventorySystem inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, balance: balanceOverride, startingLayout: TestSoFactory.StartingLayout(placements));
        TestDataSystem.Start(inventory);
        balance = DataSystem.Instance.Balance;

        GameObject squadObject = new("SquadForFormation");
        created.Add(squadObject);
        squad = squadObject.AddComponent<SquadSystem>();
        SerializedObject so = new(squad);
        so.FindProperty("inventory").objectReferenceValue = inventory;
        so.FindProperty("unitCreator").objectReferenceValue = TestCreators.Unit(created);
        so.ApplyModifiedPropertiesWithoutUndo();

        System.Random seeded = new(3);
        squad.SetRandom(() => (float)seeded.NextDouble());
        squad.Apply(inventory.Current);
    }

    private static WeaponItemSO Bow(UnitClassSO archer)
    {
        return TestSoFactory.Weapon(square2, archer);
    }

    private static RelicItemSO PlusTwoRelic()
    {
        return TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
    }

    [Test]
    public void 같은_직업_세_명은_원_안의_서로_다른_자리를_최소_간격_이상_위아래로_띄워_받는다()
    {
        //세 명을 높이 차 0.3 이상으로 띄우려면 세로 지름이 기본값(0.6)보다 넉넉해야 한다
        balanceOverride = ScriptableObject.CreateInstance<GameBalanceSO>();
        SerializedObject balanceSo = new(balanceOverride);
        balanceSo.FindProperty("<FormationHeight>k__BackingField").floatValue = 1.6f;
        balanceSo.ApplyModifiedPropertiesWithoutUndo();

        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        Assert.AreEqual(3, squad.Units.Count);

        float radiusX = balance.FormationDiameter * 0.5f;
        float radiusY = balance.FormationHeight * 0.5f;
        for (int i = 0; i < squad.Units.Count; i++)
        {
            Vector2 a = squad.Units[i].Actor.Offset;
            Assert.LessOrEqual(Mathf.Abs(a.x), radiusX + delta);
            Assert.LessOrEqual(Mathf.Abs(a.y), radiusY + delta);
            for (int j = i + 1; j < squad.Units.Count; j++)
            {
                Assert.GreaterOrEqual(Mathf.Abs(a.y - squad.Units[j].Actor.Offset.y), balance.FormationMinDistance - delta);
            }
        }
    }

    [Test]
    public void 직업이_달라도_모든_유닛이_최소_간격_이상_위아래로_띄워_받는다()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0),
            (Bow(TestSoFactory.UnitClass(className: "궁수2")), new Vector2Int(0, 0), 0));
        Assert.GreaterOrEqual(squad.Units.Count, 2);

        for (int i = 0; i < squad.Units.Count; i++)
        {
            for (int j = i + 1; j < squad.Units.Count; j++)
            {
                Assert.GreaterOrEqual(Mathf.Abs(squad.Units[i].Actor.Offset.y - squad.Units[j].Actor.Offset.y), balance.FormationMinDistance - delta);
            }
        }
    }

    [Test]
    public void 유닛은_자리의_dy만큼_지면에서_위아래로_선다()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));

        foreach (UnitView unit in squad.Units)
        {
            Assert.AreEqual(squad.GroundY + unit.Actor.Offset.y, unit.transform.position.y, delta);
        }
    }

    [Test]
    public void 유닛은_자기_직업을_기억한다()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(className: "궁수");
        Setup((Bow(archer), new Vector2Int(3, 3), 0));

        Assert.AreSame(archer, squad.Units[0].UnitClass);
    }

    [Test]
    public void 겹친_곳을_가리키면_가장_아래에_선_유닛이_호버된다()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0),
            (Bow(TestSoFactory.UnitClass(className: "궁수2")), new Vector2Int(0, 0), 0));
        UnitView back = squad.Units[0];
        UnitView front = squad.Units[1];
        back.Actor.SetFormation(new Vector2(0f, 0.1f), 0.3f);
        front.Actor.SetFormation(new Vector2(0f, -0.1f), 0.3f);
        back.Actor.ResetState(0f);
        front.Actor.ResetState(0f);
        back.Refresh();
        front.Refresh();

        GameObject cameraObject = new("CameraForFormation");
        created.Add(cameraObject);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        cameraObject.transform.position = new Vector3(0f, squad.GroundY, -10f);

        GameObject highlightObject = new("HighlightForFormation");
        created.Add(highlightObject);
        HighlightSystem highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject so = new(highlight);
        so.FindProperty("squad").objectReferenceValue = squad;
        so.FindProperty("worldCamera").objectReferenceValue = camera;
        so.ApplyModifiedPropertiesWithoutUndo();

        //두 몸체가 모두 덮는 점
        Vector3 world = new(0f, squad.GroundY + 0.15f, 0f);
        Assert.IsTrue(back.ContainsWorldPoint(world));
        Assert.IsTrue(front.ContainsWorldPoint(world));

        HoverTarget target = highlight.Resolve(camera.WorldToScreenPoint(world));

        Assert.AreEqual(HoverTargetType.UNIT, target.Type);
        Assert.AreEqual(front.SourceWeaponId, target.InstanceId);
    }

    //그리기 순서
    private const int dropOrder = 5;

    private static List<int> Orders(Component view)
    {
        List<int> orders = new();
        foreach (Renderer part in view.GetComponentsInChildren<Renderer>(true)) orders.Add(part.sortingOrder);
        return orders;
    }

    private static int OrderOf(Component view, string partName)
    {
        foreach (Renderer part in view.GetComponentsInChildren<Renderer>(true))
        {
            if (part.name == partName) return part.sortingOrder;
        }
        Assert.Fail($"부품 없음: {partName}");
        return 0;
    }

    private static void Place(UnitView unit, float dy)
    {
        unit.Actor.SetFormation(new Vector2(0f, dy), 0.3f);
        unit.Refresh();
    }

    private (UnitView back, UnitView front) TwoArchers()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        Place(squad.Units[0], 0.1f);
        Place(squad.Units[1], -0.1f);
        return (squad.Units[0], squad.Units[1]);
    }

    [Test]
    public void 아래에_선_유닛의_모든_부품이_위에_선_유닛의_모든_부품보다_앞에_그려진다()
    {
        (UnitView back, UnitView front) = TwoArchers();

        int backMax = int.MinValue;
        foreach (int order in Orders(back)) backMax = Mathf.Max(backMax, order);
        foreach (int order in Orders(front)) Assert.Greater(order, backMax);
    }

    [Test]
    public void 한_유닛_안의_부품_순서는_프리팹과_같다()
    {
        (UnitView back, UnitView front) = TwoArchers();

        foreach (UnitView unit in new[] { back, front })
        {
            int body = OrderOf(unit, "Body");
            Assert.AreEqual(3, OrderOf(unit, "Name") - body);
            Assert.AreEqual(2, OrderOf(unit, "HpFill") - body);
            Assert.AreEqual(-2, OrderOf(unit, "Highlight") - body);
        }
    }

    [Test]
    public void 가장_앞에_서도_드랍_아이콘과_피해_숫자보다_아래에_그려진다()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0));
        UnitView unit = squad.Units[0];

        foreach (float dy in new[] { -5f, -0.4f, 0f, 0.4f, 5f })
        {
            Place(unit, dy);
            foreach (int order in Orders(unit)) Assert.Less(order, dropOrder, $"dy {dy}");
        }
    }

    [Test]
    public void 범위_밖_깊이는_잘려도_앞뒤_관계는_유지된다()
    {
        (UnitView back, UnitView front) = TwoArchers();
        Place(back, 3f);
        Place(front, -3f);

        Assert.Greater(OrderOf(front, "Body"), OrderOf(back, "Body"));
    }

    [Test]
    public void 풀에_반납했다가_다시_써도_순서가_누적되지_않는다()
    {
        (UnitView back, _) = TwoArchers();
        List<int> before = Orders(back);
        UnitCreator creator = (UnitCreator)new SerializedObject(squad).FindProperty("unitCreator").objectReferenceValue;
        CombatActor actor = back.Actor;
        UnitClassSO unitClass = back.UnitClass;

        creator.ReleaseUnit(back);
        UnitView reused = creator.GetUnit();
        reused.Initialize(actor, unitClass, squad.GroundY);

        Assert.AreSame(back, reused);
        CollectionAssert.AreEqual(before, Orders(reused));
    }

    [Test]
    public void 허수아비는_지면_높이_유닛과_같은_깊이로_그려진다()
    {
        Setup((Bow(TestSoFactory.UnitClass(className: "궁수")), new Vector2Int(3, 3), 0));
        UnitView unit = squad.Units[0];
        Place(unit, 0f);
        UnitCreator creator = (UnitCreator)new SerializedObject(squad).FindProperty("unitCreator").objectReferenceValue;
        EnemyView enemy = creator.GetEnemy();
        enemy.Initialize(new CombatActor(100f, 0f, 0f, 0f, 0f, 0f, 1f, 3f), TestSoFactory.EnemyData(), squad.GroundY);

        Assert.AreEqual(OrderOf(unit, "Body"), OrderOf(enemy, "Body"));
    }
}
