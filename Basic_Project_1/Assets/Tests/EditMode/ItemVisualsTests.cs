using NUnit.Framework;
using Spine.Unity;
using UnityEngine;

//ItemVisuals 아이콘 조회 검증. 격자용(GetIcon)·한 칸용(GetSlotIcon)의 등급·세대 외형 우선순위와 대체 순서, 세대별 유닛 스켈레톤 선택을 확인한다.
public class ItemVisualsTests
{
    private static Vector2Int[] shape = { new Vector2Int(0, 0), new Vector2Int(0, 1) };

    private static Sprite NewSprite() => TestSoFactory.TestSprite();

    private static WeaponItemSO NewWeapon() => TestSoFactory.Weapon(shape, TestSoFactory.UnitClass());

    private static GenerationSO NewGeneration(int number) => TestSoFactory.Generation(number, 1, 10, 10f, 0f, 0f);

    [Test]
    public void 세대_외형에_스켈레톤이_있으면_그_세대_유닛은_그것을_쓰고_아니면_직업_스켈레톤이다()
    {
        GenerationSO gen1 = NewGeneration(1), gen2 = NewGeneration(2);
        SkeletonDataAsset gen2Skeleton = ScriptableObject.CreateInstance<SkeletonDataAsset>();
        WeaponItemSO weapon = TestSoFactory.WithVariant(NewWeapon(), gen2, null, skeleton: gen2Skeleton);

        Assert.AreSame(gen2Skeleton, ItemVisuals.GetSkeleton(weapon, gen2));
        Assert.IsNull(ItemVisuals.GetSkeleton(weapon, gen1));
        Assert.IsNull(ItemVisuals.GetSkeleton(weapon, null));
        Object.DestroyImmediate(gen2Skeleton);
    }

    [Test]
    public void 등급이_맞는_GridIcon이_기본_Icon보다_우선한다()
    {
        Sprite basic = NewSprite(), rareGrid = NewSprite();
        WeaponItemSO weapon = TestSoFactory.WithIcon(NewWeapon(), basic);
        TestSoFactory.WithRarityIcon(weapon, RarityType.RARE, rareGrid, null);

        Assert.AreSame(rareGrid, ItemVisuals.GetIcon(weapon, null, RarityType.RARE));
    }

    [Test]
    public void 등급이_맞지_않으면_기본_Icon으로_대체된다()
    {
        Sprite basic = NewSprite();
        WeaponItemSO weapon = TestSoFactory.WithIcon(NewWeapon(), basic);
        TestSoFactory.WithRarityIcon(weapon, RarityType.RARE, NewSprite(), NewSprite());

        Assert.AreSame(basic, ItemVisuals.GetIcon(weapon, null, RarityType.COMMON));
    }

    [Test]
    public void 세대_외형의_등급_GridIcon이_가장_먼저다()
    {
        GenerationSO gen2 = NewGeneration(2);
        Sprite basic = NewSprite(), dataGrid = NewSprite(), variantIcon = NewSprite(), variantGrid = NewSprite();
        WeaponItemSO weapon = TestSoFactory.WithIcon(NewWeapon(), basic);
        TestSoFactory.WithRarityIcon(weapon, RarityType.EPIC, dataGrid, null);
        TestSoFactory.WithVariant(weapon, gen2, variantIcon, RarityType.EPIC, variantGrid, null);

        Assert.AreSame(variantGrid, ItemVisuals.GetIcon(weapon, gen2, RarityType.EPIC));
    }

    [Test]
    public void 세대_외형에_등급_항목이_없으면_그_외형의_Icon을_아이템_등급_아이콘보다_먼저_쓴다()
    {
        GenerationSO gen2 = NewGeneration(2);
        Sprite dataGrid = NewSprite(), variantIcon = NewSprite();
        WeaponItemSO weapon = NewWeapon();
        TestSoFactory.WithRarityIcon(weapon, RarityType.RARE, dataGrid, null);
        TestSoFactory.WithVariant(weapon, gen2, variantIcon);

        Assert.AreSame(variantIcon, ItemVisuals.GetIcon(weapon, gen2, RarityType.RARE));
    }

