using UnityEngine;

//피해 계산기. 공격 방식 배율과 치명타 배율을 방어력 감산 전에 곱한 뒤 최소 피해 이상으로 맞춘다: max(최소 피해, 공격력 × 배율 × 치명타 배율 − 방어력).
public static class DamageCalculator
{
    public static float Calculate(float attack, float multiplier, float defense, int minDamage, float critMultiplier = 1f)
    {
        return Mathf.Max(minDamage, attack * multiplier * critMultiplier - defense);
    }
}
