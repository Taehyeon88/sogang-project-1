using System;
using UnityEngine;

//전투 개체 한 명의 순수 상태. 한 줄(x축) 위에서 타깃에게 접근하고 사거리 안이면 공격 주기마다 공격한다(치명타 확률이 있으면 매 공격 굴림). 대상 수가 2 이상이면 같은 공격으로 추가 대상도 때린다(HitExtra). 투사체 공격은 공격 시작(TryBeginAttack)과 피해 적용(HitExtra)을 나눠 쓴다. 배치 원 오프셋이 있으면 사거리 지점에서 dx만큼 옮긴 자리(정지 거리)까지 접근해 그 자리에서 공격한다. 화면과 무관하게 테스트할 수 있다.
public class CombatActor
{
    public float X { get; private set; }
    public float HP { get; private set; }
    public float MaxHP { get; private set; }
    public float Attack { get; private set; }
    public float Defense { get; private set; }
    public float AttackSpeed { get; private set; }
    public float AttackRange { get; private set; }
    public float MoveSpeed { get; private set; }
    public float DamageMultiplier { get; private set; }
    public float CritChance { get; private set; }
    public float CritDamage { get; private set; }
    public int TargetCount { get; private set; }
    public bool IsAlive => HP > 0f;
    //배치 원 안의 자리(dx: 적 쪽이 +, dy: 화면 위가 +)
    public Vector2 Offset { get; private set; }
    //타깃과 떨어져 멈추는 거리. 오프셋이 없으면 사거리와 같고, 최소 정지 거리 아래로 내려가지 않아 항상 타깃보다 뒤에 선다
    public float StopDistance => hasFormation ? Mathf.Max(minStopDistance, AttackRange - Offset.x) : AttackRange;

    private const float rangeTolerance = 0.0001f;
    private const float statTolerance = 0.0001f;

    private float cooldown;
    private bool hasFormation;
    private float minStopDistance;
    private Func<float> random = () => UnityEngine.Random.value;

    public CombatActor(float maxHP, float attack, float defense, float attackSpeed, float attackRange,
        float moveSpeed, float damageMultiplier, float x, float critChance = 0f, float critDamage = 0f, int targetCount = 1)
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
        CritChance = critChance;
        CritDamage = critDamage;
        TargetCount = targetCount;
    }

    //Publics
    //치명타 난수 공급원을 바꾼다(테스트용). 0 이상 1 미만을 돌려줘야 한다
    public void SetRandom(Func<float> source)
    {
        random = source ?? (() => UnityEngine.Random.value);
    }

    //배치 원 자리를 정한다(스탯이 바뀌어도 유지)
    public void SetFormation(Vector2 offset, float minStop)
    {
        Offset = offset;
        minStopDistance = Mathf.Max(0f, minStop);
        hasFormation = true;
    }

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

    //스탯을 새 값으로 바꾼다. 현재 체력은 비율을 유지하고(쓰러진 개체는 0 유지) 위치·쿨다운은 그대로
    public void UpdateStats(UnitStats stats, float damageMultiplier, int targetCount = 1)
    {
        float ratio = MaxHP > 0f ? HP / MaxHP : 0f;

        MaxHP = stats.MaxHP;
        Attack = stats.Attack;
        Defense = stats.Defense;
        AttackSpeed = stats.AttackSpeed;
        AttackRange = stats.AttackRange;
        MoveSpeed = stats.MoveSpeed;
        DamageMultiplier = damageMultiplier;
        CritChance = stats.CritChance;
        CritDamage = stats.CritDamage;
        TargetCount = targetCount;
        HP = MaxHP * ratio;
    }

    //현재 스탯이 주어진 값과 같은지(부동소수 오차 허용)
    public bool HasStats(UnitStats stats, float damageMultiplier, int targetCount = 1)
    {
        return Approximately(MaxHP, stats.MaxHP) && Approximately(Attack, stats.Attack)
            && Approximately(Defense, stats.Defense) && Approximately(AttackSpeed, stats.AttackSpeed)
            && Approximately(AttackRange, stats.AttackRange) && Approximately(MoveSpeed, stats.MoveSpeed)
            && Approximately(DamageMultiplier, damageMultiplier)
            && Approximately(CritChance, stats.CritChance) && Approximately(CritDamage, stats.CritDamage)
            && TargetCount == targetCount;
    }

    //한 틱: 정지 거리 밖이면 접근하고, 정지 거리 안이며 쿨다운이 끝났으면 공격한다
    public CombatTickResult Tick(float dt, CombatActor target, int minDamage)
    {
        if (!TryBeginAttack(dt, target, out bool isCrit)) return default;

        return Strike(target, minDamage, isCrit);
    }

    //한 틱의 이동·쿨다운만 진행하고, 공격할 차례면 치명타를 굴려 true를 돌려준다(피해는 주지 않는다). 피해는 HitExtra로 따로 적용한다
    public bool TryBeginAttack(float dt, CombatActor target, out bool isCrit)
    {
        isCrit = false;
        if (!IsAlive || target == null || !target.IsAlive) return false;

        cooldown = Mathf.Max(0f, cooldown - dt);
        MoveToward(dt, target);

        bool inRange = Mathf.Abs(target.X - X) <= StopDistance + rangeTolerance;
        if (!inRange || AttackSpeed <= 0f || cooldown > 0f) return false;

        isCrit = CritChance > 0f && random() * 100f < CritChance;
        cooldown = 1f / AttackSpeed;
        return true;
    }

    //시작된 공격의 피해를 대상 하나에 적용한다(거리·쿨다운과 무관). 치명타 여부는 공격을 시작할 때 굴린 값을 그대로 넘긴다
    public CombatTickResult HitExtra(CombatActor target, int minDamage, bool isCrit)
    {
        if (!IsAlive || target == null || !target.IsAlive) return default;

        return Strike(target, minDamage, isCrit);
    }

    //Privates
    //대상 하나에 피해를 계산해 적용한다(대상마다 자기 방어력으로 계산)
    private CombatTickResult Strike(CombatActor target, int minDamage, bool isCrit)
    {
        float critMultiplier = isCrit ? 1f + CritDamage / 100f : 1f;
        float damage = DamageCalculator.Calculate(Attack, DamageMultiplier, target.Defense, minDamage, critMultiplier);
        float applied = target.TakeDamage(damage);
        return new CombatTickResult(true, damage, applied, !target.IsAlive, isCrit);
    }

    private static bool Approximately(float a, float b)
    {
        return Mathf.Abs(a - b) <= statTolerance;
    }

    private void MoveToward(float dt, CombatActor target)
    {
        float stop = StopDistance;
        float distance = Mathf.Abs(target.X - X);
        if (MoveSpeed <= 0f || distance <= stop) return;

        float step = Mathf.Min(MoveSpeed * dt, distance - stop);
        X += Mathf.Sign(target.X - X) * step;
    }
}
