using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F07 UnitView·EnemyView 검증. 위치·체력 바 비율·이름 라벨·쓰러짐 시 숨김을 확인한다(재생 연출은 Play 모드에서만 동작).
public class CombatViewTests
{
    private const float delta = 0.001f;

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

    private T MakeView<T>() where T : CombatantView
    {
        return TestViews.Make<T>(created);
    }

    private static CombatActor Actor(float x, float hp = 100f)
    {
        return new CombatActor(hp, 10f, 0f, 1f, 2f, 1f, 1f, x);
    }

    [Test]
    public void UnitView는_직업_이름을_라벨로_쓰고_위치를_반영한다()
    {
        UnitView view = MakeView<UnitView>();
        CombatActor actor = Actor(-3f);

        view.Initialize(actor, TestSoFactory.UnitClass(className: "궁수"), -4.6f);

        Assert.AreEqual("궁수", view.LabelText);
        Assert.AreEqual(-3f, view.transform.position.x, delta);
        Assert.AreEqual(-4.6f, view.transform.position.y, delta);
        Assert.IsTrue(view.IsVisible);
    }

    [Test]
    public void Refresh는_이동한_위치와_체력_비율을_반영한다()
    {
        UnitView view = MakeView<UnitView>();
        CombatActor actor = Actor(0f, hp: 100f);
        view.Initialize(actor, TestSoFactory.UnitClass(className: "검사"), -4.6f);
        Assert.AreEqual(1f, view.HpFillRatio, delta);

        actor.TakeDamage(25f);
        view.Refresh();

        Assert.AreEqual(0.75f, view.HpFillRatio, delta);
    }

    [Test]
    public void 체력이_0이_되면_몸체가_숨겨진다()
    {
        EnemyView view = MakeView<EnemyView>();
        CombatActor actor = Actor(5f, hp: 20f);
        view.Initialize(actor, TestSoFactory.EnemyData("허수아비"), -4.6f);
        Assert.IsTrue(view.IsVisible);

        actor.TakeDamage(20f);
        view.Refresh();

        Assert.IsFalse(view.IsVisible);
        Assert.AreEqual(0f, view.HpFillRatio, delta);
    }

    [Test]
    public void UnitView는_SourceWeaponId를_보관하고_기본값은_음수다()
    {
        UnitView linked = MakeView<UnitView>();
        linked.Initialize(Actor(0f), TestSoFactory.UnitClass(className: "검사"), -4.6f, 7);
        UnitView unlinked = MakeView<UnitView>();
        unlinked.Initialize(Actor(0f), TestSoFactory.UnitClass(className: "검사"), -4.6f);

        Assert.AreEqual(7, linked.SourceWeaponId);
        Assert.AreEqual(-1, unlinked.SourceWeaponId);
    }

    [Test]
    public void PlayChangeGlow는_재생_횟수를_센다()
    {
        UnitView view = MakeView<UnitView>();
        view.Initialize(Actor(0f), TestSoFactory.UnitClass(className: "검사"), -4.6f);

        view.PlayChangeGlow();
        view.PlayChangeGlow();

        Assert.AreEqual(2, view.GlowPlayCount);
    }

    [Test]
    public void EnemyView는_적_이름을_라벨로_쓴다()
    {
        EnemyView view = MakeView<EnemyView>();

        view.Initialize(Actor(5f), TestSoFactory.EnemyData("허수아비"), -4.6f);

        Assert.AreEqual("허수아비", view.LabelText);
    }

    [Test]
    public void 몸체에는_직업_SO의_스프라이트가_들어간다()
    {
        UnitClassSO archer = AssetDatabase.LoadAssetAtPath<UnitClassSO>("Assets/Datas/Units/Archer.asset");
        UnitView view = MakeView<UnitView>();

        view.Initialize(Actor(0f), archer, -4.6f);

        Assert.IsNotNull(archer.Sprite);
        Assert.AreSame(archer.Sprite, view.BodySprite);
    }

    [Test]
    public void 적_몸체에는_적_SO의_스프라이트가_들어간다()
    {
        EnemyDataSO boss = AssetDatabase.LoadAssetAtPath<EnemyDataSO>("Assets/Datas/Enemies/ScarecrowBoss.asset");
        EnemyView view = MakeView<EnemyView>();

        view.Initialize(Actor(5f), boss, -4.6f);

        Assert.IsNotNull(boss.Sprite);
        Assert.AreSame(boss.Sprite, view.BodySprite);
    }

    [Test]
    public void SO에_스프라이트가_없으면_프리팹_기본_스프라이트를_쓴다()
    {
        UnitView view = MakeView<UnitView>();

        view.Initialize(Actor(0f), TestSoFactory.UnitClass(className: "검사"), -4.6f);

        Assert.IsNotNull(view.BodySprite);
    }

    [Test]
    public void 체력_바는_몸체_스프라이트_높이_위에_놓인다()
    {
        EnemyDataSO boss = AssetDatabase.LoadAssetAtPath<EnemyDataSO>("Assets/Datas/Enemies/ScarecrowBoss.asset");
        EnemyView view = MakeView<EnemyView>();

        view.Initialize(Actor(5f), boss, -4.6f);

        Transform hpBack = view.transform.Find("Visual/HpBack");
        float bodyScaleY = view.transform.Find("Visual/Body").localScale.y;
        Assert.AreEqual(boss.Sprite.bounds.size.y * bodyScaleY + 0.08f, hpBack.localPosition.y, delta);
    }
}
