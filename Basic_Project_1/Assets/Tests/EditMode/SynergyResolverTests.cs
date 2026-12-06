using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F03 시너지 계산 검증. 인원 공식, 표식 회전, 방향별 공격 방식, 지원·전역 버프, 효과 목록, 결정성을 확인한다.
public class SynergyResolverTests
{
    private const float delta = 0.0001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Vector2Int[] bar2 = { new Vector2Int(0, 0), new Vector2Int(0, 1) };

    private static GridModel NewGrid()
    {
        return new GridModel(8, 8);
    }

    private static PlacedItem Put(GridModel grid, int id, ItemDataSO data, int x, int y, int rotation = 0)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), rotation, data);
        Assert.IsTrue(grid.Place(item), $"배치 실패: id {id}");
        return item;
    }

    private static PlacedItem PutInstance(GridModel grid, ItemInstance instance, int x, int y)
    {
        PlacedItem item = new(instance.Id, new ItemShape(instance.Data.ShapeCells), new Vector2Int(x, y), 0, instance);
        Assert.IsTrue(grid.Place(item), $"배치 실패: id {instance.Id}");
        return item;
    }

    private static WeaponItemSO Bow()
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass());
    }

    private static RelicItemSO Relic(params (Vector2Int offset, int value)[] markers)
    {
        return TestSoFactory.Relic(cell1, markers);
    }

    private static Vector2Int V(int x, int y)
    {
        return new Vector2Int(x, y);
    }

    private static WeaponItemSO Weapon(int maxUnits)
    {
        return TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(), maxUnits: maxUnits);
    }

    private static GridModel GridWithPlusMarkers(WeaponItemSO weapon)
    {
        GridModel grid = NewGrid();
        Put(grid, 1, weapon, 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1), (V(2, 0), 1), (V(2, 1), 1)), 2, 3);
        Put(grid, 3, Relic((V(-1, 0), 1), (V(-1, 1), 1)), 5, 3);
        return grid;
    }

    //인원
    [Test]
    public void 무기_상한이_2면_표식이_3개_더해져도_2명이다()
    {
        WeaponSynergy result = SynergyResolver.Resolve(GridWithPlusMarkers(Weapon(2))).Get(1);

        Assert.AreEqual(2, result.Headcount);
        Assert.AreEqual(2, result.MaxHeadcount);
        Assert.AreEqual(7, result.RawHeadcount);
    }

    [Test]
    public void 무기_상한이_4면_4명까지_늘어난다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(4), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1)), 2, 3);

        WeaponSynergy twoMarkers = SynergyResolver.Resolve(grid).Get(1);
        Assert.AreEqual(3, twoMarkers.Headcount);

        WeaponSynergy many = SynergyResolver.Resolve(GridWithPlusMarkers(Weapon(4))).Get(1);
        Assert.AreEqual(4, many.Headcount);
        Assert.AreEqual(4, many.MaxHeadcount);
    }

    [Test]
    public void 무기_상한이_0이면_0명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(0), 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(0, result.Headcount);
        Assert.AreEqual(0, result.MaxHeadcount);
        Assert.AreEqual(1, result.RawHeadcount);
    }

    [Test]
    public void 표식이_없으면_1명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(1, result.Headcount);
        Assert.AreEqual(1, result.RawHeadcount);
    }

    [Test]
    public void 활이_플러스_표식_2개를_받으면_3명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(3, result.Headcount);
        Assert.AreEqual(1, result.Effects.Count);
        Assert.AreEqual(SynergyEffectType.HEADCOUNT, result.Effects[0].EffectType);
        Assert.AreEqual(SynergySourceType.RELIC, result.Effects[0].SourceType);
        Assert.AreEqual(2, result.Effects[0].SourceInstanceId);
        Assert.AreEqual(2f, result.Effects[0].Value);
        Assert.AreEqual(2, result.Effects[0].Count);
    }

    [Test]
    public void 톱이_플러스_둘_마이너스_둘을_받으면_합_0으로_1명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1), (V(2, 0), -1), (V(2, 1), -1)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(1, result.Headcount);
        Assert.AreEqual(1, result.RawHeadcount);
    }

    [Test]
    public void 마이너스_표식이면_0명이고_무기는_결과에_남는다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), -1)), 2, 3);

        SynergyResult result = SynergyResolver.Resolve(grid);
        WeaponSynergy weapon = result.Get(1);

        Assert.IsNotNull(weapon);
        Assert.AreEqual(0, weapon.Headcount);
        Assert.AreEqual(0, weapon.RawHeadcount);
        Assert.AreEqual(12f, weapon.FinalStats.Attack, delta);
    }

    [Test]
    public void 인원은_상한으로_제한되고_원값은_보존된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1), (V(2, 0), 1), (V(2, 1), 1)), 2, 3);
        Put(grid, 3, Relic((V(-1, 0), 1), (V(-1, 1), 1)), 5, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(4, result.Headcount);
        Assert.AreEqual(7, result.RawHeadcount);
    }

    [Test]
    public void 빈칸_지원_유물_격자밖에_닿은_표식은_무시한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 4, 4);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT), 0, 4);
        Put(grid, 3, Relic(), 0, 6);
        Put(grid, 4, Relic((V(-1, 0), 1), (V(0, 2), 1), (V(0, 4), 1), (V(0, 6), 1)), 0, 0);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(1, result.Headcount);
        Assert.AreEqual(0, result.Effects.Count);
    }

    [Test]
    public void 여러_유물의_표식은_합산된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1)), 2, 3);
        Put(grid, 3, Relic((V(-1, 0), 1)), 5, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(3, result.Headcount);
        Assert.AreEqual(2, result.Effects.Count);
    }

    //표식 회전
    [Test]
    public void 유물을_회전하면_표식_위치도_함께_회전한다()
    {
        RelicItemSO relic = TestSoFactory.Relic(bar2, (V(1, 0), 1));

        GridModel rotation0 = NewGrid();
        Put(rotation0, 1, Bow(), 1, 1);
        Put(rotation0, 2, relic, 2, 3, 0);

        GridModel rotation1 = NewGrid();
        Put(rotation1, 1, Bow(), 1, 1);
        Put(rotation1, 2, relic, 2, 3, 1);

        Assert.AreEqual(1, SynergyResolver.Resolve(rotation0).Get(1).Headcount);
        Assert.AreEqual(2, SynergyResolver.Resolve(rotation1).Get(1).Headcount);
    }

    //방향
    [Test]
    public void 회전값에_따라_세로_가로_공격_방식이_선택된다()
    {
        AttackModeSO vertical = TestSoFactory.AttackMode("세로", AttackModeType.PIERCE, 0.8f);
        AttackModeSO horizontal = TestSoFactory.AttackMode("가로", AttackModeType.SINGLE, 1.2f);
        WeaponItemSO weapon = TestSoFactory.Weapon(bar2, TestSoFactory.UnitClass(), vertical, horizontal);

        for (int rotation = 0; rotation < 4; rotation++)
        {
            GridModel grid = NewGrid();
            Put(grid, 1, weapon, 3, 3, rotation);
            WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

            bool expectedHorizontal = rotation % 2 == 1;
            Assert.AreEqual(expectedHorizontal, result.IsHorizontal, $"회전 {rotation}");
            Assert.AreSame(expectedHorizontal ? horizontal : vertical, result.AttackMode, $"회전 {rotation}");
            Assert.AreEqual(expectedHorizontal ? 1.2f : 0.8f, result.DamageMultiplier, delta, $"회전 {rotation}");
        }
    }

    [Test]
    public void 방향_고정_무기는_회전해도_세로_방식을_쓴다()
    {
        AttackModeSO vertical = TestSoFactory.AttackMode("세로");
        AttackModeSO horizontal = TestSoFactory.AttackMode("가로");
        WeaponItemSO weapon = TestSoFactory.Weapon(bar2, TestSoFactory.UnitClass(), vertical, horizontal, orientationLocked: true);
        GridModel grid = NewGrid();
        Put(grid, 1, weapon, 3, 3, 1);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.IsFalse(result.IsHorizontal);
        Assert.AreSame(vertical, result.AttackMode);
    }

    [Test]
    public void 방식이_비어_있으면_직업_기본_방식을_쓴다()
    {
        AttackModeSO fallback = TestSoFactory.AttackMode("기본", AttackModeType.SINGLE, 1.5f);
        WeaponItemSO weapon = TestSoFactory.Weapon(bar2, TestSoFactory.UnitClass(defaultMode: fallback));
        GridModel grid = NewGrid();
        Put(grid, 1, weapon, 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreSame(fallback, result.AttackMode);
        Assert.AreEqual(1.5f, result.DamageMultiplier, delta);
    }

    //스탯·버프
    [Test]
    public void 일반은_추가_줄이_없고_희귀는_1줄_에픽은_2줄을_기본_스탯에_적용한다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        WeaponItemSO weapon = TestSoFactory.WithRarityLines(Bow(), (StatType.ATTACK, 15f), (StatType.ATTACK_SPEED, 15f));
        GridModel grid = NewGrid();
        PutInstance(grid, new ItemInstance(1, weapon, null, RarityType.COMMON), 0, 0);
        PutInstance(grid, new ItemInstance(2, weapon, null, RarityType.RARE), 3, 0);
        PutInstance(grid, new ItemInstance(3, weapon, null, RarityType.EPIC), 6, 0);

        SynergyResult snapshot = SynergyResolver.Resolve(grid, null, table);

        Assert.AreEqual(12f, snapshot.Get(1).BaseStats.Attack, delta);
        Assert.AreEqual(1.2f, snapshot.Get(1).BaseStats.AttackSpeed, delta);
        Assert.AreEqual(13.8f, snapshot.Get(2).BaseStats.Attack, delta);
        Assert.AreEqual(1.2f, snapshot.Get(2).BaseStats.AttackSpeed, delta);
        Assert.AreEqual(13.8f, snapshot.Get(3).BaseStats.Attack, delta);
        Assert.AreEqual(1.38f, snapshot.Get(3).BaseStats.AttackSpeed, delta);
    }

    [Test]
    public void 치명타_추가_줄은_퍼센트포인트로_더해진다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        UnitClassSO unit = TestSoFactory.WithCrit(TestSoFactory.UnitClass(), 0f, 100f);
        WeaponItemSO weapon = TestSoFactory.WithRarityLines(TestSoFactory.Weapon(square2, unit),
            (StatType.CRIT_CHANCE, 15f), (StatType.CRIT_DAMAGE, 50f));
        GridModel grid = NewGrid();
        PutInstance(grid, new ItemInstance(1, weapon, null, RarityType.EPIC), 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, null, table).Get(1);

        Assert.AreEqual(15f, result.BaseStats.CritChance, delta);
        Assert.AreEqual(150f, result.BaseStats.CritDamage, delta);
    }

    [Test]
    public void 세대가_있으면_곡선_공격력이_직업_공격력을_대체한다()
    {
        GenerationSO gen2 = TestSoFactory.Generation(2, 10, 30, 220f, 1.5f, 0.3f);
        GridModel grid = NewGrid();
        PutInstance(grid, new ItemInstance(1, Bow(), gen2, RarityType.COMMON, 20), 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(265f, result.BaseStats.Attack, delta);
        Assert.AreEqual(80f, result.BaseStats.MaxHP, delta);
    }

    [Test]
    public void 기수_등급_가산은_버프_퍼센트에_더해진다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        SupportItemSO banner = TestSoFactory.WithBuffBonus(
            TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)),
            (StatType.ATTACK, 5f), (StatType.ATTACK_SPEED, 5f));
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        PutInstance(grid, new ItemInstance(2, banner, null, RarityType.EPIC), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, null, table).Get(1);

        Assert.AreEqual(14.4f, result.FinalStats.Attack, delta);
        Assert.AreEqual(1.26f, result.FinalStats.AttackSpeed, delta);
    }

    [Test]
    public void 기수가_이웃하면_공격력이_15퍼센트_오른다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(13.8f, result.FinalStats.Attack, delta);
        Assert.AreEqual(12f, result.BaseStats.Attack, delta);
    }

    [Test]
    public void 기수와_전역_버프를_합산하면_기획서_예시_15가_된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 3);
        StatBuff[] global = { new StatBuff(StatType.ATTACK, 10f) };

        WeaponSynergy result = SynergyResolver.Resolve(grid, global).Get(1);

        Assert.AreEqual(15f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 한_지원_아이템이_여러_변으로_닿아도_한_번만_적용된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(bar2, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(13.8f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 대각선으로만_닿으면_이웃이_아니다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 2);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(12f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 지원_아이템_두_개는_각각_적용된다()
    {
        SupportItemSO banner = TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f));
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, banner, 2, 3);
        Put(grid, 3, banner, 5, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid).Get(1);

        Assert.AreEqual(15.6f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 전역_범위_지원_아이템은_떨어져_있어도_모든_무기에_적용된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 0, 0);
        Put(grid, 2, Bow(), 5, 5);
        Put(grid, 3, TestSoFactory.Support(cell1, SupportAreaType.GLOBAL, (StatType.ATTACK, 20f)), 7, 0);

        SynergyResult result = SynergyResolver.Resolve(grid);

        Assert.AreEqual(14.4f, result.Get(1).FinalStats.Attack, delta);
        Assert.AreEqual(14.4f, result.Get(2).FinalStats.Attack, delta);
    }

    [Test]
    public void 효과_목록의_합이_최종_스탯과_인원과_일치한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1)), 2, 3);
        Put(grid, 3, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 5, 3);
        StatBuff[] global = { new StatBuff(StatType.ATTACK, 10f) };

        WeaponSynergy result = SynergyResolver.Resolve(grid, global).Get(1);

        float headcountSum = 0f;
        float attackPercent = 0f;
        foreach (SynergyEffect effect in result.Effects)
        {
            if (effect.EffectType == SynergyEffectType.HEADCOUNT) headcountSum += effect.Value;
            else if (effect.Stat == StatType.ATTACK) attackPercent += effect.Value;
        }

        Assert.AreEqual(3, result.Effects.Count);
        Assert.AreEqual(result.RawHeadcount, 1 + (int)headcountSum);
        Assert.AreEqual(result.BaseStats.Attack * (1f + attackPercent / 100f), result.FinalStats.Attack, delta);
        Assert.AreEqual(SynergySourceType.GLOBAL, result.Effects[2].SourceType);
        Assert.AreEqual(-1, result.Effects[2].SourceInstanceId);
    }

    //기타
    [Test]
    public void 빈_격자와_Data가_없는_아이템은_무시한다()
    {
        GridModel grid = NewGrid();
        grid.Place(new PlacedItem(1, new ItemShape(cell1), new Vector2Int(0, 0), 0));

        SynergyResult result = SynergyResolver.Resolve(grid);

        Assert.AreEqual(0, result.Weapons.Count);
        Assert.AreEqual(0, SynergyResolver.Resolve(NewGrid()).Weapons.Count);
    }

    [Test]
    public void 결과는_InstanceId_순이고_같은_입력은_같은_결과다()
    {
        GridModel grid = NewGrid();
        Put(grid, 5, Bow(), 0, 0);
        Put(grid, 2, Bow(), 4, 4);

        SynergyResult first = SynergyResolver.Resolve(grid);
        SynergyResult second = SynergyResolver.Resolve(grid);

        Assert.AreEqual(2, first.Weapons[0].Weapon.InstanceId);
        Assert.AreEqual(5, first.Weapons[1].Weapon.InstanceId);
        for (int i = 0; i < first.Weapons.Count; i++)
        {
            Assert.AreEqual(first.Weapons[i].Headcount, second.Weapons[i].Headcount);
            Assert.AreEqual(first.Weapons[i].FinalStats.Attack, second.Weapons[i].FinalStats.Attack, delta);
        }
    }

    //공격 방식의 대상 수·공속 배율
    [Test]
    public void 방향별_공격_방식의_대상_수와_공속_배율이_결과에_담긴다()
    {
        AttackModeSO vertical = TestSoFactory.AttackMode("회전톱", AttackModeType.SWEEP, 0.6f, 3);
        AttackModeSO horizontal = TestSoFactory.AttackMode("내려찍기", AttackModeType.SINGLE, 1.5f, 1, 0.6f);
        WeaponItemSO saw = TestSoFactory.Weapon(bar2, TestSoFactory.UnitClass(attackSpeed: 2f), vertical, horizontal);
        GridModel grid = NewGrid();
        Put(grid, 1, saw, 0, 0);
        Put(grid, 2, saw, 3, 3, 1);

        SynergyResult result = SynergyResolver.Resolve(grid);

        Assert.AreEqual(3, result.Get(1).TargetCount);
        Assert.AreEqual(0.6f, result.Get(1).DamageMultiplier, delta);
        Assert.AreEqual(2f, result.Get(1).FinalStats.AttackSpeed, delta);

        Assert.AreEqual(1, result.Get(2).TargetCount);
        Assert.AreEqual(1.5f, result.Get(2).DamageMultiplier, delta);
        Assert.AreEqual(1.2f, result.Get(2).BaseStats.AttackSpeed, delta);
        Assert.AreEqual(1.2f, result.Get(2).FinalStats.AttackSpeed, delta);
    }

    [Test]
    public void 공격_방식이_없거나_대상_수가_0이면_한_명만_때린다()
    {
        WeaponItemSO noMode = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        WeaponItemSO zero = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), TestSoFactory.AttackMode("단일", maxTargets: 0));
        GridModel grid = NewGrid();
        Put(grid, 1, noMode, 0, 0);
        Put(grid, 2, zero, 3, 3);

        SynergyResult result = SynergyResolver.Resolve(grid);

        Assert.AreEqual(1, result.Get(1).TargetCount);
        Assert.AreEqual(1, result.Get(2).TargetCount);
    }

    [Test]
    public void 등급_추가_줄은_지원_빙고_버프와_더해서_한_번만_곱한다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        WeaponItemSO weapon = TestSoFactory.WithRarityLines(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(attack: 100f)), (StatType.ATTACK, 15f));
        GridModel grid = NewGrid();
        PutInstance(grid, new ItemInstance(1, weapon, null, RarityType.RARE), 0, 0);
        List<StatBuff> global = new() { new StatBuff(StatType.ATTACK, 15f) };

        WeaponSynergy result = SynergyResolver.Resolve(grid, global, table).Get(1);

        Assert.AreEqual(115f, result.BaseStats.Attack, delta);
        Assert.AreEqual(130f, result.FinalStats.Attack, delta);
    }
}
