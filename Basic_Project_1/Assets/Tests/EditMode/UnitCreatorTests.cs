using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//UnitCreator 검증. 꺼내면 활성·활성 루트 하위, 반납하면 비활성·풀 루트 하위, 반납 후 다시 꺼내면 같은 인스턴스 재사용, 재사용 시 이전 상태 초기화를 확인한다.
public class UnitCreatorTests
{
    private readonly List<GameObject> created = new();
    private UnitCreator creator;

    [SetUp]
    public void SetUp()
    {
        creator = TestCreators.Unit(created);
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

    private static CombatActor Actor()
    {
        return new CombatActor(80f, 12f, 5f, 1.2f, 6f, 2.5f, 1f, 0f);
    }

    [Test]
    public void 유닛을_꺼내면_활성_상태로_유닛_루트_아래에_있다()
    {
        UnitView view = creator.GetUnit();

        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Units"), view.transform.parent);
    }

    [Test]
    public void 적을_꺼내면_활성_상태로_적_루트_아래에_있다()
    {
        EnemyView view = creator.GetEnemy();

        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Enemies"), view.transform.parent);
    }

    [Test]
    public void 반납하면_비활성_상태로_풀_루트_아래에_보관된다()
    {
        UnitView view = creator.GetUnit();

        creator.ReleaseUnit(view);

        Assert.IsFalse(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Pool"), view.transform.parent);
    }

    [Test]
    public void 반납_후_다시_꺼내면_같은_인스턴스를_재사용한다()
    {
        EnemyView first = creator.GetEnemy();
        creator.ReleaseEnemy(first);

        EnemyView second = creator.GetEnemy();

        Assert.AreSame(first, second);
        Assert.IsTrue(second.gameObject.activeSelf);
    }

    [Test]
    public void 반납되지_않은_동안에는_새_인스턴스를_만든다()
    {
        UnitView first = creator.GetUnit();
        UnitView second = creator.GetUnit();

        Assert.AreNotSame(first, second);
    }

    [Test]
    public void 재사용된_유닛은_강조_버프_원본_무기_기록이_지워져_있다()
    {
        UnitClassSO unitClass = TestSoFactory.UnitClass(className: "궁수");
        UnitView view = creator.GetUnit();
        view.Initialize(Actor(), unitClass, 0f, 7);
        view.SetHighlighted(true);
        view.SetAttackBuffed(true);
        view.PlayChangeGlow();
        creator.ReleaseUnit(view);

        UnitView reused = creator.GetUnit();

        Assert.AreSame(view, reused);
        Assert.IsFalse(reused.IsHighlighted);
        Assert.IsFalse(reused.IsAttackBuffed);
        Assert.AreEqual(-1, reused.SourceWeaponId);
        Assert.AreEqual(0, reused.GlowPlayCount);
    }

    [Test]
    public void 재사용된_유닛을_다시_초기화하면_자식을_새로_만들지_않고_값만_바뀐다()
    {
        UnitView view = creator.GetUnit();
        view.Initialize(Actor(), TestSoFactory.UnitClass(className: "궁수"), 0f, 1);
        int childCount = view.transform.childCount;
        creator.ReleaseUnit(view);

        UnitView reused = creator.GetUnit();
        reused.Initialize(Actor(), TestSoFactory.UnitClass(className: "전사"), 0f, 2);

        Assert.AreEqual(childCount, reused.transform.childCount);
        Assert.AreEqual("전사", reused.LabelText);
        Assert.AreEqual(2, reused.SourceWeaponId);
    }

    [Test]
    public void 쓰러진_적을_재사용하면_다시_보인다()
    {
        EnemyView view = creator.GetEnemy();
        view.Initialize(Actor(), TestSoFactory.EnemyData(), 0f);
        view.Actor.TakeDamage(1000f);
        view.Refresh();
        Assert.IsFalse(view.IsVisible);
        creator.ReleaseEnemy(view);

        EnemyView reused = creator.GetEnemy();
        reused.Initialize(Actor(), TestSoFactory.EnemyData(), 0f);

        Assert.IsTrue(reused.IsVisible);
    }

    [Test]
    public void 꺼낸_적_없는_종류를_반납해도_오류가_없다()
    {
        Assert.DoesNotThrow(() => creator.ReleaseUnit(null));
        Assert.DoesNotThrow(() => creator.ReleaseEnemy(null));
    }
}
