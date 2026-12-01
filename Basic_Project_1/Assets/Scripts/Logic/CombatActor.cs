using UnityEngine;

//전투 개체 한 명의 순수 상태. 한 줄(x축) 위에서 타깃에게 접근하고 사거리 안이면 공격 주기마다 공격한다. 화면과 무관하게 테스트할 수 있다.
public class CombatActor
{
    public float X { get; private set; }
    public float HP { get; private set; }
    public float MaxHP { get; }
    public float Attack { get; }
    public float Defense { get; }
    public float AttackSpeed { get; }
    public float AttackRange { get; }
    public float MoveSpeed { get; }
    public float DamageMultiplier { get; }
    public bool IsAlive => HP > 0f;

    private const float rangeTolerance = 0.0001f;

    private float cooldown;

    public CombatActor(float maxHP, float attack, float defense, float attackSpeed, float attackRange,
        float moveSpeed, float damageMultiplier, float x)
    {
        MaxHP = maxHP;
        HP = maxHP;
        Attack = attack;
        Defense = defense;
        AttackSpeed = attackSpeed;
        AttackRange = attackRange;
        MoveSpeed = moveSpeed;
        DamageMultiplier = damageMultiplier;
        X = x;
    }

    //Publics
    //체력을 깎고 실제로 깎인 양을 돌려준다(0 아래로 내려가지 않음)
    public float TakeDamage(float damage)
    {
        float applied = Mathf.Min(HP, Mathf.Max(0f, damage));
        HP -= applied;
        return applied;
    }

    public void ResetState(float x)
    {
        X = x;
        HP = MaxHP;
        cooldown = 0f;
    }

    //한 틱: 사거리 밖이면 접근하고, 사거리 안이며 쿨다운이 끝났으면 공격한다
    public CombatTickResult Tick(float dt, CombatActor target, int minDamage)
    {
        if (!IsAlive || target == null || !target.IsAlive) return default;

        cooldown = Mathf.Max(0f, cooldown - dt);
        MoveToward(dt, target);

        bool inRange = Mathf.Abs(target.X - X) <= AttackRange + rangeTolerance;
        if (!inRange || AttackSpeed <= 0f || cooldown > 0f) return default;

        float damage = DamageCalculator.Calculate(Attack, DamageMultiplier, target.Defense, minDamage);
        float applied = target.TakeDamage(damage);
        cooldown = 1f / AttackSpeed;
        return new CombatTickResult(true, damage, applied, !target.IsAlive);
    }

    //Privates
    private void MoveToward(float dt, CombatActor target)
    {
        float distance = Mathf.Abs(target.X - X);
        if (MoveSpeed <= 0f || distance <= AttackRange) return;

        float step = Mathf.Min(MoveSpeed * dt, distance - AttackRange);
        X += Mathf.Sign(target.X - X) * step;
    }
}
