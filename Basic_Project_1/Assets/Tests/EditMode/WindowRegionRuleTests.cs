using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//WindowRegionRule 검증. 화면 좌표(아래 원점)→창 좌표(위 원점) 변환, 여유, 화면 클램프, 빈 사각형 제거, 같음 비교를 확인한다.
public class WindowRegionRuleTests
{
    [Test]
    public void 화면_아래쪽_사각형은_창_좌표에서_아래쪽에_온다()
    {
        bool ok = WindowRegionRule.TryToWindowRect(new Rect(100f, 0f, 200f, 50f), 1280, 720, 0f, out RectInt result);

        Assert.IsTrue(ok);
        Assert.AreEqual(new RectInt(100, 670, 200, 50), result);
    }

    [Test]
    public void 여유만큼_사방으로_커진다()
    {
        WindowRegionRule.TryToWindowRect(new Rect(100f, 100f, 200f, 50f), 1280, 720, 10f, out RectInt result);

        Assert.AreEqual(new RectInt(90, 560, 220, 70), result);
    }

    [Test]
    public void 화면_밖으로_나간_부분은_잘린다()
    {
        WindowRegionRule.TryToWindowRect(new Rect(-50f, -50f, 2000f, 2000f), 1280, 720, 20f, out RectInt result);

        Assert.AreEqual(new RectInt(0, 0, 1280, 720), result);
    }

    [Test]
    public void 화면_밖에_완전히_벗어난_사각형은_빈_것으로_버린다()
    {
        bool ok = WindowRegionRule.TryToWindowRect(new Rect(2000f, 100f, 50f, 50f), 1280, 720, 0f, out _);

        Assert.IsFalse(ok);
    }

    [Test]
    public void Build는_빈_사각형을_빼고_순서를_유지한다()
    {
        List<(Rect rect, float margin)> input = new List<(Rect rect, float margin)>
        {
            (new Rect(0f, 0f, 100f, 100f), 0f),
            (new Rect(5000f, 0f, 10f, 10f), 0f),
            (new Rect(200f, 200f, 50f, 50f), 0f),
        };

        List<RectInt> result = WindowRegionRule.Build(input, 1280, 720);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(new RectInt(0, 620, 100, 100), result[0]);
        Assert.AreEqual(new RectInt(200, 470, 50, 50), result[1]);
    }

    [Test]
    public void FromCorners는_네_코너를_감싸는_사각형을_돌려준다()
    {
        Vector3[] corners = { new Vector3(10f, 20f, 0f), new Vector3(10f, 60f, 0f), new Vector3(110f, 60f, 0f), new Vector3(110f, 20f, 0f) };

        Rect rect = WindowRegionRule.FromCorners(corners);

        Assert.AreEqual(new Rect(10f, 20f, 100f, 40f), rect);
    }

    [Test]
    public void AreSame은_내용과_순서가_같을_때만_true다()
    {
        List<RectInt> a = new List<RectInt> { new RectInt(0, 0, 10, 10), new RectInt(5, 5, 10, 10) };
        List<RectInt> same = new List<RectInt> { new RectInt(0, 0, 10, 10), new RectInt(5, 5, 10, 10) };
        List<RectInt> other = new List<RectInt> { new RectInt(0, 0, 10, 10), new RectInt(5, 5, 11, 10) };

        Assert.IsTrue(WindowRegionRule.AreSame(a, same));
        Assert.IsFalse(WindowRegionRule.AreSame(a, other));
        Assert.IsFalse(WindowRegionRule.AreSame(a, null));
        Assert.IsTrue(WindowRegionRule.AreSame(null, null));
    }
}
