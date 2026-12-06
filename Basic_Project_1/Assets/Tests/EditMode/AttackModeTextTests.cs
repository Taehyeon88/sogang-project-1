using NUnit.Framework;

//AttackModeText.Describe 검증. 투사체·동시 대상 수·피해 비율·공속 방향이 한 문장으로 나오는지, 생략 규칙과 반올림을 확인한다.
public class AttackModeTextTests
{
    private static string Describe(float multiplier, int maxTargets = 1, float speed = 1f, bool projectile = false)
    {
        return AttackModeText.Describe(TestSoFactory.AttackMode("방식", multiplier: multiplier, maxTargets: maxTargets,
            attackSpeedMultiplier: speed, useProjectile: projectile));
    }

    [Test]
    public void 동시_대상이_있으면_적_수가_앞에_붙는다()
    {
        Assert.AreEqual("적 2명을 동시에 80%의 데미지로 공격", Describe(0.8f, 2));
    }

    [Test]
    public void 투사체와_동시_대상은_함께_나온다()
    {
        Assert.AreEqual("화살을 쏴 적 2명을 동시에 70%의 데미지로 공격", Describe(0.7f, 2, projectile: true));
    }

    [Test]
    public void 공속이_낮으면_느리게()
    {
        Assert.AreEqual("150%의 데미지로 느리게 공격", Describe(1.5f, 1, 0.6f));
    }

    [Test]
    public void 투사체_단일_대상_느린_공속()
    {
        Assert.AreEqual("화살을 쏴 110%의 데미지로 느리게 공격", Describe(1.1f, 1, 0.9f, true));
    }

    [Test]
    public void 기본_값이면_피해만_나온다()
    {
        Assert.AreEqual("100%의 데미지로 공격", Describe(1f));
    }

    [Test]
    public void 공속이_높으면_빠르게()
    {
        Assert.AreEqual("100%의 데미지로 빠르게 공격", Describe(1f, 1, 1.3f));
    }

    [Test]
    public void 대상_수_0은_1로_보고_생략한다()
    {
        Assert.AreEqual("100%의 데미지로 공격", Describe(1f, 0));
    }

    [Test]
    public void 공속이_정확히_1이면_생략한다()
    {
        Assert.AreEqual("90%의 데미지로 공격", Describe(0.9f, 1, 1f));
    }

    [Test]
    public void 피해_비율은_반올림한다()
    {
        Assert.AreEqual("70%의 데미지로 공격", Describe(0.7f));
        Assert.AreEqual("67%의 데미지로 공격", Describe(0.666f));
    }

    [Test]
    public void null이면_빈_문자열이다()
    {
        Assert.AreEqual(string.Empty, AttackModeText.Describe(null));
    }
}
