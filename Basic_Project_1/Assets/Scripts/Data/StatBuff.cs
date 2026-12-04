using System;
using UnityEngine;

//스탯 % 버프 한 항목. 어떤 스탯을 몇 퍼센트 올리는지 가진다.
[Serializable]
public class StatBuff
{
    [field: SerializeField, Tooltip("올릴 스탯")] public StatType Stat { get; private set; }
    [field: SerializeField, Tooltip("올리는 비율(%). 예: 15 = +15%")] public float Percent { get; private set; }

    public StatBuff() { }

    public StatBuff(StatType stat, float percent)
    {
        Stat = stat;
        Percent = percent;
    }
}
