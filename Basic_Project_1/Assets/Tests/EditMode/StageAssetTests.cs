using NUnit.Framework;
using UnityEditor;

//F16 스테이지 에셋 검증. 스테이지 1~5의 드랍 세대·드랍 테이블·웨이브 보상과 웨이브 구성(3·3·보스1, 마리당 체력·방어력)이 기획서 「스테이지 설계」와 같은지, 세대 경험치 합과 전투 수치(제한 시간·최소 피해·공격 방식 배율)를 확인한다.
public class StageAssetTests
{
    private const string datas = "Assets/Datas/";
    private const float delta = 0.0001f;

    //스테이지별 (골드, 경험치, 일반 방어력, 보스 방어력, 1웨이브 체력, 2웨이브 체력, 보스 체력)
    private static readonly int[,] table =
    {
        { 15, 10, 0, 20, 2600, 3200, 5200 },
        { 25, 15, 60, 100, 7200, 8700, 12700 },
        { 45, 30, 100, 140, 10500, 12700, 19600 },
        { 60, 40, 140, 180, 12400, 15100, 23100 },
        { 75, 50, 180, 220, 17600, 21400, 34500 },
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
        Assert.AreEqual(50, balance.MinDamage);
    }

    [Test]
    public void 공격_방식_배율은_단일_1_광역_0점6이다()
    {
        foreach (string path in new[] { "AttackModes/SingleStrike.asset", "AttackModes/SingleSnipe.asset" })
        {
            Assert.AreEqual(1f, Load<AttackModeSO>(path).DamageMultiplier, delta, path);
        }
        foreach (string path in new[] { "AttackModes/SweepSlash.asset", "AttackModes/PierceArrow.asset" })
        {
            Assert.AreEqual(0.6f, Load<AttackModeSO>(path).DamageMultiplier, delta, path);
        }
    }
}
