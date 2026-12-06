using System.Globalization;
using UnityEngine;

//웨이브 통계 문구 생성기(순수 함수). 기록 한 줄(클리어·실패), 진행 중 줄, 대기 줄을 리치 텍스트로 만든다. 처치 시간은 줄어들수록 좋으므로 감소=초록, 증가=빨강, 같음=회색이다.
public static class WaveStatsFormatter
{
    public const string Header = "웨이브 통계 (F2)";

    private const string goodColor = "#4cff6a";
    private const string badColor = "#ff5a5a";
    private const string sameColor = "#9a9a9a";
    private const float sameThreshold = 0.05f;

    //Publics
    public static string FormatRecord(WaveRecord record)
    {
        WaveResult result = record.Result;
        string label = Label(record.StageNumber, record.StageWave, result.WaveIndex);
        string line;
        if (record.Failed)
        {
            line = $"{label}  <color={badColor}>실패</color> {Number(result.ClearTime)}초";
        }
        else
        {
            line = $"{label}  {Number(result.ClearTime)}초";
            if (record.HasPrevious) line += $" ({FormatTimeDelta(record.ClearTimeDelta)})";
        }
        line += $"  피해 {Whole(result.TotalDamage)}  DPS {Whole(record.Dps)}";
        if (record.LayoutChanged) line += " *";
        return line;
    }

    public static string FormatLive(int stageNumber, int stageWave, int waveIndex, float elapsed, float damage)
    {
        return $"진행 {Label(stageNumber, stageWave, waveIndex)} · {Number(elapsed)}초 · 피해 {Whole(damage)}";
    }

    public static string FormatWaiting()
    {
        return "다음 웨이브 준비 중";
    }

    //Privates
    //스테이지 번호를 모르면(0) 누적 웨이브 번호로 대신한다
    private static string Label(int stageNumber, int stageWave, int waveIndex)
    {
        return stageNumber > 0 ? $"{stageNumber}-{stageWave}" : $"#{waveIndex}";
    }

    private static string FormatTimeDelta(float delta)
    {
        if (delta < -sameThreshold) return $"<color={goodColor}>{Number(delta)}초</color>";
        if (delta > sameThreshold) return $"<color={badColor}>+{Number(delta)}초</color>";
        return $"<color={sameColor}>±0초</color>";
    }

    private static string Number(float value)
    {
        return value.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string Whole(float value)
    {
        return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
    }
}
