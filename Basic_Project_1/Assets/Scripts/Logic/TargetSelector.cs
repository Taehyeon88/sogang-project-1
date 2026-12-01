using System.Collections.Generic;
using UnityEngine;

//타깃 선택기. 살아 있는 후보 중 x축 거리가 가장 가까운 개체를 고른다(동거리는 목록에서 먼저 나온 쪽).
public static class TargetSelector
{
    public static CombatActor FindNearest(CombatActor from, IReadOnlyList<CombatActor> candidates)
    {
        CombatActor best = null;
        float bestDistance = float.MaxValue;

        foreach (CombatActor candidate in candidates)
        {
            if (candidate == null || !candidate.IsAlive) continue;

            float distance = Mathf.Abs(candidate.X - from.X);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        return best;
    }
}
