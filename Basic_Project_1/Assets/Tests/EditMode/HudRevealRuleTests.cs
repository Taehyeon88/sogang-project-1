using NUnit.Framework;
using UnityEngine;

//F21 HudRevealRule·HudRevealState 검증. 영역 판정과 숨김 지연 타이머를 확인한다.
public class HudRevealRuleTests
{
    private static readonly Rect Area = new Rect(100f, 100f, 200f, 50f);
    private const float Margin = 20f;

    [Test]
    public void 영역_안이면_true다()
    {
        Assert.IsTrue(HudRevealRule.IsInArea(true, new Vector2(150f, 125f), Area, Margin));
    }

    [Test]
    public void 여유를_더한_경계_정확히_위는_안쪽이다()
    {
        Assert.IsTrue(HudRevealRule.IsInArea(true, new Vector2(Area.xMin - Margin, Area.yMin - Margin), Area, Margin));
        Assert.IsTrue(HudRevealRule.IsInArea(true, new Vector2(Area.xMax + Margin, Area.yMax + Margin), Area, Margin));
    }

    [Test]
    public void 여유_바로_바깥은_false다()
    {
        Assert.IsFalse(HudRevealRule.IsInArea(true, new Vector2(Area.xMin - Margin - 0.01f, 125f), Area, Margin));
        Assert.IsFalse(HudRevealRule.IsInArea(true, new Vector2(150f, Area.yMax + Margin + 0.01f), Area, Margin));
        Assert.IsFalse(HudRevealRule.IsInArea(true, new Vector2(150f, Area.yMin - Margin - 0.01f), Area, Margin));
    }

    [Test]
    public void 커서가_창_밖이면_영역_안이어도_false다()
    {
        Assert.IsFalse(HudRevealRule.IsInArea(false, new Vector2(150f, 125f), Area, Margin));
    }

    [Test]
    public void 여유가_0이면_영역_경계만_안쪽이다()
    {
        Assert.IsTrue(HudRevealRule.IsInArea(true, new Vector2(Area.xMax, Area.yMax), Area, 0f));
        Assert.IsFalse(HudRevealRule.IsInArea(true, new Vector2(Area.xMax + 0.01f, Area.yMax), Area, 0f));
    }

    [Test]
    public void 보여야_하면_즉시_보인다()
    {
        var state = new HudRevealState(false);

        Assert.IsTrue(state.Update(true, 0f, 0.3f));
        Assert.IsTrue(state.IsVisible);
    }

    [Test]
    public void 지연_시간이_지나기_전에는_계속_보이고_지나면_숨는다()
    {
        var state = new HudRevealState(true);

        Assert.IsTrue(state.Update(false, 0.2f, 0.3f));
        Assert.IsFalse(state.Update(false, 0.1f, 0.3f));
        Assert.IsFalse(state.IsVisible);
    }

    [Test]
    public void 다시_보이면_타이머가_초기화된다()
    {
        var state = new HudRevealState(true);

        state.Update(false, 0.25f, 0.3f);
        state.Update(true, 0.01f, 0.3f);

        Assert.IsTrue(state.Update(false, 0.25f, 0.3f));
        Assert.IsFalse(state.Update(false, 0.1f, 0.3f));
    }

    [Test]
    public void 지연이_0이면_즉시_숨는다()
    {
        var state = new HudRevealState(true);

        Assert.IsFalse(state.Update(false, 0f, 0f));
    }
}
