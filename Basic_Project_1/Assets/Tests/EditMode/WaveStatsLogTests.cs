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

        WaveRecord record = log.Add(Result(1, 40f), false, 0, 0, false);

        Assert.IsFalse(record.HasPrevious);
        Assert.AreEqual(0f, record.ClearTimeDelta, delta);
        Assert.AreEqual(0f, record.DamageDelta, delta);
        Assert.AreEqual(1, log.Count);
    }

    [Test]
    public void 둘째부터_직전_기록_대비_처치_시간과_피해량_증감을_계산한다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 57f, 600f), false, 0, 0, false);

        WaveRecord record = log.Add(Result(2, 36f, 640f), true, 0, 0, false);

        Assert.IsTrue(record.HasPrevious);
        Assert.AreEqual(-21f, record.ClearTimeDelta, delta);
        Assert.AreEqual(40f, record.DamageDelta, delta);
    }

    [Test]
    public void 보관_개수를_넘으면_오래된_기록부터_버린다()
    {
        WaveStatsLog log = new(3);
        for (int i = 1; i <= 5; i++) log.Add(Result(i, 10f * i), false, 0, 0, false);

        Assert.AreEqual(3, log.Count);
        Assert.AreEqual(3, log.Records[0].Result.WaveIndex);
        Assert.AreEqual(5, log.Records[2].Result.WaveIndex);
    }

    [Test]
    public void 증감은_버려지기_전에_계산되어_보관된_기록에_남는다()
    {
        WaveStatsLog log = new(2);
        log.Add(Result(1, 50f), false, 0, 0, false);
        log.Add(Result(2, 40f), false, 0, 0, false);
        log.Add(Result(3, 30f), false, 0, 0, false);

        Assert.AreEqual(-10f, log.Records[0].ClearTimeDelta, delta);
        Assert.AreEqual(-10f, log.Records[1].ClearTimeDelta, delta);
    }

    [Test]
    public void 배치_변경_표시가_기록에_보존된다()
    {
        WaveStatsLog log = new(5);

        log.Add(Result(1, 40f), false, 0, 0, false);
        log.Add(Result(2, 30f), true, 0, 0, false);

        Assert.IsFalse(log.Records[0].LayoutChanged);
        Assert.IsTrue(log.Records[1].LayoutChanged);
    }

    [Test]
    public void DPS는_총_피해량을_처치_시간으로_나눈_값이고_처치_시간이_0이면_0이다()
    {
        WaveStatsLog log = new(5);

        WaveRecord normal = log.Add(Result(1, 20f, 600f), false, 0, 0, false);
        WaveRecord zero = log.Add(Result(2, 0f, 600f), false, 0, 0, false);

        Assert.AreEqual(30f, normal.Dps, delta);
        Assert.AreEqual(0f, zero.Dps, delta);
    }

    [Test]
    public void Clear하면_기록이_비고_다음_기록은_첫_기록이다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 40f), false, 0, 0, false);

        log.Clear();
        WaveRecord record = log.Add(Result(2, 30f), false, 0, 0, false);

        Assert.AreEqual(1, log.Count);
        Assert.IsFalse(record.HasPrevious);
    }

    [Test]
    public void 보관_개수가_0_이하면_예외다()
    {
        Assert.Throws<ArgumentException>(() => new WaveStatsLog(0));
    }

    [Test]
    public void 실패_기록은_직전_기록이_없고_증감이_0이며_번호와_실패_표시가_붙는다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 40f, 600f), false, 1, 1, false);

        WaveRecord failed = log.Add(Result(2, 30f, 420f), true, 1, 2, true);

        Assert.IsTrue(failed.Failed);
        Assert.IsFalse(failed.HasPrevious);
        Assert.AreEqual(0f, failed.ClearTimeDelta, delta);
        Assert.AreEqual(0f, failed.DamageDelta, delta);
        Assert.AreEqual(14f, failed.Dps, delta);
        Assert.AreEqual(1, failed.StageNumber);
        Assert.AreEqual(2, failed.StageWave);
        Assert.AreEqual(2, log.Count);
    }

    [Test]
    public void 실패_기록의_DPS는_경과_시간이_0이면_0이다()
    {
        WaveStatsLog log = new(5);

        WaveRecord failed = log.Add(Result(1, 0f, 100f), false, 1, 1, true);

        Assert.AreEqual(0f, failed.Dps, delta);
    }

    [Test]
    public void 증감은_사이의_실패_기록을_건너뛰고_직전_클리어_기록과_비교한다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 50f, 600f), false, 1, 1, false);
        log.Add(Result(2, 30f, 100f), false, 1, 2, true);

        WaveRecord record = log.Add(Result(3, 40f, 640f), false, 1, 1, false);

        Assert.IsTrue(record.HasPrevious);
        Assert.AreEqual(-10f, record.ClearTimeDelta, delta);
        Assert.AreEqual(40f, record.DamageDelta, delta);
    }

    [Test]
    public void 실패만_있을_때_뒤따르는_첫_클리어는_직전_기록이_없다()
    {
        WaveStatsLog log = new(5);
        log.Add(Result(1, 30f), false, 1, 1, true);

        WaveRecord record = log.Add(Result(2, 40f), false, 1, 1, false);

        Assert.IsFalse(record.HasPrevious);
        Assert.AreEqual(0f, record.ClearTimeDelta, delta);
    }

    [Test]
    public void 실패_기록도_보관_개수에_포함되어_오래된_것부터_버려진다()
    {
        WaveStatsLog log = new(3);
        log.Add(Result(1, 10f), false, 1, 1, false);
        log.Add(Result(2, 10f), false, 1, 2, true);
        log.Add(Result(3, 10f), false, 1, 1, true);
        log.Add(Result(4, 10f), false, 1, 1, false);

        Assert.AreEqual(3, log.Count);
        Assert.AreEqual(2, log.Records[0].Result.WaveIndex);
        Assert.IsTrue(log.Records[0].Failed);
        Assert.AreEqual(4, log.Records[2].Result.WaveIndex);
    }
}
