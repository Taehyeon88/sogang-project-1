//강화 성공률. 단계별 기본 성공률, 재료 등급 보너스(%p), 둘을 더해 100으로 자른 최종 성공률(%).
public readonly struct EnhanceChance
{
    public float BaseRate { get; }
    public float MaterialBonus { get; }
    public float Total { get; }

    public EnhanceChance(float baseRate, float materialBonus)
    {
        BaseRate = baseRate;
        MaterialBonus = materialBonus;
        Total = System.Math.Min(100f, baseRate + materialBonus);
    }
}
