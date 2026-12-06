using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F02 데이터 SO 검증. 테스트용 에셋이 로드되고 필수 참조·모양·표식·버프가 올바른지 확인한다.
public class DataSoTests
{
    private const string datas = "Assets/Datas/";

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(datas + path);
        Assert.IsNotNull(asset, $"에셋 없음: {path}");
        return asset;
    }

    [Test]
    public void 공격_방식_에셋이_기획서_예시_타입으로_로드된다()
    {
        Assert.AreEqual(AttackModeType.SINGLE, Load<AttackModeSO>("AttackModes/SingleStrike.asset").Type);
        Assert.AreEqual(AttackModeType.SWEEP, Load<AttackModeSO>("AttackModes/SweepSlash.asset").Type);
        Assert.AreEqual(AttackModeType.PIERCE, Load<AttackModeSO>("AttackModes/PierceArrow.asset").Type);
        Assert.AreEqual(AttackModeType.SINGLE, Load<AttackModeSO>("AttackModes/SingleSnipe.asset").Type);
    }

    [Test]
    public void 궁수는_기획서_예시_스탯이다()
    {
        UnitClassSO archer = Load<UnitClassSO>("Units/Archer.asset");

        Assert.AreEqual("궁수", archer.ClassName);
        Assert.AreEqual(12f, archer.Attack);
        Assert.AreEqual(80f, archer.MaxHP);
        Assert.AreEqual(5f, archer.Defense);
        Assert.AreEqual(1.3f, archer.AttackSpeed, 0.0001f);
        Assert.AreEqual(6f, archer.AttackRange);
        Assert.AreEqual(2.5f, archer.MoveSpeed, 0.0001f);
        Assert.IsNotNull(archer.DefaultAttackMode);
    }

    [Test]
    public void 직업은_기본_공격_방식을_참조한다()
    {
        Assert.IsNotNull(Load<UnitClassSO>("Units/Swordsman.asset").DefaultAttackMode);
    }

    [Test]
    public void 무기는_직업과_방향별_공격_방식을_참조한다()
    {
        foreach (string path in new[] { "Items/Weapons/Sword.asset", "Items/Weapons/Bow.asset", "Items/Weapons/Spear.asset", "Items/Weapons/DualAxes.asset", "Items/Weapons/Saw.asset" })
        {
            WeaponItemSO weapon = Load<WeaponItemSO>(path);
            Assert.IsNotNull(weapon.UnitClass, path);
            Assert.IsNotNull(weapon.VerticalMode, path);
            Assert.IsNotNull(weapon.HorizontalMode, path);
        }
    }

    [Test]
    public void 모든_아이템_모양은_ItemShape로_변환된다()
    {
        foreach (string path in new[]
        {
            "Items/Weapons/Sword.asset", "Items/Weapons/Bow.asset", "Items/Relics/RelicGift.asset", "Items/Supports/SupportBanner.asset",
            "Items/Weapons/Spear.asset", "Items/Weapons/DualAxes.asset", "Items/Weapons/Saw.asset"
        })
        {
            ItemDataSO item = Load<ItemDataSO>(path);
            Assert.Greater(item.ShapeCells.Count, 0, path);
            Assert.DoesNotThrow(() => new ItemShape(item.ShapeCells), path);
        }
    }

    [Test]
    public void 무기별_최대_인원이_노션_설계와_같다()
    {
        Assert.AreEqual(3, Load<WeaponItemSO>("Items/Weapons/Spear.asset").MaxUnits);
        Assert.AreEqual(4, Load<WeaponItemSO>("Items/Weapons/Sword.asset").MaxUnits);
        Assert.AreEqual(4, Load<WeaponItemSO>("Items/Weapons/Bow.asset").MaxUnits);
        Assert.AreEqual(4, Load<WeaponItemSO>("Items/Weapons/Saw.asset").MaxUnits);
        Assert.AreEqual(2, Load<WeaponItemSO>("Items/Weapons/DualAxes.asset").MaxUnits);
    }

    [Test]
    public void 아이템_모양_크기가_기획서_계획과_같다()
    {
        //아이템 모양은 사용자가 에디터에서 바꿨다: 검 7칸 十자, 활 7칸 C자, 기수 6칸, 창 1×5, 쌍도끼 십자 5칸, 톱 계단 6칸
        Assert.AreEqual(new Vector2Int(3, 5), new ItemShape(Load<ItemDataSO>("Items/Weapons/Sword.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(2, 5), new ItemShape(Load<ItemDataSO>("Items/Weapons/Bow.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(2, 2), new ItemShape(Load<ItemDataSO>("Items/Relics/RelicGift.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(2, 4), new ItemShape(Load<ItemDataSO>("Items/Supports/SupportBanner.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(1, 5), new ItemShape(Load<ItemDataSO>("Items/Weapons/Spear.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(3, 3), new ItemShape(Load<ItemDataSO>("Items/Weapons/DualAxes.asset").ShapeCells).GetSize(0));
        Assert.AreEqual(new Vector2Int(4, 3), new ItemShape(Load<ItemDataSO>("Items/Weapons/Saw.asset").ShapeCells).GetSize(0));
    }

    [Test]
    public void 유물_시안_15종은_2칸_이상이고_등급이_일반_희귀_에픽_중_하나다()
    {
        string[] names =
        {
            "Ember", "Ice", "Gift", "Journey", "Harvest", "Seesaw", "Ordeal", "Rainbow", "Fence", "Root", "Wager", "Noon",
            "Hunt", "Bounty", "Covenant"
        };
        foreach (string name in names)
        {
            string path = $"Items/Relics/Relic{name}.asset";
            RelicItemSO relic = Load<RelicItemSO>(path);
            Assert.GreaterOrEqual(relic.ShapeCells.Count, 2, path);
            Assert.Greater(relic.Markers.Count, 0, path);
            CollectionAssert.Contains(new[] { RarityType.COMMON, RarityType.RARE, RarityType.EPIC }, relic.Rarity, path);
        }
    }

    [Test]
    public void 유물_시안의_조건이_기획서와_같다()
    {
        RelicItemSO root = Load<RelicItemSO>("Items/Relics/RelicRoot.asset");
        Assert.IsTrue(root.RotationLocked);
        Assert.AreEqual(RelicPlacementType.BOTTOM_ROW, root.Placement);
        Assert.IsTrue(Load<RelicItemSO>("Items/Relics/RelicHarvest.asset").RotationLocked);
        Assert.IsTrue(Load<RelicItemSO>("Items/Relics/RelicGift.asset").ExcludeFromBingo);
        Assert.AreEqual(RelicConditionType.TOUCH_WALL, Load<RelicItemSO>("Items/Relics/RelicSeesaw.asset").Condition);
        Assert.AreEqual(RelicConditionType.ISOLATED, Load<RelicItemSO>("Items/Relics/RelicHunt.asset").Condition);
        foreach (string name in new[] { "Journey", "Ordeal", "Fence", "Bounty" })
        {
            Assert.AreEqual(RelicConditionType.AVOID_WALL, Load<RelicItemSO>($"Items/Relics/Relic{name}.asset").Condition, name);
        }
    }

    [Test]
    public void 언약은_가운데_홈에_플러스_3이고_에픽이다()
    {
        RelicItemSO relic = Load<RelicItemSO>("Items/Relics/RelicCovenant.asset");

        Assert.AreEqual(RarityType.EPIC, relic.Rarity);
        Assert.AreEqual(5, relic.ShapeCells.Count);
        Assert.AreEqual(new Vector2Int(1, 1), relic.Markers[0].Offset);
        Assert.AreEqual(3, relic.Markers[0].Value);
        Assert.IsFalse(relic.ShapeCells.Contains(new Vector2Int(1, 1)));
    }

    //신규 무기·직업 (톱·쌍도끼·창)
    [Test]
    public void 신규_무기_세_종은_각자_다른_직업을_가진다()
    {
        WeaponItemSO spear = Load<WeaponItemSO>("Items/Weapons/Spear.asset");
        WeaponItemSO axes = Load<WeaponItemSO>("Items/Weapons/DualAxes.asset");
        WeaponItemSO saw = Load<WeaponItemSO>("Items/Weapons/Saw.asset");
        UnitClassSO swordsman = Load<UnitClassSO>("Units/Swordsman.asset");

        foreach (WeaponItemSO weapon in new[] { spear, axes, saw })
        {
            Assert.IsNotNull(weapon.UnitClass, weapon.name);
            Assert.AreNotSame(swordsman, weapon.UnitClass, weapon.name);
        }
        Assert.AreNotSame(spear.UnitClass, axes.UnitClass);
        Assert.AreNotSame(spear.UnitClass, saw.UnitClass);
        Assert.AreNotSame(axes.UnitClass, saw.UnitClass);
    }

    [Test]
    public void 신규_직업은_제안한_임시_스탯을_가진다()
    {
        AssertClass(Load<UnitClassSO>("Units/Spearman.asset"), "창병", 14f, 100f, 6f, 0.77f, 3.0f, 2.8f);
        AssertClass(Load<UnitClassSO>("Units/Berserker.asset"), "광전사", 18f, 110f, 4f, 0.88f, 1.2f, 3.2f);
        AssertClass(Load<UnitClassSO>("Units/Sawyer.asset"), "톱잡이", 8f, 130f, 7f, 2.0f, 1.0f, 2.8f);
    }

    private static void AssertClass(UnitClassSO unit, string name, float attack, float hp, float defense,
        float attackSpeed, float range, float move)
    {
        Assert.AreEqual(name, unit.ClassName);
        Assert.AreEqual(attack, unit.Attack, 0.0001f);
        Assert.AreEqual(hp, unit.MaxHP, 0.0001f);
        Assert.AreEqual(defense, unit.Defense, 0.0001f);
        Assert.AreEqual(attackSpeed, unit.AttackSpeed, 0.0001f);
        Assert.AreEqual(range, unit.AttackRange, 0.0001f);
        Assert.AreEqual(move, unit.MoveSpeed, 0.0001f);
    }

    [Test]
    public void 신규_직업은_기본_공격_방식이_있고_색이_모든_직업과_서로_다르다()
    {
        string[] paths = { "Units/Archer.asset", "Units/Swordsman.asset", "Units/Spearman.asset", "Units/Berserker.asset", "Units/Sawyer.asset" };
        List<Color> colors = new();
        foreach (string path in paths)
        {
            UnitClassSO unit = Load<UnitClassSO>(path);
            Assert.IsNotNull(unit.DefaultAttackMode, path);
            Assert.IsFalse(colors.Contains(unit.BodyColor), $"색이 겹침: {path}");
            colors.Add(unit.BodyColor);
        }
    }

    [Test]
    public void 모든_직업과_적은_외형_스프라이트가_할당되어_있다()
    {
        string[] paths =
        {
            "Units/Archer.asset", "Units/Swordsman.asset", "Units/Spearman.asset", "Units/Berserker.asset", "Units/Sawyer.asset",
            "Enemies/Scarecrow.asset", "Enemies/ScarecrowBoss.asset"
        };
        foreach (string path in paths)
        {
            Sprite sprite = path.StartsWith("Units/") ? Load<UnitClassSO>(path).Sprite : Load<EnemyDataSO>(path).Sprite;
            Assert.IsNotNull(sprite, path);
        }
    }

    //시작 배치 회귀: 아이템 모양을 바꿔도 시작 배치가 충돌 없이 모두 적용되어야 한다(충돌하면 StartSettingSystem이 오류 로그를 남겨 테스트가 실패한다)
    [Test]
    public void 시작_배치는_충돌_없이_모두_적용되고_활은_유닛을_만든다()
    {
        StartingLayoutSO layout = Load<StartingLayoutSO>("StartingLayout.asset");
        List<GameObject> created = new();
        GameObject go = new("InventoryForStartingLayout");
        created.Add(go);
        try
        {
            InventorySystem system = go.AddComponent<InventorySystem>();
            TestDataSystem.Make(created, balance: Load<GameBalanceSO>("GameBalance.asset"),
                bingoRule: Load<BingoRuleSO>("BingoRule.asset"), startingLayout: layout);

            TestDataSystem.Start(system);

            Assert.AreEqual(layout.Placements.Count, system.Current.Grid.Items.Count);
            WeaponItemSO bow = Load<WeaponItemSO>("Items/Weapons/Bow.asset");
            WeaponSynergy bowSynergy = null;
            foreach (WeaponSynergy weapon in system.Current.Synergy.Weapons)
            {
                if (weapon.Weapon.Data == bow) bowSynergy = weapon;
            }
            Assert.IsNotNull(bowSynergy);
            Assert.GreaterOrEqual(bowSynergy.Headcount, 1);
        }
        finally
        {
            foreach (GameObject createdObject in created) Object.DestroyImmediate(createdObject);
            TestDataSystem.Clear();
        }
    }

    [Test]
    public void 기수는_이웃_범위에_공격력_공속_버프를_가진다()
    {
        SupportItemSO banner = Load<SupportItemSO>("Items/Supports/SupportBanner.asset");

        Assert.AreEqual(SupportAreaType.ADJACENT, banner.Area);
        Assert.AreEqual(2, banner.Buffs.Count);
        Assert.AreEqual(StatType.ATTACK, banner.Buffs[0].Stat);
        Assert.AreEqual(15f, banner.Buffs[0].Percent);
        Assert.AreEqual(StatType.ATTACK_SPEED, banner.Buffs[1].Stat);
        Assert.AreEqual(10f, banner.Buffs[1].Percent);
    }

    [Test]
    public void 빙고_규칙은_기획서_초안_단계를_가진다()
    {
        BingoRuleSO rule = Load<BingoRuleSO>("BingoRule.asset");

        Assert.AreEqual(4, rule.Tiers.Count);
        BingoTier top = rule.Tiers[3];
        Assert.AreEqual(4, top.Lines);
        Assert.AreEqual(StatType.ATTACK, top.Buffs[0].Stat);
        Assert.AreEqual(20f, top.Buffs[0].Percent);
        Assert.AreEqual(StatType.ATTACK_SPEED, top.Buffs[1].Stat);
        Assert.AreEqual(10f, top.Buffs[1].Percent);
        Assert.AreEqual(1, rule.ExtraLineBuffs.Count);
        Assert.AreEqual(StatType.ATTACK, rule.ExtraLineBuffs[0].Stat);
        Assert.AreEqual(5f, rule.ExtraLineBuffs[0].Percent);
    }

    [Test]
    public void 빙고_규칙_에셋으로_5줄이면_공격력_25퍼센트다()
    {
        BingoRuleSO rule = Load<BingoRuleSO>("BingoRule.asset");

        IReadOnlyList<StatBuff> buffs = BingoEvaluator.GetBuffs(5, rule);

        Assert.AreEqual(2, buffs.Count);
        Assert.AreEqual(StatType.ATTACK, buffs[0].Stat);
        Assert.AreEqual(25f, buffs[0].Percent);
        Assert.AreEqual(StatType.ATTACK_SPEED, buffs[1].Stat);
        Assert.AreEqual(10f, buffs[1].Percent);
    }
}
