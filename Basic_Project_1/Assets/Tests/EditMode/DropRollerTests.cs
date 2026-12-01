using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

//F11 DropRoller 검증. 난수 시퀀스를 주입해 드랍 확률, 확정 드랍, 굴림 개수, 종류 보정, 천장, 연속 방지, 풀 대체, 빈 풀을 결정적으로 확인한다.
public class DropRollerTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly float[] categoryWeights = { 45f, 35f, 20f };
    private static readonly float[] rarityWeights = { 70f, 22f, 7f, 1f };
    private static readonly DropRules rules = new(15, 2, 2f, 0.5f, 0.5f);

    //주어진 값을 차례로 돌려주고, 다 쓰면 0을 돌려주는 난수 공급원
    private static Func<float> Seq(params float[] values)
    {
        int index = 0;
        return () => index < values.Length ? values[index++] : 0f;
    }

    private static WeaponItemSO Weapon(RarityType rarity = RarityType.COMMON, string name = "무기")
    {
        return TestSoFactory.WithRarity(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name), rarity);
    }

    private static RelicItemSO Relic(RarityType rarity = RarityType.COMMON)
    {
        return TestSoFactory.WithRarity(TestSoFactory.Relic(cell1), rarity);
    }

    private static SupportItemSO Support(RarityType rarity = RarityType.COMMON)
    {
        return TestSoFactory.WithRarity(TestSoFactory.Support(cell1, SupportAreaType.GLOBAL), rarity);
    }

    private static DropContext Context(int weapons = 5, int relics = 0, ItemDataSO previous = null, int pity = 0)
    {
        return new DropContext(weapons, relics, previous, pity);
    }

    //무기(일반·희귀), 유물(일반), 지원(일반)이 한 개씩 있는 풀
    private static DropTableSO StandardTable(float chance, int rolls, out WeaponItemSO weaponCommon,
        out WeaponItemSO weaponRare, out RelicItemSO relicCommon, out SupportItemSO supportCommon)
    {
        weaponCommon = Weapon(RarityType.COMMON, "일반무기");
        weaponRare = Weapon(RarityType.RARE, "희귀무기");
        relicCommon = Relic();
        supportCommon = Support();
        return TestSoFactory.DropTable(chance, rolls, categoryWeights, rarityWeights, weaponCommon, weaponRare, relicCommon, supportCommon);
    }

    //드랍 여부
    [Test]
    public void 드랍_확률에서_탈락하면_아무것도_나오지_않고_상태가_그대로다()
    {
        DropTableSO table = StandardTable(0.3f, 1, out _, out _, out _, out _);
        ItemDataSO previous = Weapon();

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, previous, 3), rules, false, Seq(0.9f));

        Assert.AreEqual(0, result.Items.Count);
        Assert.AreEqual(3, result.PityCounter);
        Assert.AreSame(previous, result.LastItem);
    }

    [Test]
    public void 드랍_확률을_통과하면_종류_희귀도_아이템_순으로_굴린다()
    {
        DropTableSO table = StandardTable(0.3f, 1, out WeaponItemSO weaponCommon, out _, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 3), rules, false, Seq(0.1f, 0f, 0f, 0f));

        Assert.AreEqual(1, result.Items.Count);
        Assert.AreSame(weaponCommon, result.Items[0]);
        Assert.AreEqual(4, result.PityCounter);
        Assert.AreSame(weaponCommon, result.LastItem);
    }

    [Test]
    public void forceDrop은_드랍_확률을_무시하고_하나를_확정으로_굴린다()
    {
        DropTableSO table = StandardTable(0f, 3, out _, out _, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0f, 0f));

        Assert.AreEqual(1, result.Items.Count);
    }

    [Test]
    public void 굴림_개수만큼_아이템이_나온다()
    {
        DropTableSO table = StandardTable(1f, 2, out _, out _, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, false, Seq());

        Assert.AreEqual(2, result.Items.Count);
    }

    [Test]
    public void 테이블이_없으면_아무것도_나오지_않는다()
    {
        DropRollResult result = DropRoller.Roll(null, Context(pity: 4), rules, true, Seq());

        Assert.AreEqual(0, result.Items.Count);
        Assert.AreEqual(4, result.PityCounter);
    }

    //종류 보정
    [Test]
    public void 격자의_무기가_2개_이하면_무기_가중치가_두_배가_된다()
    {
        DropTableSO table = StandardTable(1f, 1, out _, out _, out _, out _);

        DropRollResult boosted = DropRoller.Roll(table, Context(2, 0), rules, true, Seq(0.6f, 0f, 0f));
        DropRollResult normal = DropRoller.Roll(table, Context(3, 0), rules, true, Seq(0.6f, 0f, 0f));

        Assert.IsInstanceOf<WeaponItemSO>(boosted.Items[0]);
        Assert.IsInstanceOf<RelicItemSO>(normal.Items[0]);
    }

    [Test]
    public void 격자의_유물이_무기_수_이상이면_유물_가중치가_절반이_된다()
    {
        DropTableSO table = StandardTable(1f, 1, out _, out _, out _, out _);

        DropRollResult halved = DropRoller.Roll(table, Context(5, 5), rules, true, Seq(0.78f, 0f, 0f));
        DropRollResult normal = DropRoller.Roll(table, Context(5, 4), rules, true, Seq(0.78f, 0f, 0f));

        Assert.IsInstanceOf<SupportItemSO>(halved.Items[0]);
        Assert.IsInstanceOf<RelicItemSO>(normal.Items[0]);
    }

    //희귀도·천장
    [Test]
    public void 희귀도_가중치대로_희귀도를_고른다()
    {
        DropTableSO table = StandardTable(1f, 1, out _, out WeaponItemSO weaponRare, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 7), rules, true, Seq(0f, 0.95f, 0f));

        Assert.AreSame(weaponRare, result.Items[0]);
        Assert.AreEqual(0, result.PityCounter);
    }

    [Test]
    public void 희귀_이상이_연속으로_안_나오면_천장_카운터가_늘어난다()
    {
        DropTableSO table = StandardTable(1f, 1, out WeaponItemSO weaponCommon, out _, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 14), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(weaponCommon, result.Items[0]);
        Assert.AreEqual(15, result.PityCounter);
    }

    [Test]
    public void 천장_횟수에_도달하면_희귀_이상이_확정이고_카운터가_초기화된다()
    {
        DropTableSO table = StandardTable(1f, 1, out _, out WeaponItemSO weaponRare, out _, out _);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 15), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(weaponRare, result.Items[0]);
        Assert.GreaterOrEqual(result.Items[0].Rarity, RarityType.RARE);
        Assert.AreEqual(0, result.PityCounter);
    }

    [Test]
    public void 보스_테이블처럼_일반_가중치가_0이면_일반은_절대_나오지_않는다()
    {
        WeaponItemSO common = Weapon(RarityType.COMMON, "일반");
        WeaponItemSO uncommon = Weapon(RarityType.UNCOMMON, "고급");
        DropTableSO table = TestSoFactory.DropTable(1f, 1, new float[] { 1f, 0f, 0f }, new float[] { 0f, 50f, 38f, 12f }, common, uncommon);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(uncommon, result.Items[0]);
    }

    //연속 방지
    [Test]
    public void 직전에_나온_아이템은_가중치가_절반이_된다()
    {
        WeaponItemSO a = Weapon(RarityType.COMMON, "A");
        WeaponItemSO b = Weapon(RarityType.COMMON, "B");
        DropTableSO table = TestSoFactory.DropTable(1f, 1, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f, 0f }, a, b);

        DropRollResult afterA = DropRoller.Roll(table, Context(5, 0, a, 0), rules, true, Seq(0f, 0f, 0.4f));
        DropRollResult noPrevious = DropRoller.Roll(table, Context(5, 0, null, 0), rules, true, Seq(0f, 0f, 0.4f));

        Assert.AreSame(b, afterA.Items[0]);
        Assert.AreSame(a, noPrevious.Items[0]);
    }

    [Test]
    public void 한_번에_여러_개_굴리면_방금_나온_아이템도_연속_방지를_받는다()
    {
        WeaponItemSO a = Weapon(RarityType.COMMON, "A");
        WeaponItemSO b = Weapon(RarityType.COMMON, "B");
        DropTableSO table = TestSoFactory.DropTable(1f, 2, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f, 0f }, a, b);

        //난수 순서: 드랍 확률, [종류, 희귀도, 아이템] × 2. 첫 굴림은 A, 둘째 굴림은 직전이 A라 [0.5, 1] 가중치에서 난수 0.4 → B
        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 0), rules, false, Seq(0f, 0f, 0f, 0f, 0f, 0f, 0.4f));

        Assert.AreEqual(2, result.Items.Count);
        Assert.AreSame(a, result.Items[0]);
        Assert.AreSame(b, result.Items[1]);
        Assert.AreSame(b, result.LastItem);
    }

    //풀 대체
    [Test]
    public void 고른_희귀도에_아이템이_없으면_같은_종류의_다른_희귀도에서_고른다()
    {
        WeaponItemSO weaponCommon = Weapon(RarityType.COMMON);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, new float[] { 1f, 0f, 0f }, new float[] { 0f, 0f, 1f, 0f }, weaponCommon);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq());

        Assert.AreSame(weaponCommon, result.Items[0]);
    }

    [Test]
    public void 고른_종류에_아이템이_없으면_풀_전체에서_고른다()
    {
        RelicItemSO relic = Relic();
        DropTableSO table = TestSoFactory.DropTable(1f, 1, new float[] { 1f, 0f, 0f }, rarityWeights, relic);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq());

        Assert.AreSame(relic, result.Items[0]);
    }

    [Test]
    public void 풀이_비어_있으면_오류를_남기고_아무것도_나오지_않는다()
    {
        DropTableSO table = TestSoFactory.DropTable(1f, 1, categoryWeights, rarityWeights);

        LogAssert.Expect(LogType.Error, new Regex("드랍 풀이 비어"));
        DropRollResult result = DropRoller.Roll(table, Context(pity: 2), rules, true, Seq());

        Assert.AreEqual(0, result.Items.Count);
        Assert.AreEqual(2, result.PityCounter);
    }

    [Test]
    public void GetCategory는_아이템_종류를_돌려준다()
    {
        Assert.AreEqual(ItemCategoryType.WEAPON, DropRoller.GetCategory(Weapon()));
        Assert.AreEqual(ItemCategoryType.RELIC, DropRoller.GetCategory(Relic()));
        Assert.AreEqual(ItemCategoryType.SUPPORT, DropRoller.GetCategory(Support()));
    }
}
