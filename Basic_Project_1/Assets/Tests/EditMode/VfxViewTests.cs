using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F24 VfxView 검증. 한 번 재생 클립은 끝나면 완료, 재생 시간이 있으면 반복 클립도 그 시간에 끝남, 재생 시간 0인 반복 클립은 한 바퀴 뒤 끝남, 컷의 위치 오프셋·크기 적용, 완료 콜백은 한 번, 재사용 초기화를 확인한다.
public class VfxViewTests
{
    private const float delta = 0.001f;

    private readonly List<Object> assets = new();
    private readonly List<GameObject> created = new();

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

    [Test]
    public void 한_번짜리_클립은_재생이_끝나면_완료를_한_번_알린다()
    {
        VfxView view = TestVfx.View(created);
        int finished = 0;
        view.Play(TestVfx.Cue(TestVfx.Clip(assets, 3, 0.1f, false)), Vector3.zero, _ => finished++);

        TestVfx.Tick(view, 0.25f);
        Assert.AreEqual(0, finished);
        Assert.IsTrue(view.IsPlaying);

        TestVfx.Tick(view, 0.1f);
        Assert.AreEqual(1, finished);
        Assert.IsFalse(view.IsPlaying);

        TestVfx.Tick(view, 1f);
        Assert.AreEqual(1, finished);
    }

    [Test]
    public void 재생_시간이_있으면_반복_클립은_그_시간까지_반복하다_끝난다()
    {
        VfxView view = TestVfx.View(created);
        int finished = 0;
        view.Play(TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, true), duration: 1f), Vector3.zero, _ => finished++);

        for (int i = 0; i < 9; i++) TestVfx.Tick(view, 0.1f);
        Assert.AreEqual(0, finished);
        Assert.IsTrue(view.IsPlaying);

        TestVfx.Tick(view, 0.15f);
        Assert.AreEqual(1, finished);
        Assert.IsFalse(view.IsPlaying);
    }

    [Test]
    public void 재생_시간이_0인_반복_클립은_한_바퀴_뒤_끝난다()
    {
        VfxView view = TestVfx.View(created);
        int finished = 0;
        view.Play(TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, true)), Vector3.zero, _ => finished++);

        TestVfx.Tick(view, 0.15f);
        Assert.AreEqual(0, finished);

        TestVfx.Tick(view, 0.1f);
        Assert.AreEqual(1, finished);
    }

    [Test]
    public void 재생_시간이_한_번_재생보다_짧으면_그_시간에_끝난다()
    {
        VfxView view = TestVfx.View(created);
        int finished = 0;
        view.Play(TestVfx.Cue(TestVfx.Clip(assets, 5, 0.2f, false), duration: 0.3f), Vector3.zero, _ => finished++);

        TestVfx.Tick(view, 0.35f);

        Assert.AreEqual(1, finished);
    }

    [Test]
    public void 위치에_오프셋을_더하고_크기를_적용한다()
    {
        VfxView view = TestVfx.View(created);
        VfxCue cue = TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, false), scale: 2.5f, offset: new Vector3(0f, 1.5f, 0f));

        view.Play(cue, new Vector3(3f, -4f, 0f));

        Assert.AreEqual(3f, view.transform.position.x, delta);
        Assert.AreEqual(-2.5f, view.transform.position.y, delta);
        Assert.AreEqual(2.5f, view.transform.localScale.x, delta);
        Assert.AreEqual(2.5f, view.transform.localScale.y, delta);
        Assert.AreSame(cue, view.Cue);
        Assert.IsTrue(view.GetComponent<SpriteRenderer>().enabled);
    }

    [Test]
    public void 끝나면_렌더러가_숨겨지고_초기화하면_크기가_원래대로_돌아온다()
    {
        VfxView view = TestVfx.View(created);
        view.Play(TestVfx.Cue(TestVfx.Clip(assets, 2, 0.1f, false), scale: 3f), Vector3.zero);
        TestVfx.Tick(view, 1f);
        Assert.IsFalse(view.GetComponent<SpriteRenderer>().enabled);

        view.ResetForReuse();

        Assert.IsFalse(view.IsPlaying);
        Assert.IsNull(view.Cue);
        Assert.AreEqual(1f, view.transform.localScale.x, delta);
    }
}
