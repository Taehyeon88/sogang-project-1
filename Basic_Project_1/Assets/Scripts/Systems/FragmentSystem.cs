using System;
using UnityEngine;

//유물 조각 시스템. 보유 유물 조각을 소유하고, 바뀔 때마다 이벤트로 알린다. 지급은 EnhanceSystem(유물 분해), 소비는 CellUnlockSystem(칸 해금)이 요청한다. 골드처럼 실행 중에만 유지한다(저장하지 않음).
public class FragmentSystem : Singleton<FragmentSystem>
{
    public event Action<int> OnFragmentsChanged;
    public int Fragments { get; private set; }

    //Publics
    public void Add(int amount)
    {
        if (amount <= 0) return;

        Fragments += amount;
        OnFragmentsChanged?.Invoke(Fragments);
    }

    //유물 조각을 쓴다. 모자라면 쓰지 않고 false
    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Fragments) return false;
        if (amount == 0) return true;

        Fragments -= amount;
        OnFragmentsChanged?.Invoke(Fragments);
        return true;
    }
}