    [Test]
    public void 세대가_다르면_세대_외형을_건너뛰고_아이템_아이콘을_쓴다()
    {
        GenerationSO gen1 = NewGeneration(1), gen2 = NewGeneration(2);
        Sprite basic = NewSprite();
        WeaponItemSO weapon = TestSoFactory.WithIcon(NewWeapon(), basic);
        TestSoFactory.WithVariant(weapon, gen2, NewSprite(), RarityType.COMMON, NewSprite(), NewSprite());

        Assert.AreSame(basic, ItemVisuals.GetIcon(weapon, gen1, RarityType.COMMON));
        Assert.AreSame(basic, ItemVisuals.GetIcon(weapon, null, RarityType.COMMON));
    }

    [Test]
    public void 데이터가_null이면_null이다()
    {
        Assert.IsNull(ItemVisuals.GetIcon(null, null, RarityType.COMMON));
        Assert.IsNull(ItemVisuals.GetSlotIcon(null, null, RarityType.COMMON));
    }

    [Test]
    public void SlotIcon이_없으면_격자용_아이콘으로_대체된다()
    {
        Sprite basic = NewSprite(), rareGrid = NewSprite();
        WeaponItemSO weapon = TestSoFactory.WithIcon(NewWeapon(), basic);
        TestSoFactory.WithRarityIcon(weapon, RarityType.RARE, rareGrid, null);

        Assert.AreSame(rareGrid, ItemVisuals.GetSlotIcon(weapon, null, RarityType.RARE));
        Assert.AreSame(basic, ItemVisuals.GetSlotIcon(weapon, null, RarityType.COMMON));
    }

    [Test]
    public void 아이템_등급의_SlotIcon이_격자용보다_먼저_쓰인다()
    {
        Sprite grid = NewSprite(), slot = NewSprite();
        WeaponItemSO weapon = NewWeapon();
        TestSoFactory.WithRarityIcon(weapon, RarityType.COMMON, grid, slot);

        Assert.AreSame(slot, ItemVisuals.GetSlotIcon(weapon, null, RarityType.COMMON));
        Assert.AreSame(grid, ItemVisuals.GetIcon(weapon, null, RarityType.COMMON));
    }

    [Test]
    public void 세대_외형의_SlotIcon이_아이템_SlotIcon보다_우선한다()
    {
        GenerationSO gen2 = NewGeneration(2);
        Sprite dataSlot = NewSprite(), variantSlot = NewSprite();
        WeaponItemSO weapon = NewWeapon();
        TestSoFactory.WithRarityIcon(weapon, RarityType.EPIC, NewSprite(), dataSlot);
        TestSoFactory.WithVariant(weapon, gen2, NewSprite(), RarityType.EPIC, NewSprite(), variantSlot);

        Assert.AreSame(variantSlot, ItemVisuals.GetSlotIcon(weapon, gen2, RarityType.EPIC));
        Assert.AreSame(dataSlot, ItemVisuals.GetSlotIcon(weapon, null, RarityType.EPIC));
    }

    [Test]
    public void 세대_외형에_SlotIcon이_없으면_다른_세대의_SlotIcon보다_그_외형의_격자용을_쓴다()
    {
        GenerationSO gen2 = NewGeneration(2);
        Sprite variantGrid = NewSprite(), variantIcon = NewSprite();
        WeaponItemSO withGrid = NewWeapon();
        TestSoFactory.WithRarityIcon(withGrid, RarityType.RARE, NewSprite(), NewSprite());
        TestSoFactory.WithVariant(withGrid, gen2, NewSprite(), RarityType.RARE, variantGrid, null);
        WeaponItemSO iconOnly = NewWeapon();
        TestSoFactory.WithRarityIcon(iconOnly, RarityType.RARE, NewSprite(), NewSprite());
        TestSoFactory.WithVariant(iconOnly, gen2, variantIcon);

        Assert.AreSame(variantGrid, ItemVisuals.GetSlotIcon(withGrid, gen2, RarityType.RARE));
        Assert.AreSame(variantIcon, ItemVisuals.GetSlotIcon(iconOnly, gen2, RarityType.RARE));
    }
}
