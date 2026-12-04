//유닛 스탯 묶음. 직업 기본 스탯과 시너지가 적용된 최종 스탯을 표현하는 값 타입. 치명타 확률·피해는 %(0~100, 100 = 치명타 때 피해 +100%).
public struct UnitStats
{
    public float Attack;
    public float MaxHP;
    public float Defense;
    public float AttackSpeed;
    public float AttackRange;
    public float MoveSpeed;
    public float CritChance;
    public float CritDamage;

    public UnitStats(float attack, float maxHP, float defense, float attackSpeed, float attackRange, float moveSpeed,
        float critChance = 0f, float critDamage = 0f)
    {
        Attack = attack;
        MaxHP = maxHP;
        Defense = defense;
        AttackSpeed = attackSpeed;
        AttackRange = attackRange;
        MoveSpeed = moveSpeed;
        CritChance = critChance;
        CritDamage = critDamage;
    }

    //Publics
    public float Get(StatType stat)
    {
        switch (stat)
        {
            case StatType.ATTACK: return Attack;
            case StatType.MAX_HP: return MaxHP;
            case StatType.DEFENSE: return Defense;
            case StatType.ATTACK_SPEED: return AttackSpeed;
            case StatType.CRIT_CHANCE: return CritChance;
            case StatType.CRIT_DAMAGE: return CritDamage;
            default: return 0f;
        }
    }

    public void Set(StatType stat, float value)
    {
        switch (stat)
        {
            case StatType.ATTACK: Attack = value; break;
            case StatType.MAX_HP: MaxHP = value; break;
            case StatType.DEFENSE: Defense = value; break;
            case StatType.ATTACK_SPEED: AttackSpeed = value; break;
            case StatType.CRIT_CHANCE: CritChance = value; break;
            case StatType.CRIT_DAMAGE: CritDamage = value; break;
        }
    }

    //% 버프 하나를 적용한다. 치명타 확률·피해는 %p로 더하고, 나머지는 현재 값에 비율로 곱한다
    public void ApplyPercent(StatType stat, float percent)
    {
        if (stat == StatType.CRIT_CHANCE || stat == StatType.CRIT_DAMAGE) Set(stat, Get(stat) + percent);
        else Set(stat, Get(stat) * (1f + percent / 100f));
    }
}
