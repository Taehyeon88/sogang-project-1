using NUnit.Framework;
using UnityEngine;

//F12 PopupPlacer 검증. 기본 위치(대상 오른쪽 위), 오른쪽 넘침 시 왼쪽 뒤집기, 아래 넘침 시 위로 올리기, 화면 가장자리 클램프를 확인한다.
public class PopupPlacerTests
{
    private static readonly Vector2 screen = new Vector2(1920f, 1080f);
    private static readonly Vector2 popup = new Vector2(200f, 100f);

    [Test]
    public void 기본은_대상_오른쪽_위에_붙는다()
    {
        Vector2 result = PopupPlacer.Place(new Rect(100f, 100f, 50f, 50f), popup, screen, 10f);

        Assert.AreEqual(160f, result.x, 0.001f);
        Assert.AreEqual(150f, result.y, 0.001f);
    }

    [Test]
    public void 오른쪽이_넘치면_대상_왼쪽으로_뒤집는다()
    {
        Vector2 result = PopupPlacer.Place(new Rect(1800f, 500f, 50f, 50f), popup, screen, 10f);

        Assert.AreEqual(1590f, result.x, 0.001f);
        Assert.AreEqual(550f, result.y, 0.001f);
    }

    [Test]
    public void 아래가_넘치면_위로_올려_화면_안에_맞춘다()
    {
        Vector2 result = PopupPlacer.Place(new Rect(100f, 20f, 50f, 30f), popup, screen, 10f);

        Assert.AreEqual(100f, result.y, 0.001f);
    }

    [Test]
    public void 위가_넘치면_화면_위쪽에_맞춘다()
    {
        Vector2 result = PopupPlacer.Place(new Rect(100f, 1060f, 50f, 100f), popup, screen, 10f);

        Assert.AreEqual(1080f, result.y, 0.001f);
    }

    [Test]
    public void 왼쪽으로_뒤집어도_화면_밖이면_왼쪽_가장자리에_맞춘다()
    {
        Vector2 narrow = new Vector2(300f, 1080f);

        Vector2 result = PopupPlacer.Place(new Rect(100f, 500f, 150f, 50f), new Vector2(200f, 100f), narrow, 10f);

        Assert.GreaterOrEqual(result.x, 0f);
        Assert.LessOrEqual(result.x + 200f, 300f);
    }

    [Test]
    public void 보조_상자는_팝업이_대상_오른쪽이면_팝업_오른쪽에_붙는다()
    {
        Rect target = new Rect(100f, 100f, 50f, 50f);
        Rect popupRect = new Rect(160f, 50f, 200f, 100f);

        Assert.AreEqual(366f, PopupPlacer.PlaceSide(popupRect, target, 260f, 6f, 1920f), 0.001f);
    }

    [Test]
    public void 보조_상자는_팝업이_대상_왼쪽이면_팝업_왼쪽에_붙는다()
    {
        Rect target = new Rect(1000f, 100f, 50f, 50f);
        Rect popupRect = new Rect(790f, 50f, 200f, 100f);

        Assert.AreEqual(524f, PopupPlacer.PlaceSide(popupRect, target, 260f, 6f, 1920f), 0.001f);
    }

    [Test]
    public void 보조_상자는_먼_쪽이_화면_밖이면_반대쪽에_붙는다()
    {
        Rect target = new Rect(1500f, 100f, 50f, 50f);
        Rect rightPopup = new Rect(1560f, 50f, 200f, 100f);
        Assert.AreEqual(1294f, PopupPlacer.PlaceSide(rightPopup, target, 260f, 6f, 1920f), 0.001f);

        Rect nearEdge = new Rect(100f, 100f, 50f, 50f);
        Rect leftPopup = new Rect(10f, 50f, 80f, 100f);
        Assert.AreEqual(96f, PopupPlacer.PlaceSide(leftPopup, nearEdge, 260f, 6f, 1920f), 0.001f);
    }

    [Test]
    public void 아래_배치는_대상_왼쪽_x에_대상_아래로_margin만큼_띄운다()
    {
        Vector2 result = PopupPlacer.PlaceBelow(new Rect(100f, 500f, 50f, 30f), popup, screen, 10f);

        Assert.AreEqual(100f, result.x, 0.001f);
        Assert.AreEqual(490f, result.y, 0.001f);
    }

    [Test]
    public void 아래_배치는_아래가_넘치면_대상_위로_뒤집는다()
    {
        Vector2 result = PopupPlacer.PlaceBelow(new Rect(100f, 50f, 50f, 30f), popup, screen, 10f);

        Assert.AreEqual(100f + 0f, result.x, 0.001f);
        Assert.AreEqual(80f + 10f + 100f, result.y, 0.001f);
    }

    [Test]
    public void 아래_배치는_오른쪽이_넘치면_x를_화면_안으로_맞춘다()
    {
        Vector2 result = PopupPlacer.PlaceBelow(new Rect(1900f, 500f, 50f, 30f), popup, screen, 10f);

        Assert.AreEqual(1720f, result.x, 0.001f);
    }
}
