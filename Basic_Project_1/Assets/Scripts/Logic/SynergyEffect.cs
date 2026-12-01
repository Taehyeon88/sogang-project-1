//시너지 효과 한 줄. 어느 아이템에서 온 효과인지(출처)와 인원/스탯 변화량을 기록해 팝업이 그대로 출력할 수 있게 한다.
public readonly struct SynergyEffect
{
    public SynergyEffectType EffectType { get; }
    public SynergySourceType SourceType { get; }
    public int SourceInstanceId { get; }
    public StatType Stat { get; }
    public float Value { get; }
    public int Count { get; }

    public SynergyEffect(SynergyEffectType effectType, SynergySourceType sourceType, int sourceInstanceId,
        StatType stat, float value, int count)
    {
        EffectType = effectType;
        SourceType = sourceType;
        SourceInstanceId = sourceInstanceId;
        Stat = stat;
        Value = value;
        Count = count;
    }
}
