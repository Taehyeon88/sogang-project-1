using System;
using System.Collections.Generic;

//웨이브 통계 기록 보관소(순수 로직). 최근 N개의 웨이브 결과(클리어·실패)를 보관하고, 기록할 때 직전 클리어 기록 대비 증감과 DPS를 계산한다. 가득 차면 오래된 것부터 버린다.
public class WaveStatsLog
{
    public int Capacity { get; }
    public int Count => records.Count;
    public IReadOnlyList<WaveRecord> Records => records;

    private readonly List<WaveRecord> records = new();
    private WaveResult lastCleared;
    private bool hasLastCleared;

    public WaveStatsLog(int capacity)
    {
        if (capacity <= 0) throw new ArgumentException("보관 개수는 1 이상");

        Capacity = capacity;
    }

    //Publics
    //결과를 기록한다. 증감은 클리어 기록끼리만 계산하고(사이의 실패 기록은 건너뛴다) 실패 기록은 증감이 없다. 보관 개수를 넘으면 가장 오래된 기록을 버린다
    public WaveRecord Add(WaveResult result, bool layoutChanged, int stageNumber, int stageWave, bool failed)
    {
        float dps = result.ClearTime > 0f ? result.TotalDamage / result.ClearTime : 0f;
        bool hasPrevious = !failed && hasLastCleared;
        float timeDelta = 0f;
        float damageDelta = 0f;
        if (hasPrevious)
        {
            timeDelta = result.ClearTime - lastCleared.ClearTime;
            damageDelta = result.TotalDamage - lastCleared.TotalDamage;
        }
        if (!failed)
        {
            lastCleared = result;
            hasLastCleared = true;
        }

        WaveRecord record = new(result, layoutChanged, dps, hasPrevious, timeDelta, damageDelta, stageNumber, stageWave, failed);
        records.Add(record);
        while (records.Count > Capacity) records.RemoveAt(0);
        return record;
    }

    public void Clear()
    {
        records.Clear();
        hasLastCleared = false;
    }
}
