using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F12 유닛 쪽 검증. UnitView의 강조·버프 플래그·버프 효과·월드 좌표 판정, 버프 피해 색, SquadSystem의 호버 강조 전달·빙고 완성 버프 효과·공격력 버프 플래그를 확인한다.
public class UnitHighlightTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Rect rect = new Rect(0f, 0f, 10f, 10f);

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private SquadSystem squad;
    private HighlightSystem highlight;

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

    //UnitView
    private UnitView MakeView(int sourceWeaponId = 1)
    {
        UnitClassSO unitClass = TestSoFactory.UnitClass(className: "궁수");
        CombatActor actor = new(80f, 12f, 5f, 1.2f, 6f, 2.5f, 1f, 0f);
        UnitView view = TestViews.Make<UnitView>(created);
        view.Initialize(actor, unitClass, 0f, sourceWeaponId);
        return view;
    }

    private static SpriteRenderer BodyRenderer(UnitView view)
    {
        return FindChild(view, "Body").GetComponent<SpriteRenderer>();
    }

    private static Transform FindChild(UnitView view, string childName)
    {
        foreach (Transform child in view.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName) return child;
        }
        throw new System.InvalidOperationException("자식 없음: " + childName);
    }

    [Test]
    public void SetHighlighted는_강조를_켜고_끈다()
    {
        UnitView view = MakeView();
        Assert.IsFalse(view.IsHighlighted);

        view.SetHighlighted(true);
        Assert.IsTrue(view.IsHighlighted);

        view.SetHighlighted(false);
        Assert.IsFalse(view.IsHighlighted);
    }

    [Test]
    public void 강조를_켜지_않은_유닛을_끄는_호출은_오류_없이_무시된다()
    {
        UnitView view = MakeView();

        Assert.DoesNotThrow(() => view.SetHighlighted(false));
        Assert.IsFalse(view.IsHighlighted);
    }

    [Test]
    public void 공격력_버프_플래그를_기록한다()
    {
        UnitView view = MakeView();
        Assert.IsFalse(view.IsAttackBuffed);

        view.SetAttackBuffed(true);

        Assert.IsTrue(view.IsAttackBuffed);
    }

    [Test]
    public void 버프_효과_재생_횟수가_늘어난다()
    {
        UnitView view = MakeView();

        view.PlayBuffEffect();
        view.PlayBuffEffect();

        Assert.AreEqual(2, view.BuffEffectPlayCount);
    }

    [Test]
    public void 월드_좌표가_보이는_몸_판정_영역_안일_때만_포함된다()
    {
        UnitView view = MakeView();
        Bounds canvas = BodyRenderer(view).bounds;

        Assert.IsTrue(view.ContainsWorldPoint(new Vector3(0f, 0.3f, 0f)));
        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(canvas.max.x + 1f, 0.3f, 0f)));
        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(0f, canvas.max.y + 1f, 0f)));
    }

    [Test]
    public void 캔버스_안이어도_판정_폭_밖이면_포함되지_않는다()
    {
        UnitView view = MakeView();
        Bounds canvas = BodyRenderer(view).bounds;
        float y = canvas.min.y + canvas.size.y * 0.1f;

        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(canvas.center.x + canvas.size.x * 0.45f, y, 0f)));
        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(canvas.center.x - canvas.size.x * 0.45f, y, 0f)));
    }

    [Test]
    public void 가운데_발밑은_포함되고_판정_높이_위는_포함되지_않는다()
    {
        UnitView view = MakeView();
        Bounds canvas = BodyRenderer(view).bounds;

        Assert.IsTrue(view.ContainsWorldPoint(new Vector3(canvas.center.x, canvas.min.y + canvas.size.y * 0.05f, 0f)));
        Assert.IsTrue(view.ContainsWorldPoint(new Vector3(canvas.center.x, canvas.min.y + canvas.size.y * 0.75f, 0f)));
        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(canvas.center.x, canvas.min.y + canvas.size.y * 0.9f, 0f)));
    }

    [Test]
    public void 강조_외곽선은_몸체와_같은_스프라이트_스케일_위치로_그린다()
    {
        UnitView view = MakeView();
        SpriteRenderer body = BodyRenderer(view);

        SpriteRenderer highlight = FindChild(view, "Highlight").GetComponent<SpriteRenderer>();

        Assert.AreSame(body.sprite, highlight.sprite);
        Assert.AreEqual(body.transform.localScale, highlight.transform.localScale);
        Assert.AreEqual(body.transform.localPosition, highlight.transform.localPosition);
    }

    [Test]
    public void 쓰러져_보이지_않는_유닛은_월드_좌표_판정에서_제외된다()
    {
        UnitView view = MakeView();
        view.Actor.TakeDamage(1000f);
        view.Refresh();

        Assert.IsFalse(view.ContainsWorldPoint(new Vector3(0f, 0.3f, 0f)));
    }

    [Test]
    public void 버프_피해_숫자는_기본과_다른_색이다()
    {
        Color normal = CombatantView.GetDamageColor(false);
        Color buffed = CombatantView.GetDamageColor(true);

        Assert.AreNotEqual(normal, buffed);
        Assert.Less(buffed.g, normal.g);
    }

    [Test]
    public void 치명타_피해_숫자는_기본_버프와_다른_색이고_버프보다_우선한다()
    {
        Color normal = CombatantView.GetDamageColor(false);
        Color buffed = CombatantView.GetDamageColor(true);
        Color crit = CombatantView.GetDamageColor(false, true);

        Assert.AreNotEqual(normal, crit);
        Assert.AreNotEqual(buffed, crit);
        Assert.AreEqual(crit, CombatantView.GetDamageColor(true, true));
    }

    //SquadSystem
    private void SetupSquad(params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        BingoRuleSO rule = TestSoFactory.BingoRule(new (int, (StatType, float)[])[] { (1, new[] { (StatType.ATTACK, 10f) }) });

        GameObject inventoryObject = new("InventoryForUnitHighlight");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        TestDataSystem.Make(created, bingoRule: rule, startingLayout: TestSoFactory.StartingLayout(placements));
        TestDataSystem.Start(inventory);

        GameObject highlightObject = new("HighlightForSquad");
        created.Add(highlightObject);
        highlight = highlightObject.AddComponent<HighlightSystem>();
        SerializedObject highlightSo = new(highlight);
        highlightSo.FindProperty("inventory").objectReferenceValue = inventory;
        highlightSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(highlight);

        GameObject squadObject = new("SquadForUnitHighlight");
        created.Add(squadObject);
        squad = squadObject.AddComponent<SquadSystem>();
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("highlight").objectReferenceValue = highlight;
        squadSo.FindProperty("unitCreator").objectReferenceValue = TestCreators.Unit(created);
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(squad);
    }

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(className: "궁수"), displayName: "활");
    }

    [Test]
    public void 지원_버프로_공격력이_오른_무기의_유닛은_버프_플래그가_켜진다()
    {
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        SetupSquad((Bow(), new Vector2Int(3, 3), 0), (banner, new Vector2Int(5, 3), 0));

        Assert.AreEqual(1, squad.Units.Count);
        Assert.IsTrue(squad.Units[0].IsAttackBuffed);
    }

    [Test]
    public void 공격력이_오르지_않으면_버프_플래그가_꺼져_있다()
    {
        SupportItemSO speedOnly = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK_SPEED, 10f));
        SetupSquad((Bow(), new Vector2Int(3, 3), 0), (speedOnly, new Vector2Int(5, 3), 0));

        Assert.IsFalse(squad.Units[0].IsAttackBuffed);
    }

    [Test]
    public void 버프가_생기거나_사라지면_기존_유닛의_플래그가_갱신된다()
    {
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        SetupSquad((Bow(), new Vector2Int(3, 3), 0), (banner, new Vector2Int(0, 0), 0));
        Assert.IsFalse(squad.Units[0].IsAttackBuffed);

        inventory.TryMove(2, new Vector2Int(5, 3), 0);
        Assert.IsTrue(squad.Units[0].IsAttackBuffed);

        inventory.TryMove(2, new Vector2Int(0, 0), 0);
        Assert.IsFalse(squad.Units[0].IsAttackBuffed);
    }

    [Test]
    public void 호버한_무기에서_나온_유닛만_강조된다()
    {
        SetupSquad((Bow(), new Vector2Int(3, 3), 0), (Bow(), new Vector2Int(0, 0), 0));
        UnitView first = squad.Units[0];
        UnitView second = squad.Units[1];

        highlight.SetHover(HoverTarget.GridItem(first.SourceWeaponId, rect));

        Assert.IsTrue(first.IsHighlighted);
        Assert.IsFalse(second.IsHighlighted);

        highlight.SetHover(HoverTarget.SquadRow(second.SourceWeaponId, rect));
        Assert.IsFalse(first.IsHighlighted);
        Assert.IsTrue(second.IsHighlighted);

        highlight.SetHover(HoverTarget.None);
        Assert.IsFalse(second.IsHighlighted);
    }

    [Test]
    public void 대기_슬롯_아이템을_호버하면_유닛_강조가_모두_꺼진다()
    {
        SetupSquad((Bow(), new Vector2Int(3, 3), 0));
        highlight.SetHover(HoverTarget.GridItem(squad.Units[0].SourceWeaponId, rect));
        Assert.IsTrue(squad.Units[0].IsHighlighted);

        highlight.SetHover(HoverTarget.TrayItem(0, rect));

        Assert.IsFalse(squad.Units[0].IsHighlighted);
    }

    [Test]
    public void 유닛_호버도_같은_무기의_유닛을_강조한다()
    {
        SetupSquad((Bow(), new Vector2Int(3, 3), 0));
        int weaponId = squad.Units[0].SourceWeaponId;

        highlight.SetHover(HoverTarget.Unit(weaponId, rect));

        Assert.IsTrue(squad.Units[0].IsHighlighted);
    }

    [Test]
    public void 빙고_줄이_완성되면_모든_유닛에_버프_효과가_재생된다()
    {
        SetupSquad((Bow(), new Vector2Int(3, 3), 0), (Bow(), new Vector2Int(6, 6), 0));
        Assert.AreEqual(2, squad.Units.Count);

        //줄을 채울 아이템은 유닛을 만들지 않는 지원 아이템으로(무기면 이벤트 뒤에 새 유닛이 생겨 효과를 못 받는다)
        List<ItemDataSO> items = new();
        for (int i = 0; i < 8; i++) items.Add(TestSoFactory.Support(cell1, SupportAreaType.ADJACENT));
        inventory.Acquire(TestSoFactory.Specs(items));

        foreach (UnitView unit in squad.Units) Assert.AreEqual(1, unit.BuffEffectPlayCount);
    }

    [Test]
    public void 비활성화하면_강조와_빙고_이벤트를_받지_않는다()
    {
        SetupSquad((Bow(), new Vector2Int(3, 3), 0));
        TestLifecycle.Disable(squad);

        highlight.SetHover(HoverTarget.GridItem(squad.Units[0].SourceWeaponId, rect));

        Assert.IsFalse(squad.Units[0].IsHighlighted);
    }
}
