using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F03 시너지 계산 검증. 인원 공식, 표식 회전, 방향별 공격 방식, 지원·전역 버프, 효과 목록, 결정성을 확인한다.
public class SynergyResolverTests
{
    private const int maxUnits = 4;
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

    //인원
    [Test]
    public void 표식이_없으면_1명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(1, result.Headcount);
        Assert.AreEqual(1, result.RawHeadcount);
    }

    [Test]
    public void 활이_플러스_표식_2개를_받으면_3명이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), 1), (V(1, 1), 1)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(1, result.Headcount);
        Assert.AreEqual(1, result.RawHeadcount);
    }

    [Test]
    public void 마이너스_표식이면_0명이고_무기는_결과에_남는다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, Relic((V(1, 0), -1)), 2, 3);

        SynergyResult result = SynergyResolver.Resolve(grid, maxUnits);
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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(maxUnits, result.Headcount);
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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        Assert.AreEqual(1, SynergyResolver.Resolve(rotation0, maxUnits).Get(1).Headcount);
        Assert.AreEqual(2, SynergyResolver.Resolve(rotation1, maxUnits).Get(1).Headcount);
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
            WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreSame(fallback, result.AttackMode);
        Assert.AreEqual(1.5f, result.DamageMultiplier, delta);
    }

    //스탯·버프
    [Test]
    public void 등급_배율은_모든_스탯에_곱해진다()
    {
        WeaponItemSO weapon = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(), grade: 1.5f);
        GridModel grid = NewGrid();
        Put(grid, 1, weapon, 3, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(18f, result.BaseStats.Attack, delta);
        Assert.AreEqual(120f, result.BaseStats.MaxHP, delta);
        Assert.AreEqual(7.5f, result.BaseStats.Defense, delta);
        Assert.AreEqual(1.8f, result.BaseStats.AttackSpeed, delta);
        Assert.AreEqual(9f, result.BaseStats.AttackRange, delta);
        Assert.AreEqual(3.75f, result.BaseStats.MoveSpeed, delta);
    }

    [Test]
    public void 기수가_이웃하면_공격력이_15퍼센트_오른다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits, global).Get(1);

        Assert.AreEqual(15f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 한_지원_아이템이_여러_변으로_닿아도_한_번만_적용된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(bar2, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 3);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(13.8f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 대각선으로만_닿으면_이웃이_아니다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 3, 3);
        Put(grid, 2, TestSoFactory.Support(cell1, SupportAreaType.ADJACENT, (StatType.ATTACK, 15f)), 2, 2);

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits).Get(1);

        Assert.AreEqual(15.6f, result.FinalStats.Attack, delta);
    }

    [Test]
    public void 전역_범위_지원_아이템은_떨어져_있어도_모든_무기에_적용된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Bow(), 0, 0);
        Put(grid, 2, Bow(), 5, 5);
        Put(grid, 3, TestSoFactory.Support(cell1, SupportAreaType.GLOBAL, (StatType.ATTACK, 20f)), 7, 0);

        SynergyResult result = SynergyResolver.Resolve(grid, maxUnits);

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

        WeaponSynergy result = SynergyResolver.Resolve(grid, maxUnits, global).Get(1);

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

        SynergyResult result = SynergyResolver.Resolve(grid, maxUnits);

        Assert.AreEqual(0, result.Weapons.Count);
        Assert.AreEqual(0, SynergyResolver.Resolve(NewGrid(), maxUnits).Weapons.Count);
    }

    [Test]
    public void 결과는_InstanceId_순이고_같은_입력은_같은_결과다()
    {
        GridModel grid = NewGrid();
        Put(grid, 5, Bow(), 0, 0);
        Put(grid, 2, Bow(), 4, 4);

        SynergyResult first = SynergyResolver.Resolve(grid, maxUnits);
        SynergyResult second = SynergyResolver.Resolve(grid, maxUnits);

        Assert.AreEqual(2, first.Weapons[0].Weapon.InstanceId);
        Assert.AreEqual(5, first.Weapons[1].Weapon.InstanceId);
        for (int i = 0; i < first.Weapons.Count; i++)
        {
            Assert.AreEqual(first.Weapons[i].Headcount, second.Weapons[i].Headcount);
            Assert.AreEqual(first.Weapons[i].FinalStats.Attack, second.Weapons[i].FinalStats.Attack, delta);
        }
    }
}
