using System;
using System.Collections.Generic;
using UnityEngine;

//빙고 한 단계. 완성된 줄 수가 Lines 이상일 때 적용되는 전체 % 버프 목록을 가진다.
[Serializable]
public class BingoTier
{
    [field: SerializeField] public int Lines { get; private set; }
    [field: SerializeField] public List<StatBuff> Buffs { get; private set; } = new();

    public BingoTier() { }

    public BingoTier(int lines, List<StatBuff> buffs)
    {
        Lines = lines;
        Buffs = buffs;
    }
}
