using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

//F12 PopupContentBuilder 검증. 기획 이미지 레이아웃(제목·부제·무기 공격력·추가 수치·스탯·방향·부대원·설명)의 줄 순서와 모양, 값 색, 버프 출처를 숨기고 수치로만 보이는지, 유물·지원·대기 아이템 줄, 숫자가 SynergyResolver 결과와 같은지를 확인한다.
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
        AttackModeSO vertical = TestSoFactory.AttackMode("관통 화살");
        AttackModeSO horizontal = TestSoFactory.AttackMode("단일 저격");
        UnitClassSO archer = TestSoFactory.UnitClass(attack: 12f, maxHP: 80f, defense: 5f, attackSpeed: 1.2f, attackRange: 6f, className: "궁수");
        bow = TestSoFactory.Weapon(square2, archer, vertical, horizontal, displayName: "활");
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
        return string.Join("\n", content.Lines.Select(line => line.PlainText));
    }

    private static bool Has(PopupContent content, PopupLineType type, string contains)
    {
        return content.Lines.Any(line => line.Type == type && line.PlainText.Contains(contains));
    }

    private static PopupLine Find(PopupContent content, PopupLineStyle style, string text)
    {
        PopupLine[] found = content.Lines.Where(line => line.Style == style && line.Text == text).ToArray();
        Assert.AreEqual(1, found.Length, $"{style} '{text}' 줄 없음\n{AllText(content)}");
        return found[0];
    }

    private static int IndexOf(PopupContent content, string startsWith)
    {
        for (int i = 0; i < content.Lines.Count; i++)
        {
            if (content.Lines[i].PlainText.StartsWith(startsWith)) return i;
        }
        Assert.Fail($"'{startsWith}' 줄 없음\n{AllText(content)}");
        return -1;
    }

    //무기
    [Test]
    public void 무기_제목은_이름과_등급을_좌우에_두고_부제는_종류다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        PopupLine title = content.Lines[0];
        Assert.AreEqual(PopupLineStyle.TITLE, title.Style);
        Assert.AreEqual(PopupLineType.HEAD, title.Type);
        Assert.AreEqual("활", title.Text);
        Assert.AreEqual("일반", title.Value);
        Assert.AreEqual(PopupLineType.HEAD, title.ValueType);
        Assert.AreEqual(PopupLineStyle.SUBTITLE, content.Lines[1].Style);
        Assert.AreEqual("무기", content.Lines[1].Text);
        Assert.AreEqual(RarityType.COMMON, content.Rarity);
    }

    [Test]
    public void 세대가_있으면_제목에_레벨_부제에_세대와_최대_레벨_큰_글씨로_무기_공격력이_나온다()
    {
        GenerationSO gen2 = TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f);

        PopupContent content = PopupContentBuilder.ForTray(new ItemInstance(1, bow, gen2, RarityType.COMMON, 20));

        Assert.AreEqual("활 Lv.20", content.Lines[0].Text);
        Assert.AreEqual("2세대 - 무기", content.Lines[1].Text);
        Assert.AreEqual("최대 레벨 - 30Lv", content.Lines[1].Value);
        Find(content, PopupLineStyle.BIG_LABEL, "무기 공격력");
        Find(content, PopupLineStyle.BIG_VALUE, "265");
    }

    [Test]
    public void 강화된_무기는_제목에_강화_단계가_붙고_무기_공격력에_강화가_반영된다()
    {
        GenerationSO gen2 = TestSoFactory.WithEnhance(TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f), new int[0], 3.3f);
        ItemInstance item = new(1, bow, gen2, RarityType.COMMON, 20);
        item.SetEnhanceLevel(3);

        PopupContent content = PopupContentBuilder.ForTray(item);

        Assert.AreEqual("활 +3 Lv.20", content.Lines[0].Text);
        Find(content, PopupLineStyle.BIG_VALUE, "291");
    }

    [Test]
    public void 스탯은_이름과_값_열로_나오고_배치_중이면_기본값을_괄호로_붙인다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Find(content, PopupLineStyle.SECTION, "스탯");
        PopupLine attack = Find(content, PopupLineStyle.STAT, "공격력");
        Assert.AreEqual("12", attack.Value);
        Assert.AreEqual("(12)", attack.Suffix);
        Assert.AreEqual(PopupLineType.INFO, attack.ValueType);
        Assert.AreEqual("1.2", Find(content, PopupLineStyle.STAT, "공격 속도").Value);
        Assert.AreEqual("0", Find(content, PopupLineStyle.STAT, "치명타 확률").Value);
        Assert.AreEqual("100", Find(content, PopupLineStyle.STAT, "치명타 피해").Value);
        Assert.AreEqual("6", Find(content, PopupLineStyle.STAT, "사거리").Value);
        Assert.IsNull(Find(content, PopupLineStyle.STAT, "사거리").Suffix);
    }

    [Test]
    public void 버프를_받으면_출처_없이_스탯_값만_초록으로_오른다()
    {
        Put(1, bow, 3, 3);
        Put(2, banner, 5, 3);
        Put(3, relic, 2, 3);
        List<StatBuff> buffs = new() { new StatBuff(StatType.ATTACK, 10f) };

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(buffs, 2), 1);

        PopupLine attack = Find(content, PopupLineStyle.STAT, "공격력");
        Assert.AreEqual("15", attack.Value);
        Assert.AreEqual("(12)", attack.Suffix);
        Assert.AreEqual(PopupLineType.POSITIVE, attack.ValueType);
        string text = AllText(content);
        StringAssert.DoesNotContain("기수", text);
        StringAssert.DoesNotContain("양육", text);
        StringAssert.DoesNotContain("빙고", text);
        StringAssert.DoesNotContain("효과 없음", text);
    }

    [Test]
    public void 직업_줄은_없다()
    {
        Put(1, bow, 3, 3);

        StringAssert.DoesNotContain("직업", AllText(PopupContentBuilder.ForPlaced(Snapshot(), 1)));
    }

    [Test]
    public void 방향은_가로_세로_순이고_배치_중이면_현재_방향만_활성이다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        Assert.Less(IndexOf(content, "가로 - 단일 저격"), IndexOf(content, "세로 - 관통 화살"));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "가로 - 단일 저격"));
        Assert.IsTrue(Has(content, PopupLineType.INFO, "세로 - 관통 화살"));
    }

    [Test]
    public void 부대원_수는_숫자만_초록으로_보여_준다()
    {
        Put(1, bow, 3, 3);
        Put(2, relic, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        PopupLine count = content.Lines.Single(line => line.PlainText == "부대원 3명 활성화");
        Assert.AreEqual(PopupLineStyle.BODY, count.Style);
        Assert.AreEqual("3", count.Value);
        Assert.AreEqual(PopupLineType.POSITIVE, count.ValueType);
    }

    [Test]
    public void 부대원이_0명이면_숫자가_빨강이다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1), (new Vector2Int(1, 1), -1));
        Put(1, bow, 3, 3);
        Put(2, minus, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        PopupLine count = content.Lines.Single(line => line.PlainText.StartsWith("부대원"));
        Assert.AreEqual("0", count.Value);
        Assert.AreEqual(PopupLineType.NEGATIVE, count.ValueType);
    }

    [Test]
    public void 설명은_마지막_줄이고_앞에_빈_줄이_있다()
    {
        Put(1, bow, 3, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 1);

        int last = content.Lines.Count - 1;
        Assert.AreEqual(PopupLineStyle.DESCRIPTION, content.Lines[last].Style);
        Assert.AreEqual("궁수를 만드는 무기", content.Lines[last].Text);
        Assert.AreEqual(PopupLineStyle.SPACER, content.Lines[last - 1].Style);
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
        Assert.AreEqual(expected, Find(content, PopupLineStyle.STAT, "공격력").Value);
    }

    //등급
    [Test]
    public void 등급으로_열린_추가_수치만_보이고_잠긴_줄은_숨긴다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        TestSoFactory.WithRarityLines(bow, (StatType.CRIT_CHANCE, 15f), (StatType.CRIT_DAMAGE, 50f));

        PopupContent rare = PopupContentBuilder.ForTray(new ItemInstance(1, bow, null, RarityType.RARE), table);
        PopupContent epic = PopupContentBuilder.ForTray(new ItemInstance(2, bow, null, RarityType.EPIC), table);

        StringAssert.Contains("치명타 확률 +15%", AllText(rare));
        StringAssert.DoesNotContain("치명타 피해 +50%", AllText(rare));
        StringAssert.Contains("치명타 피해 +50%", AllText(epic));
        Assert.AreEqual("희귀", rare.Lines[0].Value);
        Assert.AreEqual(Color.blue, rare.HeadColor);
        Assert.AreEqual(Color.red, epic.HeadColor);
    }

    //유물
    [Test]
    public void 유물_팝업은_표식_개수와_닿은_무기를_보여_준다()
    {
        Put(1, bow, 3, 3);
        Put(2, relic, 2, 3);

        PopupContent content = PopupContentBuilder.ForPlaced(Snapshot(), 2);

        Assert.AreEqual("양육", content.Lines[0].Text);
        Assert.AreEqual("일반", content.Lines[0].Value);
        Assert.AreEqual("유물", content.Lines[1].Text);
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

        Assert.AreEqual("기수", content.Lines[0].Text);
        Assert.AreEqual("지원", content.Lines[1].Text);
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
    public void 대기_슬롯_무기는_기본_스탯만_보이고_방향은_둘_다_회색이며_부대원_줄이_없다()
    {
        PopupContent content = PopupContentBuilder.ForTray(new ItemInstance(1, bow));

        Assert.AreEqual("활", content.Lines[0].Text);
        PopupLine attack = Find(content, PopupLineStyle.STAT, "공격력");
        Assert.AreEqual("12", attack.Value);
        Assert.IsNull(attack.Suffix);
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "가로 - 단일 저격"));
        Assert.IsTrue(Has(content, PopupLineType.NEUTRAL, "세로 - 관통 화살"));
        StringAssert.DoesNotContain("부대원", AllText(content));
        StringAssert.DoesNotContain("창고 보관 중", AllText(content));
    }

    [Test]
    public void 대기_슬롯_유물과_지원은_대기_문구와_함께_만들어진다()
    {
        PopupContent relicContent = PopupContentBuilder.ForTray(new ItemInstance(1, relic));
        PopupContent bannerContent = PopupContentBuilder.ForTray(new ItemInstance(2, banner));

        StringAssert.Contains("표식 2개", AllText(relicContent));
        StringAssert.Contains("범위: 인접", AllText(bannerContent));
        Assert.IsTrue(Has(relicContent, PopupLineType.NEUTRAL, "창고 보관 중"));
        Assert.IsTrue(Has(bannerContent, PopupLineType.NEUTRAL, "창고 보관 중"));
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
