using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F11 DropView 검증. 초기 색·위치·이름, 회수 시작 전에는 움직이지 않음, 회수 시간 동안 목표로 이동·도착 판정을 확인한다.
public class DropViewTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private const float delta = 0.001f;

    private readonly List<GameObject> created = new();
    private readonly List<Object> assets = new();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        foreach (Object asset in assets)
        {
            if (asset != null) Object.DestroyImmediate(asset);
        }
        assets.Clear();
    }

    private DropView Make(Vector3 position, Color color)
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");
        DropView view = TestViews.Make<DropView>(created);
        view.Initialize(item, null, color, position);
        return view;
    }

    [Test]
    public void 초기화하면_위치와_희귀도_색과_아이템이_설정된다()
    {
        DropView view = Make(new Vector3(2f, -4f, 0f), Color.green);

        Assert.AreEqual(new Vector3(2f, -4f, 0f), view.transform.position);
        Assert.AreEqual(Color.green, view.IconColor);
        Assert.IsNotNull(view.Item);
        Assert.IsFalse(view.IsCollecting);
        Assert.IsFalse(view.IsCollected);
    }

    [Test]
    public void 회수를_시작하기_전에는_Tick을_해도_움직이지_않는다()
    {
        DropView view = Make(new Vector3(2f, -4f, 0f), Color.white);

        view.Tick(10f);

        Assert.AreEqual(new Vector3(2f, -4f, 0f), view.transform.position);
        Assert.IsFalse(view.IsCollected);
    }

    [Test]
    public void 회수가_시작되면_시간에_비례해_목표로_이동하고_끝나면_도착한다()
    {
        DropView view = Make(new Vector3(0f, 0f, 0f), Color.white);
        view.StartCollect(new Vector3(-4f, 0f, 0f), 0.5f);

        view.Tick(0.25f);
        Assert.AreEqual(-2f, view.transform.position.x, delta);
        Assert.IsFalse(view.IsCollected);

        view.Tick(0.25f);
        Assert.AreEqual(-4f, view.transform.position.x, delta);
        Assert.IsTrue(view.IsCollected);
    }

    [Test]
    public void 시간이_남아도_목표를_넘어가지_않는다()
    {
        DropView view = Make(Vector3.zero, Color.white);
        view.StartCollect(new Vector3(-4f, 1f, 0f), 0.5f);

        view.Tick(5f);

        Assert.AreEqual(-4f, view.transform.position.x, delta);
        Assert.AreEqual(1f, view.transform.position.y, delta);
    }

    private static SpriteRenderer IconOf(DropView view)
    {
        return (SpriteRenderer)new UnityEditor.SerializedObject(view).FindProperty("icon").objectReferenceValue;
    }

    // 프리팹에 빛기둥 자식이 아직 없어도 검증되도록 인스턴스에만 빛기둥 부품을 붙인다
    private void WireBeam(DropView view)
    {
        GameObject child = new("beam");
        child.transform.SetParent(view.transform);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        SpriteFrameAnimator animator = child.AddComponent<SpriteFrameAnimator>();
        UnityEditor.SerializedObject animatorObj = new(animator);
        animatorObj.FindProperty("target").objectReferenceValue = renderer;
        animatorObj.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SerializedObject viewObj = new(view);
        viewObj.FindProperty("beam").objectReferenceValue = animator;
        viewObj.ApplyModifiedPropertiesWithoutUndo();
    }

    private DropView MakeWithBeam(VfxClipSO beamClip, Color color)
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");
        DropView view = TestViews.Make<DropView>(created);
        WireBeam(view);
        view.Initialize(item, null, color, Vector3.zero, beamClip);
        return view;
    }

    [Test]
    public void 빛기둥이_있으면_아이콘은_숨기고_색은_유지한다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 2, 0.1f, true);
        DropView view = MakeWithBeam(clip, Color.green);

        Assert.IsFalse(IconOf(view).enabled);
        Assert.AreEqual(Color.green, view.IconColor);
    }

    [Test]
    public void 빛기둥이_없으면_아이콘이_보인다()
    {
        DropView view = MakeWithBeam(null, Color.green);

        Assert.IsTrue(IconOf(view).enabled);
    }

    [Test]
    public void 반납하면_아이콘이_다시_보인다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 2, 0.1f, true);
        DropView view = MakeWithBeam(clip, Color.green);

        view.ResetForReuse();

        Assert.IsTrue(IconOf(view).enabled);
    }
}
