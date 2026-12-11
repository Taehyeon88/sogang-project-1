using UnityEngine;

//잠긴 칸 해금 규칙(순수 계산). 해금 비용은 이 한 곳에서만 계산한다.
public static class CellUnlockRules
{
    //해금 비용(유물 조각) = 첫 비용 + 증가폭 × 지금까지 해금한 횟수
    public static int GetCost(int unlockCount, int baseCost, int costStep)
    {
        return baseCost + costStep * Mathf.Max(0, unlockCount);
    }
}
