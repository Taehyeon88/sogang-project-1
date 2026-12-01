//유닛 스탯 묶음. 직업 기본 스탯과 시너지가 적용된 최종 스탯을 표현하는 값 타입.
public struct UnitStats
{
    public float Attack;
    public float MaxHP;
    public float Defense;
    public float AttackSpeed;
    public float AttackRange;
    public float MoveSpeed;

    public UnitStats(float attack, float maxHP, float defense, float attackSpeed, float attackRange, float moveSpeed)
    {
        Attack = attack;
        MaxHP = maxHP;
        Defense = defense;
        AttackSpeed = attackSpeed;
        AttackRange = attackRange;
        MoveSpeed = moveSpeed;
    }

    //Publics
    public UnitStats Scaled(float multiplier)
    {
        return new UnitStats(
            Attack * multiplier, MaxHP * multiplier, Defense * multiplier,
            AttackSpeed * multiplier, AttackRange * multiplier, MoveSpeed * multiplier);
    }

    public float Get(StatType stat)
    {
        switch (stat)
        {
            case StatType.ATTACK: return Attack;
            case StatType.MAX_HP: return MaxHP;
            case StatType.DEFENSE: return Defense;
            case StatType.ATTACK_SPEED: return AttackSpeed;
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
        }
    }
}
