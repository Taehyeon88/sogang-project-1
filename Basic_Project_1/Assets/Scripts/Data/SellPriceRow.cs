using System;
using System.Collections.Generic;
using UnityEngine;

//판매가 표의 한 행. 한 등급의 강화 단계별 판매가(0번 = +0).
[Serializable]
public class SellPriceRow
{
    [field: SerializeField] public RarityType Rarity { get; private set; }
    [field: SerializeField] public List<int> Prices { get; private set; } = new();

    public SellPriceRow() { }

    public SellPriceRow(RarityType rarity, List<int> prices)
    {
        Rarity = rarity;
        Prices = prices;
    }
}
