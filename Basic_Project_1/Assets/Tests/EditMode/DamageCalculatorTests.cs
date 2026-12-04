using NUnit.Framework;

//F07 DamageCalculator 검증. 기획서 8.4 표, 배율을 방어력 감산 전에 곱하는 순서, 최소 피해를 확인한다.
public class DamageCalculatorTests
{
    private const float delta = 0.0001f;

    [Test]
    public void 공격력이_방어력보다_낮으면_최소_피해가_들어간다()
    {
        Assert.AreEqual(5f, DamageCalculator.Calculate(20f, 1f, 30f, 5), delta);
    }

    [Test]
    public void 공격력에서_방어력을_뺀_값이_피해다()
    {
        Assert.AreEqual(30f, DamageCalculator.Calculate(50f, 1f, 20f, 5), delta);
    }

    [Test]
    public void 배율은_방어력을_빼기_전에_곱한다()
    {
        Assert.AreEqual(7f, DamageCalculator.Calculate(20f, 0.6f, 5f, 5), delta);
        Assert.AreEqual(5f, DamageCalculator.Calculate(20f, 0.6f, 10f, 5), delta);
    }

    [Test]
    public void 최소_피해는_인자를_따른다()
    {
        Assert.AreEqual(1f, DamageCalculator.Calculate(5f, 1f, 30f, 1), delta);
        Assert.AreEqual(8f, DamageCalculator.Calculate(5f, 1f, 30f, 8), delta);
    }

    [Test]
    public void 방어력이_0이면_공격력_곱하기_배율이다()
    {
        Assert.AreEqual(18f, DamageCalculator.Calculate(12f, 1.5f, 0f, 5), delta);
    }

    [Test]
    public void 공격력이_방어력_근처일_때_작은_상승이_큰_피해_변화가_된다()
    {
        float before = DamageCalculator.Calculate(30f, 1f, 28f, 5);
        float after = DamageCalculator.Calculate(35f, 1f, 28f, 5);

        Assert.AreEqual(5f, before, delta);
        Assert.AreEqual(7f, after, delta);
    }

    [Test]
    public void 치명타_배율은_방어력을_빼기_전에_곱한다()
    {
        Assert.AreEqual(150f, DamageCalculator.Calculate(100f, 1f, 50f, 5, 2f), delta);
        Assert.AreEqual(5f, DamageCalculator.Calculate(10f, 1f, 50f, 5, 2f), delta);
    }
}
