using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

//F11·F16 DropRoller 검증. 난수 시퀀스를 주입해 드랍 확률(연속 미드랍 상승 포함), 확정 드랍, 굴림 개수, 종류 보정, 등급 굴림·천장, 연속 방지, 풀 대체, 빈 풀, 드랍 세대를 결정적으로 확인한다.
//난수 순서(굴림 1회): [드랍 확률(forceDrop이 아닐 때 한 번)] → 종류 → 아이템 → 등급(추가 수치가 있는 아이템만)
public class DropRollerTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly float[] categoryWeights = { 45f, 35f, 20f };
    private static readonly float[] rarityWeights = { 70f, 25f, 5f };
    private static readonly float[] weaponOnly = { 1f, 0f, 0f };
    private static readonly DropRules rules = new(15, 2, 2f, 0.5f, 0.5f);

    //주어진 값을 차례로 돌려주고, 다 쓰면 0을 돌려주는 난수 공급원
    private static Func<float> Seq(params float[] values)
    {
        int index = 0;
        return () => index < values.Length ? values[index++] : 0f;
    }

    //등급 추가 수치 줄이 있는 무기(등급을 굴린다)
    private static WeaponItemSO LinedWeapon(string name = "무기")
    {
        return TestSoFactory.WithRarityLines(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name),
            (StatType.ATTACK, 15f), (StatType.CRIT_CHANCE, 15f));
    }

    //추가 수치 줄이 없는 무기(등급을 굴리지 않고 일반)
    private static WeaponItemSO PlainWeapon(string name = "무기")
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name);
    }

    private static RelicItemSO Relic()
    {
        return TestSoFactory.Relic(cell1);
    }

    private static SupportItemSO Support()
    {
        return TestSoFactory.Support(cell1, SupportAreaType.GLOBAL);
    }

    private static DropContext Context(int weapons = 5, int relics = 0, ItemDataSO previous = null, int pity = 0,
        GenerationSO generation = null)
    {
        return new DropContext(weapons, relics, previous, pity, generation);
    }

    //무기(추가 줄 있음)·유물·지원이 한 개씩 있는 풀
    private static DropTableSO StandardTable(float chance, int rolls, out WeaponItemSO weapon)
    {
        weapon = LinedWeapon();
        return TestSoFactory.DropTable(chance, rolls, categoryWeights, rarityWeights, weapon, Relic(), Support());
    }

    //드랍 여부
    [Test]
    public void 드랍_확률에서_탈락하면_아무것도_나오지_않고_상태가_그대로다()
    {
        DropTableSO table = StandardTable(0.3f, 1, out _);
        ItemDataSO previous = PlainWeapon();

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, previous, 3), rules, false, Seq(0.9f));

        Assert.AreEqual(0, result.Items.Count);
        Assert.AreEqual(3, result.PityCounter);
        Assert.AreSame(previous, result.LastItem);
    }

    [Test]
    public void 드랍_확률을_통과하면_종류_아이템_등급_순으로_굴린다()
    {
        DropTableSO table = StandardTable(0.3f, 1, out WeaponItemSO weapon);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 3), rules, false, Seq(0.1f, 0f, 0f, 0f));

        Assert.AreEqual(1, result.Items.Count);
        Assert.AreSame(weapon, result.Items[0].Data);
        Assert.AreEqual(RarityType.COMMON, result.Items[0].Rarity);
        Assert.AreEqual(4, result.PityCounter);
        Assert.AreSame(weapon, result.LastItem);
    }

    [Test]
    public void forceDrop은_드랍_확률을_무시하고_하나를_확정으로_굴린다()
    {
        DropTableSO table = StandardTable(0f, 3, out _);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0f, 0f));

        Assert.AreEqual(1, result.Items.Count);
    }

    [Test]
    public void 굴림_개수만큼_아이템이_나온다()
    {
        DropTableSO table = StandardTable(1f, 2, out _);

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
        DropTableSO table = StandardTable(1f, 1, out _);

        DropRollResult boosted = DropRoller.Roll(table, Context(2, 0), rules, true, Seq(0.6f, 0f, 0f));
        DropRollResult normal = DropRoller.Roll(table, Context(3, 0), rules, true, Seq(0.6f, 0f, 0f));

        Assert.IsInstanceOf<WeaponItemSO>(boosted.Items[0].Data);
        Assert.IsInstanceOf<RelicItemSO>(normal.Items[0].Data);
    }

    [Test]
    public void 격자의_유물이_무기_수_이상이면_유물_가중치가_절반이_된다()
    {
        DropTableSO table = StandardTable(1f, 1, out _);

        DropRollResult halved = DropRoller.Roll(table, Context(5, 5), rules, true, Seq(0.78f, 0f));
        DropRollResult normal = DropRoller.Roll(table, Context(5, 4), rules, true, Seq(0.78f, 0f));

        Assert.IsInstanceOf<SupportItemSO>(halved.Items[0].Data);
        Assert.IsInstanceOf<RelicItemSO>(normal.Items[0].Data);
    }

    //등급·천장
    [Test]
    public void 등급_가중치대로_등급을_고르고_희귀_이상이면_천장이_초기화된다()
    {
        WeaponItemSO weapon = LinedWeapon();
        DropTableSO table = TestSoFactory.DropTable(1f, 1, weaponOnly, rarityWeights, weapon);

        DropRollResult rare = DropRoller.Roll(table, Context(pity: 7), rules, true, Seq(0f, 0f, 0.8f));
        DropRollResult epic = DropRoller.Roll(table, Context(pity: 7), rules, true, Seq(0f, 0f, 0.96f));

        Assert.AreEqual(RarityType.RARE, rare.Items[0].Rarity);
        Assert.AreEqual(0, rare.PityCounter);
        Assert.AreEqual(RarityType.EPIC, epic.Items[0].Rarity);
        Assert.AreEqual(0, epic.PityCounter);
    }

    [Test]
    public void 희귀_이상이_연속으로_안_나오면_천장_카운터가_늘어난다()
    {
        DropTableSO table = StandardTable(1f, 1, out WeaponItemSO weapon);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 14), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(weapon, result.Items[0].Data);
        Assert.AreEqual(RarityType.COMMON, result.Items[0].Rarity);
        Assert.AreEqual(15, result.PityCounter);
    }

    [Test]
    public void 천장_횟수에_도달하면_희귀_이상이_확정이고_카운터가_초기화된다()
    {
        DropTableSO table = StandardTable(1f, 1, out _);

        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 15), rules, true, Seq(0f, 0f, 0f));

        Assert.GreaterOrEqual(result.Items[0].Rarity, RarityType.RARE);
        Assert.AreEqual(0, result.PityCounter);
    }

    [Test]
    public void 일반_가중치가_0이면_일반은_나오지_않는다()
    {
        WeaponItemSO weapon = LinedWeapon();
        DropTableSO table = TestSoFactory.DropTable(1f, 1, weaponOnly, new float[] { 0f, 50f, 50f }, weapon);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0f, 0f));

        Assert.AreEqual(RarityType.RARE, result.Items[0].Rarity);
    }

    [Test]
    public void 추가_수치가_없는_아이템은_등급을_굴리지_않고_일반이다()
    {
        WeaponItemSO plain = PlainWeapon();
        DropTableSO table = TestSoFactory.DropTable(1f, 1, weaponOnly, new float[] { 0f, 0f, 1f }, plain);

        DropRollResult result = DropRoller.Roll(table, Context(pity: 15), rules, true, Seq(0f, 0f, 0.99f));

        Assert.AreEqual(RarityType.COMMON, result.Items[0].Rarity);
        Assert.AreEqual(16, result.PityCounter);
    }

    private static readonly float[] relicOnly = { 0f, 1f, 0f };

    private static RelicItemSO RelicOf(RarityType rarity)
    {
        return TestSoFactory.WithRules(TestSoFactory.Relic(cell1), rarity);
    }

    [Test]
    public void 유물은_SO에_고정된_등급으로_나오고_천장도_그_등급으로_센다()
    {
        RelicItemSO relic = RelicOf(RarityType.EPIC);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, relic);

        //난수 순서: 종류, 등급, 아이템. 일반을 굴렸지만 풀에 일반 유물이 없어 에픽 유물로 대체되고, 천장은 실제로 나온 에픽으로 센다
        DropRollResult result = DropRoller.Roll(table, Context(pity: 3), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(relic, result.Items[0].Data);
        Assert.AreEqual(RarityType.EPIC, result.Items[0].Rarity);
        Assert.AreEqual(0, result.PityCounter);
    }

    [Test]
    public void 유물은_굴린_등급과_같은_등급의_유물만_나온다()
    {
        RelicItemSO common = RelicOf(RarityType.COMMON);
        RelicItemSO rare = RelicOf(RarityType.RARE);
        RelicItemSO epic = RelicOf(RarityType.EPIC);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, common, rare, epic);

        DropRollResult commonResult = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0f, 0.99f));
        DropRollResult rareResult = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0.8f, 0f));
        DropRollResult epicResult = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0.96f, 0f));

        Assert.AreSame(common, commonResult.Items[0].Data);
        Assert.AreSame(rare, rareResult.Items[0].Data);
        Assert.AreSame(epic, epicResult.Items[0].Data);
    }

    [Test]
    public void 굴린_등급의_유물이_풀에_없으면_다른_등급_유물로_대체된다()
    {
        RelicItemSO common = RelicOf(RarityType.COMMON);
        RelicItemSO rare = RelicOf(RarityType.RARE);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, common, rare);

        //에픽을 굴렸지만 에픽 유물이 없다. 유물 전체에서 고르며 난수 0.99는 마지막 항목(희귀)
        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq(0f, 0.96f, 0.99f));

        Assert.AreSame(rare, result.Items[0].Data);
        Assert.AreEqual(RarityType.RARE, result.Items[0].Rarity);
    }

    [Test]
    public void 천장이_켜져_있으면_유물도_희귀_이상이고_카운터가_초기화된다()
    {
        RelicItemSO common = RelicOf(RarityType.COMMON);
        RelicItemSO rare = RelicOf(RarityType.RARE);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, common, rare);

        DropRollResult result = DropRoller.Roll(table, Context(pity: 15), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(rare, result.Items[0].Data);
        Assert.GreaterOrEqual(result.Items[0].Rarity, RarityType.RARE);
        Assert.AreEqual(0, result.PityCounter);
    }

    [Test]
    public void 천장이_켜져_있어도_희귀_이상_유물이_없어_일반_유물이_나오면_카운터는_계속_오른다()
    {
        RelicItemSO common = RelicOf(RarityType.COMMON);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, common);

        DropRollResult result = DropRoller.Roll(table, Context(pity: 15), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(common, result.Items[0].Data);
        Assert.AreEqual(16, result.PityCounter);
    }

    [Test]
    public void 희귀_유물이_나오면_천장_카운터가_0이_되고_일반_유물이면_1_늘어난다()
    {
        RelicItemSO common = RelicOf(RarityType.COMMON);
        RelicItemSO rare = RelicOf(RarityType.RARE);
        DropTableSO table = TestSoFactory.DropTable(1f, 1, relicOnly, rarityWeights, common, rare);

        DropRollResult rareResult = DropRoller.Roll(table, Context(pity: 7), rules, true, Seq(0f, 0.8f, 0f));
        DropRollResult commonResult = DropRoller.Roll(table, Context(pity: 7), rules, true, Seq(0f, 0f, 0f));

        Assert.AreSame(rare, rareResult.Items[0].Data);
        Assert.AreEqual(0, rareResult.PityCounter);
        Assert.AreSame(common, commonResult.Items[0].Data);
        Assert.AreEqual(8, commonResult.PityCounter);
    }

    //드랍 세대
    [Test]
    public void 드랍_세대는_무기에만_붙는다()
    {
        GenerationSO generation = TestSoFactory.Generation(1, 1, 10, 100f, 2.11f, 1f);
        WeaponItemSO weapon = LinedWeapon();
        RelicItemSO relic = Relic();
        DropTableSO weaponTable = TestSoFactory.DropTable(1f, 1, weaponOnly, rarityWeights, weapon);
        DropTableSO relicTable = TestSoFactory.DropTable(1f, 1, new float[] { 0f, 1f, 0f }, rarityWeights, relic);

        DropRollResult weaponResult = DropRoller.Roll(weaponTable, Context(generation: generation), rules, true, Seq());
        DropRollResult relicResult = DropRoller.Roll(relicTable, Context(generation: generation), rules, true, Seq());

        Assert.AreSame(generation, weaponResult.Items[0].Generation);
        Assert.IsNull(relicResult.Items[0].Generation);
    }

    //연속 방지
    [Test]
    public void 직전에_나온_아이템은_가중치가_절반이_된다()
    {
        WeaponItemSO a = PlainWeapon("A");
        WeaponItemSO b = PlainWeapon("B");
        DropTableSO table = TestSoFactory.DropTable(1f, 1, weaponOnly, rarityWeights, a, b);

        DropRollResult afterA = DropRoller.Roll(table, Context(5, 0, a, 0), rules, true, Seq(0f, 0.4f));
        DropRollResult noPrevious = DropRoller.Roll(table, Context(5, 0, null, 0), rules, true, Seq(0f, 0.4f));

        Assert.AreSame(b, afterA.Items[0].Data);
        Assert.AreSame(a, noPrevious.Items[0].Data);
    }

    [Test]
    public void 한_번에_여러_개_굴리면_방금_나온_아이템도_연속_방지를_받는다()
    {
        WeaponItemSO a = PlainWeapon("A");
        WeaponItemSO b = PlainWeapon("B");
        DropTableSO table = TestSoFactory.DropTable(1f, 2, weaponOnly, rarityWeights, a, b);

        //난수 순서: 드랍 확률, [종류, 아이템] × 2. 첫 굴림은 A, 둘째 굴림은 직전이 A라 [0.5, 1] 가중치에서 난수 0.4 → B
        DropRollResult result = DropRoller.Roll(table, Context(5, 0, null, 0), rules, false, Seq(0f, 0f, 0f, 0f, 0.4f));

        Assert.AreEqual(2, result.Items.Count);
        Assert.AreSame(a, result.Items[0].Data);
        Assert.AreSame(b, result.Items[1].Data);
        Assert.AreSame(b, result.LastItem);
    }

    //풀 대체
    [Test]
    public void 고른_종류에_아이템이_없으면_풀_전체에서_고른다()
    {
        RelicItemSO relic = Relic();
        DropTableSO table = TestSoFactory.DropTable(1f, 1, weaponOnly, rarityWeights, relic);

        DropRollResult result = DropRoller.Roll(table, Context(), rules, true, Seq());

        Assert.AreSame(relic, result.Items[0].Data);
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

    //연속 미드랍 확률 상승
    [Test]
    public void 드랍_확률은_연속_미드랍마다_증가분만큼_오르고_1을_넘지_않는다()
    {
        DropTableSO first = TestSoFactory.DropTable(0.5f, 0.25f, 1, categoryWeights, rarityWeights, PlainWeapon());
        DropTableSO second = TestSoFactory.DropTable(0.2f, 0.2f, 1, categoryWeights, rarityWeights, PlainWeapon());

        Assert.AreEqual(0.5f, DropRoller.GetDropChance(first, 0), 0.0001f);
        Assert.AreEqual(0.75f, DropRoller.GetDropChance(first, 1), 0.0001f);
        Assert.AreEqual(1f, DropRoller.GetDropChance(first, 2), 0.0001f);
        Assert.AreEqual(1f, DropRoller.GetDropChance(first, 5), 0.0001f);
        Assert.AreEqual(0.6f, DropRoller.GetDropChance(second, 2), 0.0001f);
        Assert.AreEqual(1f, DropRoller.GetDropChance(second, 4), 0.0001f);
        Assert.AreEqual(0f, DropRoller.GetDropChance(null, 3), 0.0001f);
    }

    [Test]
    public void 연속_미드랍_횟수만큼_오른_확률로_드랍_여부를_굴린다()
    {
        DropTableSO table = TestSoFactory.DropTable(0.5f, 0.25f, 1, weaponOnly, rarityWeights, PlainWeapon());
        DropContext missedOnce = new(5, 0, null, 0, null, 1);

        DropRollResult miss = DropRoller.Roll(table, Context(), rules, false, Seq(0.6f));
        DropRollResult hit = DropRoller.Roll(table, missedOnce, rules, false, Seq(0.6f));

        Assert.AreEqual(0, miss.Items.Count);
        Assert.AreEqual(1, hit.Items.Count);
    }

    //스테이지 드랍 확률 보너스
    [Test]
    public void 보너스가_0이면_드랍_확률이_기존과_같다()
    {
        DropTableSO table = TestSoFactory.DropTable(0.25f, 0.25f, 1, categoryWeights, rarityWeights, PlainWeapon());

        Assert.AreEqual(0.25f, DropRoller.GetDropChance(table, 0, 0f), 0.0001f);
        Assert.AreEqual(DropRoller.GetDropChance(table, 1), DropRoller.GetDropChance(table, 1, 0f), 0.0001f);
    }

    [Test]
    public void 보너스는_기본_확률에_더해지고_미드랍_증가분과_함께_적용된다()
    {
        DropTableSO table = TestSoFactory.DropTable(0.25f, 0.1f, 1, categoryWeights, rarityWeights, PlainWeapon());

        Assert.AreEqual(0.30f, DropRoller.GetDropChance(table, 0, 0.05f), 0.0001f);
        Assert.AreEqual(0.40f, DropRoller.GetDropChance(table, 1, 0.05f), 0.0001f);
    }

    [Test]
    public void 보너스를_더한_확률은_1을_넘지_않는다()
    {
        DropTableSO table = TestSoFactory.DropTable(0.8f, 0.1f, 1, categoryWeights, rarityWeights, PlainWeapon());

        Assert.AreEqual(1f, DropRoller.GetDropChance(table, 0, 0.5f), 0.0001f);
        Assert.AreEqual(1f, DropRoller.GetDropChance(table, 3, 0.5f), 0.0001f);
    }

    [Test]
    public void Roll은_컨텍스트의_확률_보너스를_반영한다()
    {
        DropTableSO table = TestSoFactory.DropTable(0f, 1, weaponOnly, rarityWeights, PlainWeapon());
        DropContext withBonus = new(5, 0, null, 0, null, 0, 1f);

        DropRollResult hit = DropRoller.Roll(table, withBonus, rules, false, Seq(0.5f));
        DropRollResult miss = DropRoller.Roll(table, Context(), rules, false, Seq(0.5f));

        Assert.AreEqual(1, hit.Items.Count);
        Assert.AreEqual(0, miss.Items.Count);
    }

    [Test]
    public void GetCategory는_아이템_종류를_돌려준다()
    {
        Assert.AreEqual(ItemCategoryType.WEAPON, DropRoller.GetCategory(PlainWeapon()));
        Assert.AreEqual(ItemCategoryType.RELIC, DropRoller.GetCategory(Relic()));
        Assert.AreEqual(ItemCategoryType.SUPPORT, DropRoller.GetCategory(Support()));
    }
}
