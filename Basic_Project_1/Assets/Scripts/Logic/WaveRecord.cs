//웨이브 통계 기록 한 줄. 웨이브 결과와 DPS, 배치 변경 여부, 직전 기록 대비 처치 시간·총 피해량 증감을 담는다(직전 기록이 없으면 증감은 0).
public readonly struct WaveRecord
{
    public WaveResult Result { get; }
    public bool LayoutChanged { get; }
    public float Dps { get; }
    public bool HasPrevious { get; }
    public float ClearTimeDelta { get; }
    public float DamageDelta { get; }

    public WaveRecord(WaveResult result, bool layoutChanged, float dps, bool hasPrevious, float clearTimeDelta, float damageDelta)
    {
        Result = result;
        LayoutChanged = layoutChanged;
        Dps = dps;
        HasPrevious = hasPrevious;
        ClearTimeDelta = clearTimeDelta;
        DamageDelta = damageDelta;
    }
}
