using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 SpriteFrameAnimator·RarityLookup.GetDropBeam 검증. 반복 재생 순환, 한 번 재생 후 숨김, 빈 클립 숨김, 프레임 시간, 등급별 빛기둥 조회를 확인한다.
public class SpriteFrameAnimatorTests
{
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

    private SpriteFrameAnimator MakeAnimator(out SpriteRenderer renderer)
    {
        GameObject go = new("animator");
        created.Add(go);
        renderer = go.AddComponent<SpriteRenderer>();
        SpriteFrameAnimator animator = go.AddComponent<SpriteFrameAnimator>();
        SerializedObject obj = new(animator);
        obj.FindProperty("target").objectReferenceValue = renderer;
        obj.ApplyModifiedPropertiesWithoutUndo();
        return animator;
    }

    [Test]
    public void 재생하면_첫_프레임을_보이고_프레임_시간마다_넘어간다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 3, 0.1f, true);
        SpriteFrameAnimator animator = MakeAnimator(out SpriteRenderer renderer);

        animator.Play(clip);
        Assert.IsTrue(renderer.enabled);
        Assert.AreEqual(clip.Frames[0], renderer.sprite);

        animator.Tick(0.05f);
        Assert.AreEqual(0, animator.FrameIndex);
        animator.Tick(0.06f);
        Assert.AreEqual(1, animator.FrameIndex);
        Assert.AreEqual(clip.Frames[1], renderer.sprite);
    }

    [Test]
    public void 반복_클립은_마지막_프레임_뒤_처음으로_돌아간다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 3, 0.1f, true);
        SpriteFrameAnimator animator = MakeAnimator(out SpriteRenderer renderer);
        animator.Play(clip);

        animator.Tick(0.31f);

        Assert.IsTrue(animator.IsPlaying);
        Assert.IsTrue(renderer.enabled);
        Assert.AreEqual(0, animator.FrameIndex);
    }

    [Test]
    public void 한_번짜리_클립은_끝나면_멈추고_렌더러를_숨긴다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 3, 0.1f, false);
        SpriteFrameAnimator animator = MakeAnimator(out SpriteRenderer renderer);
        animator.Play(clip);

        animator.Tick(0.25f);
        Assert.IsTrue(animator.IsPlaying);
        Assert.AreEqual(2, animator.FrameIndex);

        animator.Tick(0.1f);
        Assert.IsFalse(animator.IsPlaying);
        Assert.IsFalse(renderer.enabled);
    }

    [Test]
    public void 클립이_없으면_렌더러를_숨긴다()
    {
        SpriteFrameAnimator animator = MakeAnimator(out SpriteRenderer renderer);
        renderer.enabled = true;

        animator.Play(null);

        Assert.IsFalse(animator.IsPlaying);
        Assert.IsFalse(renderer.enabled);
    }

    [Test]
    public void Stop을_하면_렌더러를_숨기고_Tick을_무시한다()
    {
        VfxClipSO clip = TestVfx.Clip(assets, 3, 0.1f, true);
        SpriteFrameAnimator animator = MakeAnimator(out SpriteRenderer renderer);
        animator.Play(clip);

        animator.Stop();
        animator.Tick(1f);

        Assert.IsFalse(animator.IsPlaying);
        Assert.IsFalse(renderer.enabled);
    }

    [Test]
    public void 등급_빛기둥을_등급별로_찾고_없으면_null이다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        assets.Add(table);
        VfxClipSO beam = TestVfx.Clip(assets, 2, 0.1f, true);
        TestVfx.SetDropBeam(table, RarityType.RARE, beam);

        Assert.AreEqual(beam, RarityLookup.GetDropBeam(table, RarityType.RARE));
        Assert.IsNull(RarityLookup.GetDropBeam(table, RarityType.COMMON));
        Assert.IsNull(RarityLookup.GetDropBeam(table, RarityType.LEGENDARY));
        Assert.IsNull(RarityLookup.GetDropBeam(null, RarityType.RARE));
    }
}
