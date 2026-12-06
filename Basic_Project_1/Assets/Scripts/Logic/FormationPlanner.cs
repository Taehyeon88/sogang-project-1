using System;
using System.Collections.Generic;
using UnityEngine;

//배치 타원 계산기. 유닛이 설 자리를 사거리 지점 중심 타원 안의 랜덤 오프셋(dx: 적 쪽이 +, dy: 화면 위가 +)으로 정한다. 적보다 앞에 서지 않도록 dx 상한을 두고, 모든 유닛과 가능한 한 최소 간격을 띄운다(못 띄우면 가장 간격이 먼 후보). 위아래로 구분하므로 간격은 dy 차이로만 잰다(같은 높이면 dx가 달라도 겹친 것으로 본다).
public static class FormationPlanner
{
    private const int maxTries = 20;

    public static Vector2 PickOffset(IReadOnlyList<Vector2> otherOffsets, float radiusX, float radiusY, float minDistance, float maxDx, Func<float> rng)
    {
        Vector2 best = Vector2.zero;
        float bestDistance = -1f;

        for (int i = 0; i < maxTries; i++)
        {
            Vector2 candidate = Sample(radiusX, radiusY, maxDx, rng);
            float distance = NearestDy(candidate, otherOffsets);
            if (distance >= minDistance) return candidate;
            if (distance <= bestDistance) continue;

            best = candidate;
            bestDistance = distance;
        }
        return best;
    }

    //Privates
    //타원 안 균일 샘플. dx 상한을 넘는 점은 상한으로 접는다(상한이 타원 밖이면 그대로)
    private static Vector2 Sample(float radiusX, float radiusY, float maxDx, Func<float> rng)
    {
        float r = Mathf.Sqrt(rng());
        float angle = rng() * Mathf.PI * 2f;
        Vector2 point = new(Mathf.Max(0f, radiusX) * r * Mathf.Cos(angle), Mathf.Max(0f, radiusY) * r * Mathf.Sin(angle));
        if (point.x > maxDx) point.x = maxDx;
        return point;
    }

    //다른 유닛들과의 가장 작은 높이 차(|dy|)
    private static float NearestDy(Vector2 point, IReadOnlyList<Vector2> others)
    {
        float nearest = float.MaxValue;
        if (others == null) return nearest;

        foreach (Vector2 other in others)
        {
            nearest = Mathf.Min(nearest, Mathf.Abs(point.y - other.y));
        }
        return nearest;
    }
}
