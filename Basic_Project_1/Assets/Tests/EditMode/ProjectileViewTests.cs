using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//ProjectileView 검증. 포물선 중간 높이, 도착 위치·도착 판정, 진행 방향 기울기, 풀 반납 시 상태 초기화, 회전 투사체(SpinProjectileView)의 던진 방향별 회전을 확인한다.
public class ProjectileViewTests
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
        TestDataSystem.Clear();
    }

    [Test]
    public void 중간에는_포물선_높이만큼_올라가고_끝나면_도착점에_있다()
    {
        ProjectileView view = TestViews.Make<ProjectileView>(created);

        view.Launch(new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), 1f, 1f);
        Assert.AreEqual(0f, view.transform.position.x, delta);
        Assert.IsTrue(view.IsFlying);
        Assert.IsFalse(view.IsArrived);

        view.Tick(0.5f);
        Assert.AreEqual(2f, view.transform.position.x, delta);
        Assert.AreEqual(1f, view.transform.position.y, delta);
        Assert.IsFalse(view.IsArrived);

        view.Tick(0.5f);
        Assert.AreEqual(4f, view.transform.position.x, delta);
        Assert.AreEqual(0f, view.transform.position.y, delta);
        Assert.IsTrue(view.IsArrived);
    }

    [Test]
    public void 진행_방향으로_기운다()
    {
        ProjectileView view = TestViews.Make<ProjectileView>(created);

        view.Launch(Vector3.zero, new Vector3(4f, 0f, 0f), 1f, 1f);
        Assert.AreEqual(45f, view.transform.eulerAngles.z, 0.01f);

        view.Tick(0.5f);
        Assert.AreEqual(0f, Mathf.DeltaAngle(0f, view.transform.eulerAngles.z), 0.01f);

        view.Tick(0.5f);
        Assert.AreEqual(-45f, Mathf.DeltaAngle(0f, view.transform.eulerAngles.z), 0.01f);
    }

    [Test]
    public void 발사_전이나_초기화_뒤에는_움직이지_않는다()
    {
        ProjectileView view = TestViews.Make<ProjectileView>(created);
        view.Tick(1f);
        Assert.IsFalse(view.IsArrived);

        view.Launch(Vector3.zero, new Vector3(4f, 0f, 0f), 1f, 1f);
        view.ResetForReuse();
        Vector3 before = view.transform.position;
        view.Tick(1f);

        Assert.IsFalse(view.IsFlying);
        Assert.IsFalse(view.IsArrived);
        Assert.AreEqual(before, view.transform.position);
    }

    [Test]
    public void 회전_투사체는_오른쪽으로_던지면_시계_방향_왼쪽이면_반시계로_돈다()
    {
        Assert.AreEqual(-360f, SpinProjectileView.GetSpinAngle(Vector3.zero, Vector3.right, 0.5f, 720f), delta);
        Assert.AreEqual(360f, SpinProjectileView.GetSpinAngle(Vector3.zero, Vector3.left, 0.5f, 720f), delta);
        Assert.AreEqual(0f, SpinProjectileView.GetSpinAngle(Vector3.zero, Vector3.right, 0f, 720f), delta);
    }

    [Test]
    public void 회전_투사체도_같은_포물선으로_날아간다()
    {
        GameObject go = new("SpinForTest");
        created.Add(go);
        SpinProjectileView view = go.AddComponent<SpinProjectileView>();

        view.Launch(Vector3.zero, new Vector3(4f, 0f, 0f), 1f, 1f);
        view.Tick(0.5f);
        Assert.AreEqual(2f, view.transform.position.x, delta);
        Assert.AreEqual(1f, view.transform.position.y, delta);

        view.Tick(0.125f);
        Assert.AreEqual(-90f, Mathf.DeltaAngle(0f, view.transform.eulerAngles.z), 0.01f);
    }
}
