//드랍 굴림 보정 규칙 수치(천장 횟수, 종류 보정 배율, 연속 방지 배율). GameBalanceSO 값을 순수 로직에 넘기는 묶음.
public readonly struct DropRules
{
    public int PityThreshold { get; }
    public int WeaponBoostMaxCount { get; }
    public float WeaponBoostMultiplier { get; }
    public float RelicOverWeaponMultiplier { get; }
    public float RepeatItemMultiplier { get; }

    public DropRules(int pityThreshold, int weaponBoostMaxCount, float weaponBoostMultiplier,
        float relicOverWeaponMultiplier, float repeatItemMultiplier)
    {
        PityThreshold = pityThreshold;
        WeaponBoostMaxCount = weaponBoostMaxCount;
        WeaponBoostMultiplier = weaponBoostMultiplier;
        RelicOverWeaponMultiplier = relicOverWeaponMultiplier;
        RepeatItemMultiplier = repeatItemMultiplier;
    }

    //Publics
    public static DropRules From(GameBalanceSO balance)
    {
        return new DropRules(balance.PityThreshold, balance.WeaponBoostMaxCount, balance.WeaponBoostMultiplier,
            balance.RelicOverWeaponMultiplier, balance.RepeatItemMultiplier);
    }
}
