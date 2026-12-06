//웨이브 통계 기록 한 줄. 웨이브 결과와 DPS, 배치 변경 여부, 스테이지-웨이브 번호, 실패 여부, 직전 클리어 기록 대비 처치 시간·총 피해량 증감을 담는다(직전 클리어 기록이 없거나 실패 기록이면 증감은 0).
public readonly struct WaveRecord
{
    public WaveResult Result { get; }
    public bool LayoutChanged { get; }
    public float Dps { get; }
    public bool HasPrevious { get; }
    public float ClearTimeDelta { get; }
    public float DamageDelta { get; }
    public int StageNumber { get; }
    public int StageWave { get; }
    public bool Failed { get; }

    public WaveRecord(WaveResult result, bool layoutChanged, float dps, bool hasPrevious, float clearTimeDelta, float damageDelta,
        int stageNumber, int stageWave, bool failed)
    {
        Result = result;
        LayoutChanged = layoutChanged;
        Dps = dps;
        HasPrevious = hasPrevious;
        ClearTimeDelta = clearTimeDelta;
        DamageDelta = damageDelta;
        StageNumber = stageNumber;
        StageWave = stageWave;
        Failed = failed;
    }
}
