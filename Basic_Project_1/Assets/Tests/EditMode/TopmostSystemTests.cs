using NUnit.Framework;
using UnityEngine;

//F20 TopmostSystem 검증. 토글이 상태를 뒤집고 값과 함께 이벤트를 내는지, 같은 값 요청은 무시하는지 확인한다(에디터에서 NativeWindow는 아무 일도 하지 않는다).
public class TopmostSystemTests
{
    private GameObject go;
    private TopmostSystem system;
    private int events;
    private bool lastValue;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("TopmostSystemTest");
        system = go.AddComponent<TopmostSystem>();
        events = 0;
        system.OnTopmostChanged += value =>
        {
            events++;
            lastValue = value;
        };
    }

    [TearDown]
    public void TearDown()
    {
        if (go != null) Object.DestroyImmediate(go);
    }

    [Test]
    public void 토글하면_상태가_뒤집히고_값과_함께_이벤트가_울린다()
    {
        system.ToggleTopmost();
        Assert.IsTrue(system.IsTopmost);
        Assert.AreEqual(1, events);
        Assert.IsTrue(lastValue);

        system.ToggleTopmost();
        Assert.IsFalse(system.IsTopmost);
        Assert.AreEqual(2, events);
        Assert.IsFalse(lastValue);
    }

    [Test]
    public void 같은_값으로_설정하면_이벤트가_울리지_않는다()
    {
        system.SetTopmost(false);

        Assert.IsFalse(system.IsTopmost);
        Assert.AreEqual(0, events);

        system.SetTopmost(true);
        system.SetTopmost(true);

        Assert.AreEqual(1, events);
    }
}
