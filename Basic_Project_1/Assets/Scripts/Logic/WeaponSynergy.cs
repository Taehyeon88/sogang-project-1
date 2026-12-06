using System.Collections.Generic;

//무기 하나의 시너지 계산 결과. 인원, 방향별 공격 방식(피해 배율·대상 수), 기본/최종 스탯, 효과 목록을 담는다. 기본 스탯의 공격 속도에는 공격 방식의 공속 배율이 이미 들어 있다.
public class WeaponSynergy
{
    public PlacedItem Weapon { get; }
    public int RawHeadcount { get; }
    public int Headcount { get; }
    public int MaxHeadcount { get; }
    public bool IsHorizontal { get; }
    public AttackModeSO AttackMode { get; }
    public float DamageMultiplier { get; }
    public int TargetCount { get; }
    public UnitStats BaseStats { get; }
    public UnitStats FinalStats { get; }
    public IReadOnlyList<SynergyEffect> Effects { get; }

    public WeaponSynergy(PlacedItem weapon, int rawHeadcount, int headcount, int maxHeadcount, bool isHorizontal,
        AttackModeSO attackMode, float damageMultiplier, UnitStats baseStats, UnitStats finalStats,
        IReadOnlyList<SynergyEffect> effects, int targetCount = 1)
    {
        Weapon = weapon;
        RawHeadcount = rawHeadcount;
        Headcount = headcount;
        MaxHeadcount = maxHeadcount;
        IsHorizontal = isHorizontal;
        AttackMode = attackMode;
        DamageMultiplier = damageMultiplier;
        BaseStats = baseStats;
        FinalStats = finalStats;
        Effects = effects;
        TargetCount = targetCount;
    }
}
