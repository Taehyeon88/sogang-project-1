using System;
using System.Collections.Generic;
using UnityEngine;

//빙고 한 단계. 완성된 줄 수가 Lines 이상일 때 적용되는 전체 % 버프 목록을 가진다.
[Serializable]
public class BingoTier
{
    [field: SerializeField, Tooltip("이 단계가 적용되는 최소 완성 줄 수")] public int Lines { get; private set; }
    [field: SerializeField, Tooltip("이 단계에서 모든 무기에 주는 % 버프 목록")] public List<StatBuff> Buffs { get; private set; } = new();

    public BingoTier() { }

    public BingoTier(int lines, List<StatBuff> buffs)
    {
        Lines = lines;
        Buffs = buffs;
    }
}
