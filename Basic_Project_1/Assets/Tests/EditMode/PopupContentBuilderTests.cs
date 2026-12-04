using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

//F12 PopupContentBuilder 검증. 무기·유물·지원·대기 아이템의 줄(머리·세대·추가 수치·직업·스탯·방향·효과 출처·부대원·설명), 부호별 줄 종류, 숫자가 SynergyResolver 결과와 같은지를 확인한다.
public class PopupContentBuilderTests
{
    private const int maxUnits = 4;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private GridModel grid;
    private WeaponItemSO bow;
    private RelicItemSO relic;
    private SupportItemSO banner;

    [SetUp]
    public void SetUp()
    {
        grid = new GridModel(8, 8);
        AttackModeSO mode = TestSoFactory.AttackMode("관통 화살");
        UnitClassSO archer = TestSoFactory.UnitClass(attack: 12f, maxHP: 80f, defense: 5f, attackSpeed: 1.2f, attackRange: 6f, className: "궁수");
        bow = TestSoFactory.Weapon(square2, archer, mode, mode, displayName: "활");
        relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        SetName(relic, "양육");
        SetName(banner, "기수");
        SetDescription(bow, "궁수를 만드는 무기");
    }

    private static void SetName(ItemDataSO item, string name)
    {
        UnityEditor.SerializedObject obj = new(item);
        obj.FindProperty("<DisplayName>k__BackingField").stringValue = name;
        obj.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetDescription(ItemDataSO item, string text)
    {
        UnityEditor.SerializedObject obj = new(item);
        obj.FindProperty("<Description>k__BackingField").stringValue = text;
        obj.ApplyModifiedPropertiesWithoutUndo();
    }

    private PlacedItem Put(int id, ItemDataSO data, int x, int y)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), 0, data);
        Assert.IsTrue(grid.Place(item));
        return item;
    }

    private LayoutSnapshot Snapshot(IReadOnlyList<StatBuff> buffs = null, int bingoCount = 0)
    {
        List<BingoLine> lines = new();
        for (int i = 0; i < bingoCount; i++) lines.Add(new BingoLine(BingoLineType.ROW, i, new List<Vector2Int>()));
        BingoResult bingo = new(lines, buffs ?? new List<StatBuff>());
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits, bingo.Buffs), bingo);
    }

    private static string AllText(PopupContent content)
    {
        return string.Join("\n", content.Lines.Select(line => line.Text));
    }

    private static bool Has(PopupContent content, PopupLineType type, string contains)
    {
        return content.Lines.Any(line => line.Type == type && line.Text.Contains(contains));
    }

    //무기
    [Test]
    public void 무기_팝업은_머리_직업_스탯_방향_설명을_담는다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.AreEqual(PopupLineType.HEAD, content.Lines[0].Type);
        Assert.AreEqual("활 · 일반 · 무기", content.Lines[0].Text);
        StringAssert.Contains("직업: 궁수", AllText(content));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "공격력 12(12)"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "공격 속도 1.2(1.2)"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "치명타 피해 100%(100%)"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "사거리 6"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "세로 - 관통 화살"));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "가로 - 관통 화살"));
        Assert.IsTrue(Has(content, PopupLineType.DESCRIPTION, "궁수를 만드는 무기"));
        Assert.AreEqual(RarityType.COMMON, content.Rarity);
    }

    [Test]
    public void 효과가_없으면_적용_중인_효과_없음과_부대원_1명이다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "적용 중인 효과 없음"));
        Assert.IsTrue(Has(content, PopupLineType.RESULT, "부대원 1명 활성화"));
    }

    [Test]
    public void 유물_표식_효과는_출처와_개수를_붙이고_초록이다()
    {
        Put(1, bow, 3, 3);
        Put(2, relic, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.IsTrue(Has(content, PopupLineType.POSITIVE, "인원 +2 · 유물 '양육' 표식 ×2"));
        Assert.IsTrue(Has(content, PopupLineType.RESULT, "부대원 3명 활성화"));
    }

    [Test]
    public void 음수_표식_효과는_빨강이다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        SetName(minus, "저주");
        Put(1, bow, 3, 3);
        Put(2, minus, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.IsTrue(Has(content, PopupLineType.NEGATIVE, "인원 -1 · 유물 '저주' 표식 ×1"));
    }

    [Test]
    public void 지원_버프는_출처와_범위를_붙이고_스탯은_최종과_기본을_함께_보여_준다()
    {
        Put(1, bow, 3, 3);
        Put(2, banner, 5, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.IsTrue(Has(content, PopupLineType.POSITIVE, "공격력 +15% · '기수' 인접"));
        Assert.IsTrue(Has(content, PopupLineType.POSITIVE, "공격력 13.8(12)"));
    }

    [Test]
    public void 빙고_버프는_빙고_줄_수를_출처로_붙인다()
    {
        Put(1, bow, 3, 3);
        List<StatBuff> buffs = new() { new StatBuff(StatType.ATTACK, 10f) };

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(buffs, 2), 1);

        Assert.IsTrue(Has(content, PopupLineType.POSITIVE, "공격력 +10% · 빙고 2줄"));
    }

    [Test]
    public void 최종_스탯_숫자는_SynergyResolver_결과와_같다()
    {
        Put(1, bow, 3, 3);
        Put(2, banner, 5, 3);
        LayoutSnapshot snapshot = Snapshot();
        WeaponSynergy synergy = snapshot.Synergy.Get(1);

        PopupContent content = PopupContentBuilder.ForPlaced(snapshot, 1);

        string expected = synergy.FinalStats.Attack.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
        StringAssert.Contains($"공격력 {expected}", AllText(content));
    }

    //유물
    [Test]
    public void 유물_팝업은_표식_개수와_닿은_무기를_보여_준다()
    {
        Put(1, bow, 3, 3);
        Put(2, relic, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 2);

        Assert.AreEqual("양육 · 일반 · 유물", content.Lines[0].Text);
        StringAssert.Contains("표식 2개 (+2 / −0)", AllText(content));
        Assert.AreEqual(2, content.Lines.Count(line => line.Type == PopupLineType.POSITIVE && line.Text.Contains("→ 활 인원 +1")));
    }

    [Test]
    public void 유물_표식이_빈칸에_떨어지면_회색_효과_없음이다()
    {
        Put(2, relic, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 2);

        Assert.AreEqual(2, content.Lines.Count(line => line.Type == PopupLineType.NEUTRAL && line.Text.Contains("효과 없음")));
    }

    //지원
    [Test]
    public void 지원_팝업은_범위와_버프_그리고_버프를_받는_무기_목록을_보여_준다()
    {
        Put(1, bow, 3, 3);
        Put(2, banner, 5, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 2);

        Assert.AreEqual("기수 · 일반 · 지원", content.Lines[0].Text);
        StringAssert.Contains("범위: 인접 · 공격력 +15%", AllText(content));
        Assert.IsTrue(Has(content, PopupLineType.POSITIVE, "→ 활 버프 적용"));
    }

    [Test]
    public void 버프를_받는_무기가_없으면_회색_문구가_나온다()
    {
        Put(2, banner, 5, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 2);

        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "버프를 받는 무기 없음"));
    }

    //대기·오류
    [Test]
    public void 대기_슬롯_무기는_직업과_기본_스탯_그리고_대기_문구를_보여_준다()
    {
        PopupContent content = PopupContentBuilder.ForTray(new ItemInstance(1, bow));

        Assert.AreEqual("활 · 일반 · 무기", content.Lines[0].Text);
        StringAssert.Contains("직업: 궁수", AllText(content));
        StringAssert.Contains("공격력 12", AllText(content));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "세로 - 관통 화살"));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "가로 - 관통 화살"));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "대기 중"));
        Assert.IsFalse(AllText(content).Contains("부대원"));
    }

    //세대·등급
    [Test]
    public void 세대가_있으면_레벨과_세대_최대_레벨_무기_공격력을_보여_준다()
    {
        GenerationSO gen2 = TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f);

        PopupContent content = PopupContentBuilder.ForTray(new ItemInstance(1, bow, gen2, RarityType.COMMON, 20));

        Assert.AreEqual("활 Lv.20 · 일반 · 무기", content.Lines[0].Text);
        Assert.IsTrue(Has(content, PopupLineType.INFO, "2세대 - 무기 · 최대 레벨 30"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "무기 공격력 265"));
    }

    [Test]
    public void 등급으로_열린_추가_수치만_보이고_잠긴_줄은_숨긴다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        TestSoFactory.WithRarityLines(bow, (StatType.CRIT_CHANCE, 15f), (StatType.CRIT_DAMAGE, 50f));

        PopupContent rare = PopupContentBuilder.ForTray(new ItemInstance(1, bow, null, RarityType.RARE), table);
        PopupContent epic = PopupContentBuilder.ForTray(new ItemInstance(2, bow, null, RarityType.EPIC), table);

        Assert.IsTrue(Has(rare, PopupLineType.POSITIVE, "치명타 확률 +15%"));
        Assert.IsFalse(Has(rare, PopupLineType.POSITIVE, "치명타 피해 +50%"));
        Assert.IsTrue(Has(epic, PopupLineType.POSITIVE, "치명타 피해 +50%"));
        Assert.AreEqual("활 · 희귀 · 무기", rare.Lines[0].Text);
        Assert.AreEqual(Color.blue, rare.HeadColor);
        Assert.AreEqual(Color.red, epic.HeadColor);
    }

    [Test]
    public void 대기_슬롯_유물과_지원도_만들어진다()
    {
        Assert.IsNotNull(PopupContentBuilder.ForTray(new ItemInstance(1, relic)));
        Assert.IsNotNull(PopupContentBuilder.ForTray(new ItemInstance(2, banner)));
        StringAssert.Contains("표식 2개", AllText(PopupContentBuilder.ForTray(new ItemInstance(1, relic))));
        StringAssert.Contains("범위: 인접", AllText(PopupContentBuilder.ForTray(new ItemInstance(2, banner))));
    }

    [Test]
    public void 격자에_없는_ID거나_null이면_null이다()
    {
        Put(1, bow, 3, 3);

        Assert.IsNull(PopupContentBuilder.ForPlaced(Snapshot(), 99));
        Assert.IsNull(PopupContentBuilder.ForTray(null));
    }

    [Test]
    public void 등급_이름과_스탯_이름을_돌려준다()
    {
        Assert.AreEqual("일반", RarityLookup.GetName(RarityType.COMMON));
        Assert.AreEqual("희귀", RarityLookup.GetName(RarityType.RARE));
        Assert.AreEqual("에픽", RarityLookup.GetName(RarityType.EPIC));
        Assert.AreEqual("공격 속도", PopupContentBuilder.GetStatName(StatType.ATTACK_SPEED));
        Assert.AreEqual("치명타 확률", PopupContentBuilder.GetStatName(StatType.CRIT_CHANCE));
        Assert.AreEqual("치명타 피해", PopupContentBuilder.GetStatName(StatType.CRIT_DAMAGE));
    }
}
