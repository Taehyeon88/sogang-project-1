using NUnit.Framework;

//F13 WaveStatsFormatter 검증. 기록 줄 문구, 처치 시간 증감 색(감소=초록·증가=빨강·같음=회색), 배치 변경 표시, 첫 기록의 증감 생략, 진행 중·대기 문구를 확인한다.
public class WaveStatsFormatterTests
{
    private static WaveRecord Record(WaveStatsLog log, int wave, float time, float damage, int units, bool changed)
    {
        return log.Add(new WaveResult(wave, damage, time, units), changed);
    }

    [Test]
    public void 첫_기록_줄은_증감을_생략한다()
    {
        WaveStatsLog log = new(5);

        string line = WaveStatsFormatter.FormatRecord(Record(log, 1, 36.24f, 600f, 3, false));

        Assert.AreEqual("#1  36.2초  피해 600  DPS 16.6  유닛 3", line);
    }

    [Test]
    public void 처치_시간이_줄면_초록_음수_증감이_붙는다()
    {
        WaveStatsLog log = new(5);
        Record(log, 1, 57f, 600f, 2, false);

        string line = WaveStatsFormatter.FormatRecord(Record(log, 2, 36f, 600f, 3, false));

        StringAssert.Contains("<color=#4cff6a>-21.0초</color>", line);
    }

    [Test]
    public void 처치_시간이_늘면_빨강_양수_증감이_붙는다()
    {
        WaveStatsLog log = new(5);
        Record(log, 1, 30f, 600f, 3, false);

        string line = WaveStatsFormatter.FormatRecord(Record(log, 2, 45.5f, 600f, 2, false));

        StringAssert.Contains("<color=#ff5a5a>+15.5초</color>", line);
    }

    [Test]
    public void 처치_시간이_거의_같으면_회색_0이다()
    {
        WaveStatsLog log = new(5);
        Record(log, 1, 30f, 600f, 3, false);

        string line = WaveStatsFormatter.FormatRecord(Record(log, 2, 30.02f, 600f, 3, false));

        StringAssert.Contains("<color=#9a9a9a>±0초</color>", line);
    }

    [Test]
    public void 배치가_바뀐_기록은_줄_끝에_별표가_붙는다()
    {
        WaveStatsLog log = new(5);

        string changed = WaveStatsFormatter.FormatRecord(Record(log, 1, 30f, 600f, 3, true));
        string plain = WaveStatsFormatter.FormatRecord(Record(log, 2, 30f, 600f, 3, false));

        Assert.IsTrue(changed.EndsWith(" *"));
        Assert.IsFalse(plain.EndsWith("*"));
    }

    [Test]
    public void 진행_중_문구와_대기_문구와_머리말을_돌려준다()
    {
        Assert.AreEqual("진행 중 #4 · 12.3초 · 피해 240", WaveStatsFormatter.FormatLive(4, 12.34f, 240.4f));
        Assert.AreEqual("다음 웨이브 준비 중", WaveStatsFormatter.FormatWaiting());
        Assert.AreEqual("웨이브 통계 (F2)", WaveStatsFormatter.Header);
    }
}
