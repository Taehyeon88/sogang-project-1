using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

//강화·판매 에셋 검증. 강화 규칙(최대 +9, 단계별 성공률), 등급별 재료 보너스, 세대별 비용·단계당 공격력·판매가 표가 기획서 「강화·골드 경제」와 같고 규칙성(2세대 = 1세대 × 3, 희귀 = 일반 + 45, 에픽 = 일반 + 185)을 지키는지 확인한다.
public class EnhanceAssetTests
{
    private const string datas = "Assets/Datas/";

    private static readonly float[] rates = { 100, 95, 90, 80, 70, 55, 40, 30, 20 };
    private static readonly int[] gen1Costs = { 10, 20, 35, 50, 70, 95, 120, 150, 185 };
    private static readonly int[] gen1Common = { 15, 20, 25, 35, 50, 70, 100, 135, 180, 235 };

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(datas + path);
        Assert.IsNotNull(asset, $"에셋 없음: {path}");
        return asset;
    }

    private static List<int> Prices(GenerationSO generation, RarityType rarity)
    {
        foreach (SellPriceRow row in generation.SellPrices)
        {
            if (row.Rarity == rarity) return row.Prices;
        }
        Assert.Fail($"판매가 행 없음: {generation.name} {rarity}");
        return null;
    }

    [Test]
    public void 강화_규칙은_최대_9강이고_단계별_성공률이_기획서와_같다()
    {
        EnhanceRuleSO rule = Load<EnhanceRuleSO>("EnhanceRule.asset");

        Assert.AreEqual(9, rule.MaxLevel);
        CollectionAssert.AreEqual(rates, rule.SuccessRates);
    }

    [Test]
    public void 유물_분해_조각은_일반_10_희귀_30_에픽_100이고_고급_전설은_0이다()
    {
        RarityTableSO table = Load<RarityTableSO>("RarityTable.asset");

        Assert.AreEqual(10, RarityLookup.GetDismantleFragments(table, RarityType.COMMON));
        Assert.AreEqual(0, RarityLookup.GetDismantleFragments(table, RarityType.UNCOMMON));
        Assert.AreEqual(30, RarityLookup.GetDismantleFragments(table, RarityType.RARE));
        Assert.AreEqual(100, RarityLookup.GetDismantleFragments(table, RarityType.EPIC));
        Assert.AreEqual(0, RarityLookup.GetDismantleFragments(table, RarityType.LEGENDARY));
    }

    [Test]
    public void 재료_등급_보너스는_일반_0_희귀_10_에픽_25다()
    {
        RarityTableSO table = Load<RarityTableSO>("RarityTable.asset");

        Assert.AreEqual(0f, RarityLookup.GetEnhanceBonus(table, RarityType.COMMON));
        Assert.AreEqual(10f, RarityLookup.GetEnhanceBonus(table, RarityType.RARE));
        Assert.AreEqual(25f, RarityLookup.GetEnhanceBonus(table, RarityType.EPIC));
    }

    [Test]
    public void 세대_1의_비용과_일반_판매가가_기획서와_같고_두_세대의_단계당_공격력은_3_3이다()
    {
        GenerationSO gen1 = Load<GenerationSO>("Generations/Gen1.asset");
        GenerationSO gen2 = Load<GenerationSO>("Generations/Gen2.asset");

        CollectionAssert.AreEqual(gen1Costs, gen1.EnhanceCosts);
        CollectionAssert.AreEqual(gen1Common, Prices(gen1, RarityType.COMMON));
        Assert.AreEqual(3.3f, gen1.EnhanceAttackPercent, 0.0001f);
        Assert.AreEqual(3.3f, gen2.EnhanceAttackPercent, 0.0001f);
    }

    [Test]
    public void 판매가_표는_등급_차이와_세대_배수_규칙을_지킨다()
    {
        GenerationSO gen1 = Load<GenerationSO>("Generations/Gen1.asset");
        GenerationSO gen2 = Load<GenerationSO>("Generations/Gen2.asset");
        RarityType[] rarities = { RarityType.COMMON, RarityType.RARE, RarityType.EPIC };

        for (int i = 0; i < gen1Common.Length; i++)
        {
            Assert.AreEqual(gen1Common[i] + 45, Prices(gen1, RarityType.RARE)[i]);
            Assert.AreEqual(gen1Common[i] + 185, Prices(gen1, RarityType.EPIC)[i]);
            foreach (RarityType rarity in rarities)
            {
                Assert.AreEqual(Prices(gen1, rarity)[i] * 3, Prices(gen2, rarity)[i]);
            }
        }
        for (int i = 0; i < gen1Costs.Length; i++)
        {
            Assert.AreEqual(gen1Costs[i] * 3, gen2.EnhanceCosts[i]);
        }
    }
}
