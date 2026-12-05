using System.Collections.Generic;
using UnityEngine;

//타깃 선택기. 살아 있는 후보 중 x축 거리가 가장 가까운 개체를 고른다(동거리는 목록에서 먼저 나온 쪽). 여러 명을 고를 때는 가까운 순으로 정해진 수만큼 채운다.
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

    //가까운 순으로 최대 count명을 results에 채운다(기존 내용은 지움). 0번이 FindNearest와 같은 개체
    public static void FindNearest(CombatActor from, IReadOnlyList<CombatActor> candidates, int count, List<CombatActor> results)
    {
        results.Clear();

        foreach (CombatActor candidate in candidates)
        {
            if (candidate == null || !candidate.IsAlive) continue;

            float distance = Mathf.Abs(candidate.X - from.X);
            int index = results.Count;
            while (index > 0 && distance < Mathf.Abs(results[index - 1].X - from.X)) index--;

            if (index >= count) continue;
            results.Insert(index, candidate);
            if (results.Count > count) results.RemoveAt(results.Count - 1);
        }
    }
}
