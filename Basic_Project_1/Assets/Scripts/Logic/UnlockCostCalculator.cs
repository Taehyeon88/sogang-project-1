using UnityEngine;

//칸 해금 비용 계산기(순수 함수). 비용(유물 조각) = 첫 비용 + 증가량 × 지금까지 해금한 횟수. 첫 해금은 횟수 0이라 첫 비용 그대로다.
public static class UnlockCostCalculator
{
    //Publics
    //balance가 없으면 0. 횟수가 음수면 0으로 본다
    public static int GetCost(GameBalanceSO balance, int unlockedCount)
    {
        if (balance == null) return 0;

        return GetCost(balance.UnlockFirstCost, balance.UnlockCostStep, unlockedCount);
    }

    public static int GetCost(int firstCost, int step, int unlockedCount)
    {
        return firstCost + step * Mathf.Max(0, unlockedCount);
    }
}
