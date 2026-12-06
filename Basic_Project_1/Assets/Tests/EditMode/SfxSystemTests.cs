using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F22 SfxSystem 검증. 볼륨 clamp·이벤트, 백그라운드 토글 이벤트와 클립이 없어도 예외가 없는지 확인한다(실제 재생음은 Play에서만 확인 가능).
public class SfxSystemTests
{
    private readonly List<GameObject> created = new();
    private SfxSystem sfx;
    private float savedListenerVolume;

    [SetUp]
    public void SetUp()
    {
        savedListenerVolume = AudioListener.volume;
        GameObject go = new("SfxForTest");
        created.Add(go);
        sfx = go.AddComponent<SfxSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        AudioListener.volume = savedListenerVolume;
    }

    [Test]
    public void 시작_볼륨은_1이고_백그라운드는_켜져_있다()
    {
        Assert.AreEqual(1f, sfx.Volume, 0.0001f);
        Assert.IsTrue(sfx.IsBackgroundOn);
    }

    [Test]
    public void SetVolume은_0에서_1로_맞추고_이벤트를_발행한다()
    {
        List<float> events = new();
        sfx.OnVolumeChanged += v => events.Add(v);

        sfx.SetVolume(0.5f);
        sfx.SetVolume(-3f);
        sfx.SetVolume(7f);

        Assert.AreEqual(1f, sfx.Volume, 0.0001f);
        Assert.AreEqual(3, events.Count);
        Assert.AreEqual(0.5f, events[0], 0.0001f);
        Assert.AreEqual(0f, events[1], 0.0001f);
        Assert.AreEqual(1f, events[2], 0.0001f);
    }

    [Test]
    public void 같은_볼륨이면_이벤트를_발행하지_않는다()
    {
        int count = 0;
        sfx.OnVolumeChanged += _ => count++;

        sfx.SetVolume(1f);

        Assert.AreEqual(0, count);
    }

    [Test]
    public void SetVolume은_AudioListener_볼륨에_반영된다()
    {
        sfx.SetVolume(0.25f);

        Assert.AreEqual(0.25f, AudioListener.volume, 0.0001f);
    }

    [Test]
    public void ToggleBackground는_바꾸고_이벤트를_발행한다()
    {
        List<bool> events = new();
        sfx.OnBackgroundChanged += on => events.Add(on);

        sfx.ToggleBackground();
        sfx.ToggleBackground();
        sfx.SetBackground(true);

        Assert.IsTrue(sfx.IsBackgroundOn);
        CollectionAssert.AreEqual(new[] { false, true }, events);
    }

    [Test]
    public void 라이브러리와_클립이_없어도_예외_없이_동작한다()
    {
        Assert.DoesNotThrow(() =>
        {
            TestLifecycle.Enable(sfx);
            sfx.SetVolume(0.3f);
            sfx.ToggleBackground();
            TestLifecycle.Disable(sfx);
        });
    }
}
