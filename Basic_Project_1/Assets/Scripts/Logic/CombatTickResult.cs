//전투 개체가 한 틱에 한 일의 결과. 공격했는지, 계산된 피해, 실제로 깎인 체력, 대상이 쓰러졌는지.
public readonly struct CombatTickResult
{
    public bool Attacked { get; }
    public float Damage { get; }
    public float AppliedDamage { get; }
    public bool TargetKilled { get; }

    public CombatTickResult(bool attacked, float damage, float appliedDamage, bool targetKilled)
    {
        Attacked = attacked;
        Damage = damage;
        AppliedDamage = appliedDamage;
        TargetKilled = targetKilled;
    }
}
