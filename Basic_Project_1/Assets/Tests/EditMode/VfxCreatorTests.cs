using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 VfxCreator 검증. 컷·클립이 비면 무시, 재생하면 활성 이펙트로 등록, 끝난 이펙트는 풀로 반납돼 다시 쓰임을 확인한다.
public class VfxCreatorTests
{
    private const float delta = 0.001f;

    private readonly List<Object> assets = new();
    private readonly List<GameObject> created = new();
    private VfxCreator creator;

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

    private void Setup()
    {
        VfxView prefab = TestVfx.View(created);
        prefab.gameObject.SetActive(false);

        GameObject creatorObject = new("VfxCreatorForTest");
        created.Add(creatorObject);
        creator = creatorObject.AddComponent<VfxCreator>();
        GameObject poolRoot = new("Pool");
        poolRoot.transform.SetParent(creatorObject.transform, false);

        SerializedObject so = new(creator);
        so.FindProperty("prefab").objectReferenceValue = prefab;
        so.FindProperty("poolRoot").objectReferenceValue = poolRoot.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [Test]
    public void 컷이_없거나_클립이_비어_있으면_재생하지_않는다()
    {
        Setup();

        creator.Play(null, Vector3.zero);
        creator.Play(TestVfx.Cue(null), Vector3.zero);

        Assert.AreEqual(0, creator.ActiveViews.Count);
    }

    [Test]
    public void 재생하면_컷_위치에_활성_이펙트가_생긴다()
    {
        Setup();
        VfxCue cue = TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, false), scale: 2f, offset: new Vector3(0f, 1f, 0f));

        creator.Play(cue, new Vector3(1f, 2f, 0f));

        Assert.AreEqual(1, creator.ActiveViews.Count);
        VfxView view = creator.ActiveViews[0];
        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(cue, view.Cue);
        Assert.AreEqual(1f, view.transform.position.x, delta);
        Assert.AreEqual(3f, view.transform.position.y, delta);
        Assert.AreEqual(2f, view.transform.localScale.x, delta);
    }

    [Test]
    public void 끝난_이펙트는_풀로_반납되고_다음_재생에_재사용된다()
    {
        Setup();
        VfxCue cue = TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, false));
        creator.Play(cue, Vector3.zero);
        VfxView first = creator.ActiveViews[0];

        TestVfx.Tick(first, 1f);

        Assert.AreEqual(0, creator.ActiveViews.Count);
        Assert.IsFalse(first.gameObject.activeSelf);

        creator.Play(cue, Vector3.one);

        Assert.AreEqual(1, creator.ActiveViews.Count);
        Assert.AreSame(first, creator.ActiveViews[0]);
        Assert.IsTrue(first.gameObject.activeSelf);
        Assert.IsTrue(first.IsPlaying);
    }

    [Test]
    public void 동시에_여러_개를_재생하면_각각_다른_이펙트를_쓴다()
    {
        Setup();
        VfxCue cue = TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, false));

        creator.Play(cue, Vector3.zero);
        creator.Play(cue, Vector3.one);

        Assert.AreEqual(2, creator.ActiveViews.Count);
        Assert.AreNotSame(creator.ActiveViews[0], creator.ActiveViews[1]);
    }
}
