using NUnit.Framework;

//F24 WaveRules 검증. 보스 등급 적이 나오는 웨이브만 보스로 판정하는지 확인한다.
public class WaveRulesTests
{
    [Test]
    public void 보스_등급_적이_나오는_웨이브는_보스다()
    {
        WaveSpec wave = new(TestSoFactory.EnemyData("보스", EnemyTierType.BOSS), 1, 10f, 0f);

        Assert.IsTrue(WaveRules.IsBoss(wave));
    }

    [Test]
    public void 일반과_정예_웨이브는_보스가_아니다()
    {
        Assert.IsFalse(WaveRules.IsBoss(new WaveSpec(TestSoFactory.EnemyData(tier: EnemyTierType.NORMAL), 1, 10f, 0f)));
        Assert.IsFalse(WaveRules.IsBoss(new WaveSpec(TestSoFactory.EnemyData(tier: EnemyTierType.ELITE), 1, 10f, 0f)));
    }

    [Test]
    public void 적이_비었거나_웨이브가_null이면_보스가_아니다()
    {
        Assert.IsFalse(WaveRules.IsBoss(new WaveSpec(null, 1, 10f, 0f)));
        Assert.IsFalse(WaveRules.IsBoss(null));
    }
}
