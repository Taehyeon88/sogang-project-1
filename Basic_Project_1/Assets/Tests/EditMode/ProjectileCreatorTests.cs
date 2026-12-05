using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//ProjectileCreator 검증. 꺼내면 활성 루트 아래에 켜지고, 반납하면 비행 상태가 지워진 채 풀 루트에 꺼져 보관되며, 다시 꺼내면 같은 인스턴스를 재사용함을 확인한다.
public class ProjectileCreatorTests
{
    private readonly List<GameObject> created = new();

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
    public void 꺼내면_활성_루트_아래에_켜지고_반납하면_풀에_꺼져_보관된다()
    {
        ProjectileCreator creator = TestCreators.Projectile(created);

        ProjectileView view = creator.GetProjectile();
        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Projectiles"), view.transform.parent);

        view.Launch(Vector3.zero, Vector3.right, 1f, 1f);
        creator.ReleaseProjectile(view);

        Assert.IsFalse(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Pool"), view.transform.parent);
        Assert.IsFalse(view.IsFlying);
    }

    [Test]
    public void 반납한_투사체를_다시_꺼내_재사용한다()
    {
        ProjectileCreator creator = TestCreators.Projectile(created);
        ProjectileView first = creator.GetProjectile();
        creator.ReleaseProjectile(first);

        ProjectileView second = creator.GetProjectile();

        Assert.AreSame(first, second);
        Assert.IsTrue(second.gameObject.activeSelf);
    }
}
