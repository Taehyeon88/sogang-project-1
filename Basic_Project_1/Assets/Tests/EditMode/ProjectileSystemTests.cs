using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//ProjectileSystem 검증. 발사하면 투사체가 날고, 비행 시간(GameBalanceSO.ProjectileFlightTime)이 지나면 콜백을 한 번 부르고 풀에 반납하며, Clear는 콜백 없이 모두 반납하고, 콜백 도중 Clear가 불리면 남은 콜백을 버림을 확인한다.
public class ProjectileSystemTests
{
    private readonly List<GameObject> created = new();
    private ProjectileSystem system;
    private ProjectileCreator creator;

    [SetUp]
    public void SetUp()
    {
        TestDataSystem.Make(created);
        system = TestCreators.ProjectileSystem(created, out creator);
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
    public void 발사하면_날아가고_비행_시간이_지나면_콜백을_한_번_부르고_반납한다()
    {
        int arrived = 0;

        system.Launch(Vector3.zero, new Vector3(4f, 0f, 0f), () => arrived++);
        Assert.AreEqual(1, system.ActiveCount);
        Assert.AreEqual(1, TestCreators.Root(creator, "Projectiles").childCount);

        system.Tick(0.2f);
        Assert.AreEqual(0, arrived);
        Assert.AreEqual(1, system.ActiveCount);

        system.Tick(0.2f);
        Assert.AreEqual(1, arrived);
        Assert.AreEqual(0, system.ActiveCount);
        Assert.AreEqual(0, TestCreators.Root(creator, "Projectiles").childCount);

        system.Tick(1f);
        Assert.AreEqual(1, arrived);
    }

    [Test]
    public void Clear는_콜백_없이_모두_반납한다()
    {
        int arrived = 0;
        system.Launch(Vector3.zero, Vector3.right, () => arrived++);
        system.Launch(Vector3.zero, Vector3.right, () => arrived++);

        system.Clear();
        system.Tick(1f);

        Assert.AreEqual(0, arrived);
        Assert.AreEqual(0, system.ActiveCount);
        Assert.AreEqual(0, TestCreators.Root(creator, "Projectiles").childCount);
    }

    [Test]
    public void 콜백_도중_Clear가_불리면_남은_콜백은_버린다()
    {
        int arrived = 0;
        system.Launch(Vector3.zero, Vector3.right, () =>
        {
            arrived++;
            system.Clear();
        });
        system.Launch(Vector3.zero, Vector3.right, () => arrived++);

        system.Tick(1f);

        Assert.AreEqual(1, arrived);
        Assert.AreEqual(0, system.ActiveCount);
    }
}
