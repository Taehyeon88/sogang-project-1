using System;
using NUnit.Framework;

//F13 WaveStatsLog 검증. 첫 기록의 증감 없음, 직전 대비 증감, 보관 개수 제한, 배치 변경 보존, DPS 계산, 초기화를 확인한다.
public class WaveStatsLogTests
{
    private const float delta = 0.001f;

    private static WaveResult Result(int wave, float time, float damage = 600f, int units = 3)
    {
        return new WaveResult(wave, damage, time, units);
    }

    [Test]
    public void 첫_기록은_직전_기록이_없고_증감이_0이다()
    {
        WaveStatsLog log = new(5);

        WaveRecord record = log.Add(Result(1, 40f), false);

        Assert.IsFalse(record.HasPrevious);
        Assert.AreEqual(0f, record.ClearTimeDelta, delta);
        Assert.AreEqual(0f, record.DamageDelta, delta);
        Assert.AreEqual(1, log.Count);
    }

    [Test]
    public void 둘째부터_직전_기록_대비_처치_시간과_피해량_증감을_계산한다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 57f, 600f), false);

        WaveRecord record = log.Add(Result(2, 36f, 640f), true);

        Assert.IsTrue(record.HasPrevious);
        Assert.AreEqual(-21f, record.ClearTimeDelta, delta);
        Assert.AreEqual(40f, record.DamageDelta, delta);
    }

    [Test]
    public void 보관_개수를_넘으면_오래된_기록부터_버린다()
    {
        WaveStatsLog log = new(3);
        for (int i = 1; i <= 5; i++) log.Add(Result(i, 10f * i), false);

        Assert.AreEqual(3, log.Count);
        Assert.AreEqual(3, log.Records[0].Result.WaveIndex);
        Assert.AreEqual(5, log.Records[2].Result.WaveIndex);
    }

    [Test]
    public void 증감은_버려지기_전에_계산되어_보관된_기록에_남는다()
    {
        WaveStatsLog log = new(2);
        log.Add(Result(1, 50f), false);
        log.Add(Result(2, 40f), false);
        log.Add(Result(3, 30f), false);

        Assert.AreEqual(-10f, log.Records[0].ClearTimeDelta, delta);
        Assert.AreEqual(-10f, log.Records[1].ClearTimeDelta, delta);
    }

    [Test]
    public void 배치_변경_표시가_기록에_보존된다()
    {
        WaveStatsLog log = new(5);

        log.Add(Result(1, 40f), false);
        log.Add(Result(2, 30f), true);

        Assert.IsFalse(log.Records[0].LayoutChanged);
        Assert.IsTrue(log.Records[1].LayoutChanged);
    }

    [Test]
    public void DPS는_총_피해량을_처치_시간으로_나눈_값이고_처치_시간이_0이면_0이다()
    {
        WaveStatsLog log = new(5);

        WaveRecord normal = log.Add(Result(1, 20f, 600f), false);
        WaveRecord zero = log.Add(Result(2, 0f, 600f), false);

        Assert.AreEqual(30f, normal.Dps, delta);
        Assert.AreEqual(0f, zero.Dps, delta);
    }

    [Test]
    public void Clear하면_기록이_비고_다음_기록은_첫_기록이다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 40f), false);

        log.Clear();
        WaveRecord record = log.Add(Result(2, 30f), false);

        Assert.AreEqual(1, log.Count);
        Assert.IsFalse(record.HasPrevious);
    }

    [Test]
    public void 보관_개수가_0_이하면_예외다()
    {
        Assert.Throws<ArgumentException>(() => new WaveStatsLog(0));
    }
}
