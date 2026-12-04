using System;
using System.Collections.Generic;
using UnityEngine;

//배치 원 계산기. 유닛이 설 자리를 사거리 지점 중심 원 안의 랜덤 오프셋(dx: 적 쪽이 +, dy: 화면 위가 +)으로 정한다. 적보다 앞에 서지 않도록 dx 상한을 두고, 같은 직업 유닛과는 가능한 한 최소 거리를 띄운다(못 띄우면 가장 먼 후보).
public static class FormationPlanner
{
    private const int maxTries = 20;

    public static Vector2 PickOffset(IReadOnlyList<Vector2> sameClassOffsets, float radius, float minDistance, float maxDx, Func<float> rng)
    {
        Vector2 best = Vector2.zero;
        float bestDistance = -1f;

        for (int i = 0; i < maxTries; i++)
        {
            Vector2 candidate = Sample(radius, maxDx, rng);
            float distance = NearestDistance(candidate, sameClassOffsets);
            if (distance >= minDistance) return candidate;
            if (distance <= bestDistance) continue;

            best = candidate;
            bestDistance = distance;
        }
        return best;
    }

    //Privates
    //원 안 균일 샘플. dx 상한을 넘는 점은 상한으로 접는다(상한이 원 밖이면 그대로)
    private static Vector2 Sample(float radius, float maxDx, Func<float> rng)
    {
        float r = Mathf.Max(0f, radius) * Mathf.Sqrt(rng());
        float angle = rng() * Mathf.PI * 2f;
        Vector2 point = new(r * Mathf.Cos(angle), r * Mathf.Sin(angle));
        if (point.x > maxDx) point.x = maxDx;
        return point;
    }

    private static float NearestDistance(Vector2 point, IReadOnlyList<Vector2> others)
    {
        float nearest = float.MaxValue;
        if (others == null) return nearest;

        foreach (Vector2 other in others)
        {
            nearest = Mathf.Min(nearest, Vector2.Distance(point, other));
        }
        return nearest;
    }
}
