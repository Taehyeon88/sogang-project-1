//웨이브 한 번의 결과. 웨이브 번호, 총 피해량(실제 깎인 체력의 합), 처치 시간(초), 참전한 유닛 수.
public readonly struct WaveResult
{
    public int WaveIndex { get; }
    public float TotalDamage { get; }
    public float ClearTime { get; }
    public int UnitCount { get; }

    public WaveResult(int waveIndex, float totalDamage, float clearTime, int unitCount)
    {
        WaveIndex = waveIndex;
        TotalDamage = totalDamage;
        ClearTime = clearTime;
        UnitCount = unitCount;
    }
}
