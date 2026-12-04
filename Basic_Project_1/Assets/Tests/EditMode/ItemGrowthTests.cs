using NUnit.Framework;

//아이템 세대·레벨 검증. 성장 곡선이 기획서 세대 간 역전 표를 재현하는지, 경험치 표 합계, 레벨업 반복과 레벨 상한에서 남은 경험치를 버리는지 확인한다.
public class ItemGrowthTests
{
    private static GenerationSO Gen1()
    {
        return TestSoFactory.Generation(1, 1, 10, 100f, 4f, 0.79f, 10, 13, 15, 18, 20, 23, 25, 28, 30);
    }

    private static GenerationSO Gen2()
    {
        int[] exp = new int[20];
        for (int i = 0; i < exp.Length; i++) exp[i] = 60 + 6 * i;
        return TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f, exp);
    }

    //성장 곡선
    [TestCase(10, 220)]
    [TestCase(15, 235)]
    [TestCase(20, 265)]
    [TestCase(25, 310)]
    [TestCase(30, 370)]
    public void 세대2_일반_공격력은_역전_표와_같다(int level, int expected)
    {
        Assert.AreEqual(expected, ItemLevelCurve.GetAttack(Gen2(), level));
    }

    [Test]
    public void 세대1은_시작_레벨에서_기준값이고_10레벨에서_200이다()
    {
        Assert.AreEqual(100, ItemLevelCurve.GetAttack(Gen1(), 1));
        Assert.AreEqual(200, ItemLevelCurve.GetAttack(Gen1(), 10));
    }

    [Test]
    public void 세대2_일반은_20레벨쯤_세대1_에픽을_역전한다()
    {
        float gen1Epic = ItemLevelCurve.GetAttack(Gen1(), 10) * 1.3f;

        Assert.Less(ItemLevelCurve.GetAttack(Gen2(), 15), gen1Epic);
        Assert.Greater(ItemLevelCurve.GetAttack(Gen2(), 20), gen1Epic);
    }

    [Test]
    public void 세대가_없으면_곡선_공격력은_0이다()
    {
        Assert.AreEqual(0, ItemLevelCurve.GetAttack(null, 5));
    }

    //경험치
    [Test]
    public void 세대별_경험치_표_합계는_기획서와_같다()
    {
        Assert.AreEqual(182, Sum(Gen1()));
        Assert.AreEqual(2340, Sum(Gen2()));
    }

    [Test]
    public void 경험치를_채우면_여러_레벨을_한_번에_오르고_남은_경험치를_이어간다()
    {
        LevelProgress progress = ItemLeveling.AddExp(Gen1(), 1, 0, 30);

        Assert.AreEqual(3, progress.Level);
        Assert.AreEqual(7, progress.Exp);
    }

    [Test]
    public void 레벨_상한에_닿으면_남은_경험치를_버린다()
    {
        LevelProgress reached = ItemLeveling.AddExp(Gen1(), 9, 0, 100);
        LevelProgress capped = ItemLeveling.AddExp(Gen1(), 10, 0, 50);

        Assert.AreEqual(10, reached.Level);
        Assert.AreEqual(0, reached.Exp);
        Assert.AreEqual(10, capped.Level);
        Assert.AreEqual(0, capped.Exp);
    }

    [Test]
    public void 다음_레벨_필요_경험치는_표에서_읽고_상한이면_0이다()
    {
        Assert.AreEqual(10, ItemLeveling.GetExpToNext(Gen1(), 1));
        Assert.AreEqual(174, ItemLeveling.GetExpToNext(Gen2(), 29));
        Assert.AreEqual(0, ItemLeveling.GetExpToNext(Gen2(), 30));
    }

    private static int Sum(GenerationSO generation)
    {
        int sum = 0;
        foreach (int exp in generation.ExpToNext) sum += exp;
        return sum;
    }
}
