using NUnit.Framework;
using UnityEngine;

//F21 HudRevealSystem 검증. Evaluate로 입력을 직접 넣어 표시 상태와 이벤트 발행(변화 때만 1회)을 확인한다.
public class HudRevealSystemTests
{
    private GameObject go;
    private HudRevealSystem system;
    private int events;
    private bool lastValue;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("HudRevealSystemTest");
        system = go.AddComponent<HudRevealSystem>();
        events = 0;
        system.OnRevealChanged += value =>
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
    public void 초기에는_보이는_상태다()
    {
        Assert.IsTrue(system.IsRevealed);
    }

    [Test]
    public void 인벤토리가_열려_있으면_계속_보이고_이벤트가_없다()
    {
        system.Evaluate(true, false, 10f);

        Assert.IsTrue(system.IsRevealed);
        Assert.AreEqual(0, events);
    }

    [Test]
    public void 닫히고_영역_밖이면_지연_뒤_숨고_이벤트는_한_번_false다()
    {
        system.Evaluate(false, false, 0.1f);
        Assert.IsTrue(system.IsRevealed);
        Assert.AreEqual(0, events);

        system.Evaluate(false, false, 0.3f);
        system.Evaluate(false, false, 0.3f);

        Assert.IsFalse(system.IsRevealed);
        Assert.AreEqual(1, events);
        Assert.IsFalse(lastValue);
    }

    [Test]
    public void 숨은_뒤_영역에_들어오면_보이고_true_이벤트가_울린다()
    {
        system.Evaluate(false, false, 1f);
        events = 0;

        system.Evaluate(false, true, 0.016f);

        Assert.IsTrue(system.IsRevealed);
        Assert.AreEqual(1, events);
        Assert.IsTrue(lastValue);
    }

    [Test]
    public void 상태가_같으면_이벤트가_중복으로_울리지_않는다()
    {
        system.Evaluate(false, true, 0.016f);
        system.Evaluate(true, false, 0.016f);
        Assert.AreEqual(0, events);

        system.Evaluate(false, false, 1f);
        system.Evaluate(false, false, 1f);
        Assert.AreEqual(1, events);
    }

    [Test]
    public void 인벤토리를_여닫으면_모드_이벤트가_변화마다_한_번_울린다()
    {
        var modes = new System.Collections.Generic.List<bool>();
        system.OnInventoryModeChanged += open => modes.Add(open);

        system.Evaluate(true, false, 0.016f);
        system.Evaluate(true, false, 0.016f);
        system.Evaluate(false, false, 0.016f);
        system.Evaluate(false, false, 0.016f);

        CollectionAssert.AreEqual(new[] { true, false }, modes);
        Assert.IsFalse(system.IsInventoryOpen);
    }

    [Test]
    public void 모드_이벤트는_표시_이벤트보다_먼저_울린다()
    {
        system.Evaluate(false, false, 1f);
        var order = new System.Collections.Generic.List<string>();
        system.OnInventoryModeChanged += _ => order.Add("mode");
        system.OnRevealChanged += _ => order.Add("reveal");

        system.Evaluate(true, false, 0.016f);

        CollectionAssert.AreEqual(new[] { "mode", "reveal" }, order);
    }
}
