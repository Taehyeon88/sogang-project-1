using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

//F24 UIFrameAnimator 검증. 프레임 넘김, 반복 클립 순환, 한 번짜리 끝에서 이미지 숨김, 시작 프레임, 클립 없음 처리를 확인한다.
public class UIFrameAnimatorTests
{
    private readonly List<GameObject> createdObjects = new();
    private readonly List<Object> created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in createdObjects)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        foreach (Object obj in created)
        {
            if (obj != null) Object.DestroyImmediate(obj);
        }
        createdObjects.Clear();
        created.Clear();
    }

    private UIFrameAnimator Make(out Image image)
    {
        GameObject go = new("Anim", typeof(RectTransform), typeof(Image), typeof(UIFrameAnimator));
        createdObjects.Add(go);
        image = go.GetComponent<Image>();
        return go.GetComponent<UIFrameAnimator>();
    }

    [Test]
    public void 재생하면_첫_프레임이_보이고_시간이_지나면_다음_프레임으로_넘어간다()
    {
        UIFrameAnimator animator = Make(out Image image);
        VfxClipSO clip = TestVfx.Clip(created, 3, 0.1f, false);

        animator.Play(clip);
        Assert.IsTrue(animator.IsPlaying);
        Assert.IsTrue(image.enabled);
        Assert.AreSame(clip.Frames[0], image.sprite);
        Assert.IsFalse(image.raycastTarget);
        Assert.IsTrue(image.preserveAspect);

        animator.Tick(0.15f);
        Assert.AreEqual(1, animator.FrameIndex);
        Assert.AreSame(clip.Frames[1], image.sprite);
    }

    [Test]
    public void 반복_클립은_처음으로_돌아가고_한_번짜리는_끝나면_이미지를_숨긴다()
    {
        UIFrameAnimator loop = Make(out Image loopImage);
        loop.Play(TestVfx.Clip(created, 2, 0.1f, true));
        loop.Tick(0.25f);
        Assert.IsTrue(loop.IsPlaying);
        Assert.AreEqual(0, loop.FrameIndex);
        Assert.IsTrue(loopImage.enabled);

        UIFrameAnimator once = Make(out Image onceImage);
        once.Play(TestVfx.Clip(created, 2, 0.1f, false));
        once.Tick(0.25f);
        Assert.IsFalse(once.IsPlaying);
        Assert.IsFalse(onceImage.enabled);
    }

    [Test]
    public void 시작_프레임을_지정하면_그_프레임부터_재생하고_범위를_벗어나면_맞춘다()
    {
        UIFrameAnimator animator = Make(out Image image);
        VfxClipSO clip = TestVfx.Clip(created, 3, 0.1f, true);

        animator.Play(clip, 2);
        Assert.AreSame(clip.Frames[2], image.sprite);

        animator.Play(clip, 9);
        Assert.AreEqual(2, animator.FrameIndex);
    }

    [Test]
    public void 클립이_없으면_재생하지_않고_이미지를_숨긴다()
    {
        UIFrameAnimator animator = Make(out Image image);

        animator.Play(null);

        Assert.IsFalse(animator.IsPlaying);
        Assert.IsFalse(image.enabled);
    }
}
