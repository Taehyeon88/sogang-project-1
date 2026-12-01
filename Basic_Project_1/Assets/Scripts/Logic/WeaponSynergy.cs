using System.Collections.Generic;

//무기 하나의 시너지 계산 결과. 인원, 방향별 공격 방식, 기본/최종 스탯, 효과 목록을 담는다.
public class WeaponSynergy
{
    public PlacedItem Weapon { get; }
    public int RawHeadcount { get; }
    public int Headcount { get; }
    public bool IsHorizontal { get; }
    public AttackModeSO AttackMode { get; }
    public float DamageMultiplier { get; }
    public UnitStats BaseStats { get; }
    public UnitStats FinalStats { get; }
    public IReadOnlyList<SynergyEffect> Effects { get; }

    public WeaponSynergy(PlacedItem weapon, int rawHeadcount, int headcount, bool isHorizontal,
        AttackModeSO attackMode, float damageMultiplier, UnitStats baseStats, UnitStats finalStats,
        IReadOnlyList<SynergyEffect> effects)
    {
        Weapon = weapon;
        RawHeadcount = rawHeadcount;
        Headcount = headcount;
        IsHorizontal = isHorizontal;
        AttackMode = attackMode;
        DamageMultiplier = damageMultiplier;
        BaseStats = baseStats;
        FinalStats = finalStats;
        Effects = effects;
    }
}
