using System;
using UnityEngine;

//골드 시스템. 보유 골드를 소유하고, 늘어날 때마다 이벤트로 알린다. 지급은 StageSystem(웨이브 클리어 보상)이 요청한다.
public class GoldSystem : Singleton<GoldSystem>
{
    public event Action<int> OnGoldChanged;
    public int Gold { get; private set; }

    //Publics
    public void Add(int amount)
    {
        if (amount <= 0) return;

        Gold += amount;
        OnGoldChanged?.Invoke(Gold);
    }
}
