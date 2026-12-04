//% 버프가 적용되는 유닛 스탯 종류. 치명타 확률·치명타 피해는 %p로 더해진다(기본값이 0일 수 있어 비율로 곱하지 않는다).
public enum StatType
{
    ATTACK,
    MAX_HP,
    DEFENSE,
    ATTACK_SPEED,
    CRIT_CHANCE,
    CRIT_DAMAGE
}
