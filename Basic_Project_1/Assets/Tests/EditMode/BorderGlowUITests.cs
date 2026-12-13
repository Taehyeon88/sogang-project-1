using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F24 BorderGlowUI·UIBorderGlow 셰이더 검증. 셰이더 필수 속성, Travel(켜짐·위상 진행·색), Flash(즉시 켜짐·시간에 따라 옅어짐·끝나면 꺼짐·도는 빛 없음), Hide, 인스턴스별 머티리얼 분리를 확인한다.
public class BorderGlowUITests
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

    [Test]
    public void 셰이더에_필요한_속성이_모두_있다()
    {
        Material material = TestBorderGlow.Material(created);

        foreach (string property in new[] { "_Color", "_Size", "_Thickness", "_Radius", "_Glow", "_Intensity", "_Phase", "_TravelLength", "_BaseAlpha", "_Shimmer", "_Clock" })
        {
            Assert.IsTrue(material.HasProperty(property), property);
        }
    }

    [Test]
    public void Travel은_켜지고_시간이_지나면_위상이_진행한다()
    {
        BorderGlowUI glow = TestBorderGlow.Template(createdObjects, created);

        glow.Travel(Color.yellow);
        float start = glow.Phase;
        glow.Tick(0.5f);

        Assert.IsTrue(glow.gameObject.activeSelf);
        Assert.IsTrue(glow.IsTravelling);
        Assert.AreEqual(Color.yellow, glow.GlowColor);
        Assert.AreNotEqual(start, glow.Phase);
        Assert.AreEqual(Color.yellow, glow.MaterialInstance.GetColor("_Color"));
        Assert.AreEqual(200f, glow.MaterialInstance.GetVector("_Size").x, 0.01f);
        Assert.Greater(glow.MaterialInstance.GetFloat("_TravelLength"), 0f);
    }

    [Test]
    public void Travel을_다시_불러도_위상이_이어진다()
    {
        BorderGlowUI glow = TestBorderGlow.Template(createdObjects, created);
        glow.Travel(Color.white);
        glow.Tick(0.3f);
        float phase = glow.Phase;

        glow.Travel(Color.red);

        Assert.AreEqual(phase, glow.Phase, 0.0001f);
    }

    [Test]
    public void Flash는_즉시_최대_밝기로_켜지고_옅어지다가_끝나면_꺼진다()
    {
        BorderGlowUI glow = TestBorderGlow.Template(createdObjects, created);

        glow.Flash(Color.red, 0.4f);

        Assert.IsTrue(glow.gameObject.activeSelf);
        Assert.IsTrue(glow.IsFlashing);
        Assert.IsFalse(glow.IsTravelling);
        Assert.AreEqual(1f, glow.Intensity, 0.0001f);
        Assert.AreEqual(0f, glow.MaterialInstance.GetFloat("_TravelLength"), 0.0001f);
        Assert.AreEqual(1f, glow.MaterialInstance.GetFloat("_BaseAlpha"), 0.0001f);

        glow.Tick(0.2f);
        Assert.Less(glow.Intensity, 1f);
        Assert.Greater(glow.Intensity, 0f);

        glow.Tick(0.3f);
        Assert.IsFalse(glow.IsFlashing);
        Assert.IsFalse(glow.gameObject.activeSelf);
    }

    [Test]
    public void Flash의_반짝임_값이_머티리얼에_들어간다()
    {
        BorderGlowUI glow = TestBorderGlow.Template(createdObjects, created);

        glow.Flash(Color.yellow, 0.5f, 0.6f);

        Assert.AreEqual(0.6f, glow.MaterialInstance.GetFloat("_Shimmer"), 0.0001f);
    }

    [Test]
    public void Hide는_꺼지고_Tick을_멈춘다()
    {
        BorderGlowUI glow = TestBorderGlow.Template(createdObjects, created);
        glow.Travel(Color.white);

        glow.Hide();

        Assert.IsFalse(glow.gameObject.activeSelf);
        Assert.IsFalse(glow.IsTravelling);
        float phase = glow.Phase;
        glow.Tick(1f);
        Assert.AreEqual(phase, glow.Phase);
    }

    [Test]
    public void 인스턴스마다_머티리얼이_따로_복제된다()
    {
        BorderGlowUI a = TestBorderGlow.Template(createdObjects, created);
        BorderGlowUI b = TestBorderGlow.Template(createdObjects, created);

        a.Flash(Color.red, 1f);
        b.Travel(Color.blue);

        Assert.AreNotSame(a.MaterialInstance, b.MaterialInstance);
        Assert.AreEqual(Color.red, a.MaterialInstance.GetColor("_Color"));
        Assert.AreEqual(Color.blue, b.MaterialInstance.GetColor("_Color"));
    }
}
