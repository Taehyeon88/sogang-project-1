using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

//F11 데이터 에셋 검증. 적 등급·드랍 테이블 연결, 등급별 드랍 수치, 풀의 유효성과 종류·희귀도 분포, 웨이브 구성, GameBalance 새 수치를 확인한다.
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

    [Test]
    public void 일반_정예_보스_허수아비가_등급과_드랍_테이블에_연결되어_있다()
    {
        EnemyDataSO normal = Load<EnemyDataSO>("Enemies/Scarecrow.asset");
        EnemyDataSO elite = Load<EnemyDataSO>("Enemies/ScarecrowElite.asset");
        EnemyDataSO boss = Load<EnemyDataSO>("Enemies/ScarecrowBoss.asset");

        Assert.AreEqual(EnemyTierType.NORMAL, normal.Tier);
        Assert.AreEqual(EnemyTierType.ELITE, elite.Tier);
        Assert.AreEqual(EnemyTierType.BOSS, boss.Tier);
        Assert.AreSame(Load<DropTableSO>("Drops/DropNormal.asset"), normal.DropTable);
        Assert.AreSame(Load<DropTableSO>("Drops/DropElite.asset"), elite.DropTable);
        Assert.AreSame(Load<DropTableSO>("Drops/DropBoss.asset"), boss.DropTable);
        Assert.Less(normal.MaxHP, elite.MaxHP);
        Assert.Less(elite.MaxHP, boss.MaxHP);
    }

    [Test]
    public void 등급별_드랍_수치가_기획서_초안과_같다()
    {
        DropTableSO normal = Load<DropTableSO>("Drops/DropNormal.asset");
        DropTableSO elite = Load<DropTableSO>("Drops/DropElite.asset");
        DropTableSO boss = Load<DropTableSO>("Drops/DropBoss.asset");

        Assert.AreEqual(0.3f, normal.DropChance, delta);
        Assert.AreEqual(1, normal.Rolls);
        CollectionAssert.AreEqual(new[] { 70f, 22f, 7f, 1f }, normal.RarityWeights);

        Assert.AreEqual(1f, elite.DropChance, delta);
        Assert.AreEqual(1, elite.Rolls);
        CollectionAssert.AreEqual(new[] { 50f, 32f, 15f, 3f }, elite.RarityWeights);

        Assert.AreEqual(1f, boss.DropChance, delta);
        Assert.AreEqual(2, boss.Rolls);
        CollectionAssert.AreEqual(new[] { 0f, 50f, 38f, 12f }, boss.RarityWeights);

        foreach (DropTableSO table in new[] { normal, elite, boss })
        {
            CollectionAssert.AreEqual(new[] { 45f, 35f, 20f }, table.CategoryWeights);
        }
    }

    [Test]
    public void 드랍_풀의_모든_항목이_유효하고_종류와_희귀도가_고루_있다()
    {
        DropTableSO table = Load<DropTableSO>("Drops/DropNormal.asset");
        HashSet<ItemCategoryType> categories = new();
        HashSet<RarityType> rarities = new();

        Assert.Greater(table.Pool.Count, 0);
        foreach (DropPoolEntry entry in table.Pool)
        {
            Assert.IsNotNull(entry.Item);
            Assert.Greater(entry.Weight, 0f);
            Assert.Greater(entry.Item.ShapeCells.Count, 0, entry.Item.name);
            categories.Add(DropRoller.GetCategory(entry.Item));
            rarities.Add(entry.Item.Rarity);
        }

        Assert.AreEqual(3, categories.Count);
        Assert.AreEqual(4, rarities.Count);
    }

    [Test]
    public void 드랍_풀은_모든_종류와_희귀도_조합에_아이템이_하나_이상_있다()
    {
        DropTableSO table = Load<DropTableSO>("Drops/DropNormal.asset");
        HashSet<(ItemCategoryType, RarityType)> combos = new();
        foreach (DropPoolEntry entry in table.Pool)
        {
            combos.Add((DropRoller.GetCategory(entry.Item), entry.Item.Rarity));
        }

        foreach (ItemCategoryType category in System.Enum.GetValues(typeof(ItemCategoryType)))
        {
            foreach (RarityType rarity in System.Enum.GetValues(typeof(RarityType)))
            {
                Assert.IsTrue(combos.Contains((category, rarity)), $"풀에 없음: {category} / {rarity}");
            }
        }
    }

    [Test]
    public void 세_드랍_테이블의_풀에_신규_무기_세_종이_모두_있고_풀_크기는_17이다()
    {
        string[] weaponPaths = { "Items/Spear.asset", "Items/DualAxes.asset", "Items/Saw.asset" };
        foreach (string tablePath in new[] { "Drops/DropNormal.asset", "Drops/DropElite.asset", "Drops/DropBoss.asset" })
        {
            DropTableSO table = Load<DropTableSO>(tablePath);
            Assert.AreEqual(17, table.Pool.Count, tablePath);
            foreach (string weaponPath in weaponPaths)
            {
                WeaponItemSO weapon = Load<WeaponItemSO>(weaponPath);
                bool found = false;
                foreach (DropPoolEntry entry in table.Pool)
                {
                    if (entry.Item == weapon) found = true;
                }
                Assert.IsTrue(found, $"{tablePath}에 {weaponPath} 없음");
            }
        }
    }

    [Test]
    public void 세_드랍_테이블이_같은_풀을_가진다()
    {
        DropTableSO normal = Load<DropTableSO>("Drops/DropNormal.asset");
        DropTableSO elite = Load<DropTableSO>("Drops/DropElite.asset");
        DropTableSO boss = Load<DropTableSO>("Drops/DropBoss.asset");

        Assert.AreEqual(normal.Pool.Count, elite.Pool.Count);
        Assert.AreEqual(normal.Pool.Count, boss.Pool.Count);
    }

    [Test]
    public void 테스트_웨이브는_일반_일반_정예이고_보스_웨이브는_보스_하나다()
    {
        WaveDataSO testWave = Load<WaveDataSO>("Waves/TestWave.asset");
        WaveDataSO bossWave = Load<WaveDataSO>("Waves/BossWave.asset");

        Assert.AreEqual(3, testWave.Enemies.Count);
        Assert.AreEqual(EnemyTierType.NORMAL, testWave.Enemies[0].Tier);
        Assert.AreEqual(EnemyTierType.NORMAL, testWave.Enemies[1].Tier);
        Assert.AreEqual(EnemyTierType.ELITE, testWave.Enemies[2].Tier);
        Assert.AreEqual(1, bossWave.Enemies.Count);
        Assert.AreEqual(EnemyTierType.BOSS, bossWave.Enemies[0].Tier);
    }

    [Test]
    public void GameBalance의_드랍_수치가_기획서와_같다()
    {
        GameBalanceSO balance = Load<GameBalanceSO>("GameBalance.asset");

        Assert.AreEqual(15, balance.PityThreshold);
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
