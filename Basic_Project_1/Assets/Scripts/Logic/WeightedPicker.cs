using System;
using System.Collections.Generic;

//가중치 선택기. 0 이하 가중치는 제외하고, 주입된 난수(0 이상 1 미만)로 가중치 비율대로 하나를 고른다.
public static class WeightedPicker
{
    //고른 인덱스를 돌려준다. 양수 가중치가 하나도 없으면 -1
    public static int Pick(IReadOnlyList<float> weights, Func<float> rng)
    {
        float total = 0f;
        int lastPositive = -1;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0f) continue;

            total += weights[i];
            lastPositive = i;
        }
        if (lastPositive < 0) return -1;

        float target = rng() * total;
        float cumulative = 0f;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0f) continue;

            cumulative += weights[i];
            if (target < cumulative) return i;
        }
        return lastPositive;
    }
}
