using System;
using UnityEngine;

//스탯 % 버프 한 항목. 어떤 스탯을 몇 퍼센트 올리는지 가진다.
[Serializable]
public class StatBuff
{
    [field: SerializeField] public StatType Stat { get; private set; }
    [field: SerializeField] public float Percent { get; private set; }

    public StatBuff() { }

    public StatBuff(StatType stat, float percent)
    {
        Stat = stat;
        Percent = percent;
    }
}
