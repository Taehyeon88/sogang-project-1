using System;

//무기 공격력 성장 곡선(순수 함수). 기준 + 1차 × d + 2차 × d² (d = 레벨 − 세대 시작 레벨)을 소수에서 반올림해 자연수로 돌려준다.
public static class ItemLevelCurve
{
    public static int GetAttack(GenerationSO generation, int level)
    {
        if (generation == null) return 0;

        int d = Math.Max(0, level - generation.StartLevel);
        double value = generation.BaseAttack + generation.LinearCoef * d + generation.QuadCoef * d * d;
        return (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
