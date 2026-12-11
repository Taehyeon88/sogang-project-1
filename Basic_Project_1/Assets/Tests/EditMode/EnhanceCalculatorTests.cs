using NUnit.Framework;
using UnityEngine;

//강화·판매 계산 검증. 성공률(기본 + 재료 등급 보너스, 최대 100), 비용·판매가 표 조회(판매가는 레벨과 무관), 유물 분해 조각 수, 강화 검사 결과, 성공 판정, 강화가 반영된 무기 공격력을 확인한다.
public class EnhanceCalculatorTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly int[] gen1Costs = { 10, 20, 35, 50, 70, 95, 120, 150, 185 };
    private static readonly int[] commonPrices = { 15, 20, 25, 35, 50, 70, 100, 135, 180, 235 };
    private static readonly int[] rarePrices = { 60, 65, 70, 80, 95, 115, 145, 180, 225, 280 };
    private static readonly int[] epicPrices = { 200, 205, 210, 220, 235, 255, 285, 320, 365, 420 };

    private EnhanceRuleSO rule;
    private RarityTableSO rarityTable;
    private GenerationSO gen1;
    private GenerationSO gen2;
    private WeaponItemSO bow;
    private WeaponItemSO sword;
    private int nextId;

    [SetUp]
    public void SetUp()
    {
        rule = TestSoFactory.EnhanceRule(9, 100f, 95f, 90f, 80f, 70f, 55f, 40f, 30f, 20f);
        rarityTable = TestSoFactory.RarityTable();
        gen1 = TestSoFactory.WithEnhance(TestSoFactory.Generation(1, 1, 10, 100f, 2.11f, 1f), gen1Costs, 3.3f,
            commonPrices, rarePrices, epicPrices);
        gen2 = TestSoFactory.WithEnhance(TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f), gen1Costs, 3.3f,
            commonPrices);
        UnitClassSO archer = TestSoFactory.UnitClass();
        bow = TestSoFactory.WithRarityLines(TestSoFactory.Weapon(cell1, archer, displayName: "활"), (StatType.ATTACK, 30f));
        sword = TestSoFactory.Weapon(cell1, archer, displayName: "검");
        nextId = 1;
    }

    private ItemInstance Make(ItemDataSO data, GenerationSO generation, RarityType rarity = RarityType.COMMON,
        int level = 0, int enhance = 0)
    {
        ItemInstance item = new(nextId++, data, generation, rarity, level);
        item.SetEnhanceLevel(enhance);
        return item;
    }

    //성공률
    [Test]
    public void 성공률은_단계별_기본_확률에_재료_등급_보너스를_더한다()
    {
        ItemInstance target = Make(bow, gen1, enhance: 6);

        EnhanceChance common = EnhanceCalculator.GetChance(rule, target, Make(bow, gen1), rarityTable);
        EnhanceChance rare = EnhanceCalculator.GetChance(rule, target, Make(bow, gen1, RarityType.RARE), rarityTable);
        EnhanceChance epic = EnhanceCalculator.GetChance(rule, target, Make(bow, gen1, RarityType.EPIC), rarityTable);

        Assert.AreEqual(40f, common.Total);
        Assert.AreEqual(50f, rare.Total);
        Assert.AreEqual(40f, epic.BaseRate);
        Assert.AreEqual(25f, epic.MaterialBonus);
        Assert.AreEqual(65f, epic.Total);
    }

    [Test]
    public void 성공률은_100을_넘지_않고_재료가_없으면_보너스가_0이다()
    {
        ItemInstance target = Make(bow, gen1, enhance: 1);

        Assert.AreEqual(100f, EnhanceCalculator.GetChance(rule, target, Make(bow, gen1, RarityType.EPIC), rarityTable).Total);
        Assert.AreEqual(0f, EnhanceCalculator.GetChance(rule, target, null, rarityTable).MaterialBonus);
    }

    //비용·판매가
    [Test]
    public void 비용은_세대_표에서_다음_단계_값이다()
    {
        Assert.AreEqual(10, EnhanceCalculator.GetCost(Make(bow, gen1)));
        Assert.AreEqual(120, EnhanceCalculator.GetCost(Make(bow, gen1, enhance: 6)));
        Assert.AreEqual(185, EnhanceCalculator.GetCost(Make(bow, gen1, enhance: 8)));
        Assert.AreEqual(0, EnhanceCalculator.GetCost(Make(bow, null)));
    }

    [Test]
    public void 판매가는_등급과_강화_단계로_정해지고_레벨과_무관하다()
    {
        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(bow, gen1, RarityType.COMMON, 1, 2), rarityTable, out int low));
        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(bow, gen1, RarityType.COMMON, 10, 2), rarityTable, out int high));
        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(bow, gen1, RarityType.EPIC, enhance: 9), rarityTable, out int epic));

        Assert.AreEqual(25, low);
        Assert.AreEqual(25, high);
        Assert.AreEqual(420, epic);
    }

    [Test]
    public void 세대_없는_무기나_표에_없는_등급은_팔_수_없다()
    {
        Assert.IsFalse(EnhanceCalculator.TryGetSellPrice(Make(bow, null), rarityTable, out _));
        Assert.IsFalse(EnhanceCalculator.TryGetSellPrice(Make(bow, gen2, RarityType.EPIC), rarityTable, out _));
    }

    [Test]
    public void 유물만_분해할_수_있고_등급_표의_조각_수를_준다()
    {
        RelicItemSO relic = TestSoFactory.Relic(cell1);
        SupportItemSO support = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT);

        Assert.AreEqual(10, RarityLookup.GetDismantleFragments(rarityTable, RarityType.COMMON));
        Assert.AreEqual(30, RarityLookup.GetDismantleFragments(rarityTable, RarityType.RARE));
        Assert.AreEqual(100, RarityLookup.GetDismantleFragments(rarityTable, RarityType.EPIC));
        Assert.AreEqual(0, RarityLookup.GetDismantleFragments(rarityTable, RarityType.LEGENDARY));

        Assert.IsTrue(EnhanceCalculator.TryGetDismantleFragments(Make(relic, null), rarityTable, out int amount));
        Assert.AreEqual(10, amount);
        Assert.IsFalse(EnhanceCalculator.TryGetDismantleFragments(Make(bow, gen1), rarityTable, out _));
        Assert.IsFalse(EnhanceCalculator.TryGetDismantleFragments(Make(support, null), rarityTable, out _));
        Assert.IsFalse(EnhanceCalculator.TryGetDismantleFragments(Make(relic, null), null, out _));
    }

    [Test]
    public void 유물과_지원은_등급_표의_판매가로_팔고_표가_없으면_팔_수_없다()
    {
        RelicItemSO relic = TestSoFactory.Relic(cell1);
        SupportItemSO support = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT);

        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(relic, null), rarityTable, out int relicPrice));
        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(support, null, RarityType.RARE), rarityTable, out int rareSupport));
        Assert.IsTrue(EnhanceCalculator.TryGetSellPrice(Make(support, null, RarityType.EPIC), rarityTable, out int epicSupport));

        Assert.AreEqual(30, relicPrice);
        Assert.AreEqual(120, rareSupport);
        Assert.AreEqual(400, epicSupport);
        Assert.IsFalse(EnhanceCalculator.TryGetSellPrice(Make(relic, null), null, out _));
    }

    //검사
    [Test]
    public void 검사는_대상_재료_골드를_순서대로_본다()
    {
        ItemInstance target = Make(bow, gen1, enhance: 6);
        RelicItemSO relic = TestSoFactory.Relic(cell1);

        Assert.AreEqual(EnhanceCheckType.NO_TARGET, EnhanceCalculator.Check(rule, null, null, 999));
        Assert.AreEqual(EnhanceCheckType.NOT_ENHANCEABLE, EnhanceCalculator.Check(rule, Make(relic, null), null, 999));
        Assert.AreEqual(EnhanceCheckType.NOT_ENHANCEABLE, EnhanceCalculator.Check(rule, Make(bow, null), null, 999));
        Assert.AreEqual(EnhanceCheckType.MAX_LEVEL, EnhanceCalculator.Check(rule, Make(bow, gen1, enhance: 9), Make(bow, gen1), 999));
        Assert.AreEqual(EnhanceCheckType.NO_MATERIAL, EnhanceCalculator.Check(rule, target, null, 999));
        Assert.AreEqual(EnhanceCheckType.SAME_ITEM, EnhanceCalculator.Check(rule, target, target, 999));
        Assert.AreEqual(EnhanceCheckType.MATERIAL_MISMATCH, EnhanceCalculator.Check(rule, target, Make(sword, gen1), 999));
        Assert.AreEqual(EnhanceCheckType.MATERIAL_MISMATCH, EnhanceCalculator.Check(rule, target, Make(bow, gen2), 999));
        Assert.AreEqual(EnhanceCheckType.NOT_ENOUGH_GOLD, EnhanceCalculator.Check(rule, target, Make(bow, gen1), 119));
        Assert.AreEqual(EnhanceCheckType.OK, EnhanceCalculator.Check(rule, target, Make(bow, gen1), 120));
    }

    [Test]
    public void 재료의_등급_레벨_강화_단계는_검사에_영향이_없다()
    {
        ItemInstance target = Make(bow, gen1, RarityType.COMMON, 1);
        ItemInstance material = Make(bow, gen1, RarityType.EPIC, 10, 5);

        Assert.AreEqual(EnhanceCheckType.OK, EnhanceCalculator.Check(rule, target, material, 10));
    }

    //판정
    [Test]
    public void 난수가_성공률보다_작으면_성공한다()
    {
        EnhanceChance chance = new(40f, 25f);

        Assert.IsTrue(EnhanceCalculator.Roll(chance, () => 0.6f));
        Assert.IsFalse(EnhanceCalculator.Roll(chance, () => 0.7f));
        Assert.IsTrue(EnhanceCalculator.Roll(new EnhanceChance(100f, 0f), () => 0.9999f));
    }

    //강화 효과
    [Test]
    public void 단계당_공격력은_곡선_공격력에_단순_합산으로_곱한다()
    {
        Assert.AreEqual(1f, EnhanceCalculator.GetAttackMultiplier(Make(bow, gen1)), 0.0001f);
        Assert.AreEqual(1.297f, EnhanceCalculator.GetAttackMultiplier(Make(bow, gen1, enhance: 9)), 0.0001f);
        Assert.AreEqual(1f, EnhanceCalculator.GetAttackMultiplier(Make(bow, null, enhance: 9)), 0.0001f);
    }

    [Test]
    public void 강화는_등급_추가_줄보다_먼저_적용된다()
    {
        float gen1EpicMax = ItemStatCalculator.GetWeaponBase(Make(bow, gen1, RarityType.EPIC, 10, 9), rarityTable).Attack;
        float gen2CommonMax = ItemStatCalculator.GetWeaponBase(Make(bow, gen2, RarityType.COMMON, 30, 9), rarityTable).Attack;

        Assert.AreEqual(337.22f, gen1EpicMax, 0.01f);
        Assert.AreEqual(479.89f, gen2CommonMax, 0.01f);
    }

    [Test]
    public void 일반_9강은_같은_레벨_에픽_0강을_넘지_못한다()
    {
        float commonMax = ItemStatCalculator.GetWeaponBase(Make(bow, gen1, RarityType.COMMON, 10, 9), rarityTable).Attack;
        float epicZero = ItemStatCalculator.GetWeaponBase(Make(bow, gen1, RarityType.EPIC, 10), rarityTable).Attack;

        Assert.Less(commonMax, epicZero);
    }
}
