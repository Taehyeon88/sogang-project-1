using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

//F11·F16 데이터 에셋 검증. 허수아비 등급, 스테이지 구간별 드랍 테이블 수치(기본 확률·증가분·종류·등급 비율), 풀의 유효성과 구간별 무기 풀, GameBalance 드랍 수치를 확인한다.
public class DropAssetTests
{
    private const string datas = "Assets/Datas/";
    private const float delta = 0.0001f;

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(datas + path);
        Assert.IsNotNull(asset, $"에셋 없음: {path}");
        return asset;
    }

    private static bool Contains(DropTableSO table, ItemDataSO item)
    {
        foreach (DropPoolEntry entry in table.Pool)
        {
            if (entry.Item == item) return true;
        }
        return false;
    }

    [Test]
    public void 일반_보스_허수아비의_등급이_맞다()
    {
        Assert.AreEqual(EnemyTierType.NORMAL, Load<EnemyDataSO>("Enemies/Scarecrow.asset").Tier);
        Assert.AreEqual(EnemyTierType.BOSS, Load<EnemyDataSO>("Enemies/ScarecrowBoss.asset").Tier);
    }

    [Test]
    public void 스테이지_구간별_드랍_수치가_기획서와_같다()
    {
        DropTableSO gen1 = Load<DropTableSO>("Drops/DropGen1.asset");
        DropTableSO gen2 = Load<DropTableSO>("Drops/DropGen2.asset");

        Assert.AreEqual(0.25f, gen1.DropChance, delta);
        Assert.AreEqual(0.1f, gen1.ChanceIncrease, delta);
        Assert.AreEqual(0.2f, gen2.DropChance, delta);
        Assert.AreEqual(0.1f, gen2.ChanceIncrease, delta);
        foreach (DropTableSO table in new[] { gen1, gen2 })
        {
            Assert.AreEqual(1, table.Rolls);
            CollectionAssert.AreEqual(new[] { 65f, 25f, 10f }, table.CategoryWeights);
            CollectionAssert.AreEqual(new[] { 70f, 25f, 5f }, table.RarityWeights);
        }
    }

    [Test]
    public void 드랍_풀의_모든_항목이_유효하고_세_종류가_모두_있다()
    {
        foreach (string path in new[] { "Drops/DropGen1.asset", "Drops/DropGen2.asset" })
        {
            DropTableSO table = Load<DropTableSO>(path);
            HashSet<ItemCategoryType> categories = new();

            Assert.Greater(table.Pool.Count, 0, path);
            foreach (DropPoolEntry entry in table.Pool)
            {
                Assert.IsNotNull(entry.Item, path);
                Assert.GreaterOrEqual(entry.Weight, 0f, path);
                Assert.Greater(entry.Item.ShapeCells.Count, 0, entry.Item.name);
                categories.Add(DropRoller.GetCategory(entry.Item));
            }
            Assert.AreEqual(3, categories.Count, path);
        }
    }

    [Test]
    public void 일세대_무기_풀은_검_활_창이고_이세대는_톱과_쌍도끼가_더해진다()
    {
        DropTableSO gen1 = Load<DropTableSO>("Drops/DropGen1.asset");
        DropTableSO gen2 = Load<DropTableSO>("Drops/DropGen2.asset");
        string[] basic = { "Items/Weapons/Sword.asset", "Items/Weapons/Bow.asset", "Items/Weapons/Spear.asset" };
        string[] extra = { "Items/Weapons/Saw.asset", "Items/Weapons/DualAxes.asset" };

        foreach (string path in basic)
        {
            Assert.IsTrue(Contains(gen1, Load<ItemDataSO>(path)), path);
            Assert.IsTrue(Contains(gen2, Load<ItemDataSO>(path)), path);
        }
        foreach (string path in extra)
        {
            Assert.IsFalse(Contains(gen1, Load<ItemDataSO>(path)), path);
            Assert.IsTrue(Contains(gen2, Load<ItemDataSO>(path)), path);
        }

        int gen1Weapons = 0;
        foreach (DropPoolEntry entry in gen1.Pool)
        {
            if (entry.Item is WeaponItemSO) gen1Weapons++;
        }
        Assert.AreEqual(3, gen1Weapons);
        Assert.AreEqual(gen1.Pool.Count + 2, gen2.Pool.Count);
    }

    [Test]
    public void 이세대_풀의_활과_창은_아트가_없어_가중치가_0이고_나머지는_양수다()
    {
        DropTableSO gen2 = Load<DropTableSO>("Drops/DropGen2.asset");
        ItemDataSO bow = Load<ItemDataSO>("Items/Weapons/Bow.asset");
        ItemDataSO spear = Load<ItemDataSO>("Items/Weapons/Spear.asset");

        int zeroCount = 0;
        foreach (DropPoolEntry entry in gen2.Pool)
        {
            if (entry.Item == bow || entry.Item == spear)
            {
                Assert.AreEqual(0f, entry.Weight, entry.Item.name);
                zeroCount++;
            }
            else
            {
                Assert.Greater(entry.Weight, 0f, entry.Item.name);
            }
        }
        Assert.AreEqual(2, zeroCount);

        DropTableSO gen1 = Load<DropTableSO>("Drops/DropGen1.asset");
        foreach (DropPoolEntry entry in gen1.Pool) Assert.Greater(entry.Weight, 0f, entry.Item.name);
    }

    [Test]
    public void GameBalance의_드랍_수치가_기획서와_같다()
    {
        GameBalanceSO balance = Load<GameBalanceSO>("GameBalance.asset");

        Assert.AreEqual(15, balance.PityThreshold);
        Assert.AreEqual(3f, balance.DropShowDuration, delta);
        Assert.AreEqual(0.5f, balance.CollectDuration, delta);
        Assert.AreEqual(2, balance.WeaponBoostMaxCount);
        Assert.AreEqual(2f, balance.WeaponBoostMultiplier, delta);
        Assert.AreEqual(0.5f, balance.RelicOverWeaponMultiplier, delta);
        Assert.AreEqual(0.5f, balance.RepeatItemMultiplier, delta);
    }

    [Test]
    public void DropRules_From은_GameBalance_값을_그대로_옮긴다()
    {
        GameBalanceSO balance = Load<GameBalanceSO>("GameBalance.asset");

        DropRules rules = DropRules.From(balance);

        Assert.AreEqual(balance.PityThreshold, rules.PityThreshold);
        Assert.AreEqual(balance.WeaponBoostMaxCount, rules.WeaponBoostMaxCount);
        Assert.AreEqual(balance.WeaponBoostMultiplier, rules.WeaponBoostMultiplier, delta);
        Assert.AreEqual(balance.RelicOverWeaponMultiplier, rules.RelicOverWeaponMultiplier, delta);
        Assert.AreEqual(balance.RepeatItemMultiplier, rules.RepeatItemMultiplier, delta);
    }
}
