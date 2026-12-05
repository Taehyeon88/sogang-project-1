using NUnit.Framework;
using UnityEditor;

//F16 스테이지 에셋 검증. 스테이지 1~5의 드랍 세대·드랍 테이블·웨이브 보상과 웨이브 구성(3·3·보스1, 마리당 체력·방어력)이 기획서 「스테이지 설계」와 같은지, 세대 경험치 합과 전투 수치(제한 시간·최소 피해), 무기별 방향별 공격 방식(대상 수·피해 배율·공속 배율), 무기별 기본 수치·레벨별 공격력, 유물·지원 판매가를 확인한다.
public class StageAssetTests
{
    private const string datas = "Assets/Datas/";
    private const float delta = 0.0001f;

    //스테이지별 (골드, 경험치, 일반 방어력, 보스 방어력, 1웨이브 체력, 2웨이브 체력, 보스 체력)
    private static readonly int[,] table =
    {
        { 15, 10, 0, 20, 2500, 2800, 4750 },
        { 25, 15, 20, 65, 7150, 7950, 10200 },
        { 45, 30, 35, 100, 12850, 14300, 18150 },
        { 60, 40, 40, 110, 16900, 18750, 23900 },
        { 75, 50, 45, 130, 22750, 25300, 32450 },
    };

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(datas + path);
        Assert.IsNotNull(asset, $"에셋 없음: {path}");
        return asset;
    }

    private static int Sum(GenerationSO generation)
    {
        int sum = 0;
        foreach (int exp in generation.ExpToNext) sum += exp;
        return sum;
    }

    [Test]
    public void 스테이지_다섯_개의_보상과_웨이브가_기획서와_같다()
    {
        EnemyDataSO normal = Load<EnemyDataSO>("Enemies/Scarecrow.asset");
        EnemyDataSO boss = Load<EnemyDataSO>("Enemies/ScarecrowBoss.asset");

        for (int i = 0; i < 5; i++)
        {
            StageSO stage = Load<StageSO>($"Stages/Stage{i + 1}.asset");
            string name = stage.name;

            Assert.AreEqual(i + 1, stage.Number, name);
            Assert.AreEqual(table[i, 0], stage.WaveGold, name);
            Assert.AreEqual(table[i, 1], stage.WaveExp, name);
            Assert.AreEqual(3, stage.Waves.Count, name);

            for (int w = 0; w < 2; w++)
            {
                Assert.AreSame(normal, stage.Waves[w].Enemy, name);
                Assert.AreEqual(3, stage.Waves[w].Count, name);
                Assert.AreEqual(table[i, 2], stage.Waves[w].Defense, delta, name);
                Assert.AreEqual(table[i, 4 + w], stage.Waves[w].MaxHP, delta, name);
            }

            Assert.AreSame(boss, stage.Waves[2].Enemy, name);
            Assert.AreEqual(1, stage.Waves[2].Count, name);
            Assert.AreEqual(table[i, 3], stage.Waves[2].Defense, delta, name);
            Assert.AreEqual(table[i, 6], stage.Waves[2].MaxHP, delta, name);
        }
    }

    [Test]
    public void 스테이지_1_2는_1세대_3_5는_2세대를_드랍한다()
    {
        GenerationSO gen1 = Load<GenerationSO>("Generations/Gen1.asset");
        GenerationSO gen2 = Load<GenerationSO>("Generations/Gen2.asset");
        DropTableSO drop1 = Load<DropTableSO>("Drops/DropGen1.asset");
        DropTableSO drop2 = Load<DropTableSO>("Drops/DropGen2.asset");

        for (int i = 1; i <= 5; i++)
        {
            StageSO stage = Load<StageSO>($"Stages/Stage{i}.asset");
            Assert.AreSame(i <= 2 ? gen1 : gen2, stage.DropGeneration, stage.name);
            Assert.AreSame(i <= 2 ? drop1 : drop2, stage.DropTable, stage.name);
        }

        //드랍 레벨 = 세대 시작 레벨
        Assert.AreEqual(1, gen1.StartLevel);
        Assert.AreEqual(10, gen2.StartLevel);
    }

    [Test]
    public void 세대별_경험치통_합이_기획서와_같다()
    {
        Assert.AreEqual(182, Sum(Load<GenerationSO>("Generations/Gen1.asset")));
        Assert.AreEqual(2340, Sum(Load<GenerationSO>("Generations/Gen2.asset")));
    }

    [Test]
    public void 전투_수치가_기획서와_같다()
    {
        GameBalanceSO balance = Load<GameBalanceSO>("GameBalance.asset");

        Assert.AreEqual(30f, balance.WaveTimeLimit, delta);
        Assert.AreEqual(10, balance.MinDamage);
    }

    //직업별 (에셋, 공격력 배율, 공격 속도, 치명타 확률, 치명타 때 더해지는 피해 %)
    [TestCase("Units/Spearman.asset", 1.18f, 0.77f, 5f, 50f)]
    [TestCase("Units/Swordsman.asset", 1f, 1f, 5f, 50f)]
    [TestCase("Units/Archer.asset", 0.82f, 1.3f, 5f, 50f)]
    [TestCase("Units/Sawyer.asset", 0.51f, 2f, 20f, 50f)]
    [TestCase("Units/Berserker.asset", 0.94f, 0.88f, 15f, 120f)]
    public void 무기별_기본_수치가_기획서와_같다(string path, float multiplier, float attackSpeed, float critChance, float critDamage)
    {
        UnitClassSO unit = Load<UnitClassSO>(path);

        Assert.AreEqual(multiplier, unit.AttackMultiplier, delta, path);
        Assert.AreEqual(attackSpeed, unit.AttackSpeed, delta, path);
        Assert.AreEqual(critChance, unit.CritChance, delta, path);
        Assert.AreEqual(critDamage, unit.CritDamage, delta, path);
    }

    //1세대 레벨별 공격력 표(창·검·활)의 일부
    [TestCase("Units/Spearman.asset", 1, 118)]
    [TestCase("Units/Spearman.asset", 3, 128)]
    [TestCase("Units/Spearman.asset", 5, 147)]
    [TestCase("Units/Spearman.asset", 10, 236)]
    [TestCase("Units/Swordsman.asset", 2, 103)]
    [TestCase("Units/Swordsman.asset", 6, 136)]
    [TestCase("Units/Swordsman.asset", 9, 181)]
    [TestCase("Units/Archer.asset", 4, 95)]
    [TestCase("Units/Archer.asset", 7, 122)]
    [TestCase("Units/Archer.asset", 10, 164)]
    public void 세대1_레벨별_공격력이_기획서_표와_같다(string path, int level, int expected)
    {
        GenerationSO gen1 = Load<GenerationSO>("Generations/Gen1.asset");

        Assert.AreEqual(expected, ItemLevelCurve.GetAttack(gen1, level, Load<UnitClassSO>(path).AttackMultiplier), $"{path} {level}레벨");
    }

    //2세대 레벨별 공격력 표의 일부
    [TestCase("Units/Spearman.asset", 10, 260)]
    [TestCase("Units/Spearman.asset", 30, 437)]
    [TestCase("Units/Archer.asset", 20, 217)]
    [TestCase("Units/Sawyer.asset", 10, 112)]
    [TestCase("Units/Sawyer.asset", 20, 135)]
    [TestCase("Units/Sawyer.asset", 30, 189)]
    [TestCase("Units/Berserker.asset", 15, 221)]
    [TestCase("Units/Berserker.asset", 30, 348)]
    public void 세대2_레벨별_공격력이_기획서_표와_같다(string path, int level, int expected)
    {
        GenerationSO gen2 = Load<GenerationSO>("Generations/Gen2.asset");

        Assert.AreEqual(expected, ItemLevelCurve.GetAttack(gen2, level, Load<UnitClassSO>(path).AttackMultiplier), $"{path} {level}레벨");
    }

    [Test]
    public void 유물_지원_판매가는_등급별_30_120_400이다()
    {
        RarityTableSO table = Load<RarityTableSO>("RarityTable.asset");

        Assert.AreEqual(30, RarityLookup.GetSellPrice(table, RarityType.COMMON));
        Assert.AreEqual(120, RarityLookup.GetSellPrice(table, RarityType.RARE));
        Assert.AreEqual(400, RarityLookup.GetSellPrice(table, RarityType.EPIC));
    }

    //무기별 방향별 공격 방식 (무기, 세로 대상 수·피해 배율·공속 배율, 가로 대상 수·피해 배율·공속 배율)
    [TestCase("Spear", 1, 1f, 1f, 2, 0.7f, 1f)]
    [TestCase("Sword", 3, 0.6f, 1f, 1, 1f, 1f)]
    [TestCase("Bow", 2, 0.7f, 1f, 1, 1.1f, 0.9f)]
    [TestCase("Saw", 3, 0.6f, 1f, 1, 1.5f, 0.6f)]
    public void 무기별_공격_방식이_기획서와_같다(string weaponName, int verticalTargets, float verticalDamage, float verticalSpeed,
        int horizontalTargets, float horizontalDamage, float horizontalSpeed)
    {
        WeaponItemSO weapon = Load<WeaponItemSO>($"Items/Weapons/{weaponName}.asset");

        Assert.IsFalse(weapon.OrientationLocked, weaponName);
        AssertMode(weapon.VerticalMode, verticalTargets, verticalDamage, verticalSpeed, weaponName + " 세로");
        AssertMode(weapon.HorizontalMode, horizontalTargets, horizontalDamage, horizontalSpeed, weaponName + " 가로");
    }

    [Test]
    public void 쌍도끼는_방향_고정이고_2명에게_0점8배다()
    {
        WeaponItemSO axes = Load<WeaponItemSO>("Items/Weapons/DualAxes.asset");

        Assert.IsTrue(axes.OrientationLocked);
        AssertMode(axes.VerticalMode, 2, 0.8f, 1f, "쌍도끼");
    }

    private static void AssertMode(AttackModeSO mode, int targets, float damage, float speed, string label)
    {
        Assert.IsNotNull(mode, label);
        Assert.AreEqual(targets, mode.MaxTargets, label);
        Assert.AreEqual(damage, mode.DamageMultiplier, delta, label);
        Assert.AreEqual(speed, mode.AttackSpeedMultiplier, delta, label);
    }
}
