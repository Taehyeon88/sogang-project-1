using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

//아이템 외형 조회(순수 함수). 개체의 세대·등급에 맞는 아이콘을 돌려준다: 격자용(블록 사각 영역 비율)과 한 칸용(창고·강화 칸·필드 드랍)을 구분한다.
//칸 라벨(이름 + 강화 단계)과 무기 세대에 맞는 유닛 Spine 스켈레톤도 고른다.
public static class ItemVisuals
{
    //격자용: 세대 외형의 등급 GridIcon -> 그 외형의 Icon -> 아이템의 등급 GridIcon -> 아이템 Icon. null은 건너뛴다
    public static Sprite GetIcon(ItemDataSO data, GenerationSO generation, RarityType rarity)
    {
        if (data == null) return null;

        GenerationVariant variant = FindVariant(data, generation);
        if (variant != null)
        {
            Sprite grid = FindRarityIcon(variant.RarityIcons, rarity)?.GridIcon;
            if (grid != null) return grid;
            if (variant.Icon != null) return variant.Icon;
        }

        Sprite dataGrid = FindRarityIcon(data.RarityIcons, rarity)?.GridIcon;
        return dataGrid != null ? dataGrid : data.Icon;
    }

    //한 칸용: 세대 외형의 등급 SlotIcon -> 그 외형의 격자용(등급 GridIcon, Icon) -> 아이템의 등급 SlotIcon -> 없으면 격자용 결과.
    //세대 외형이 있으면 다른 세대(기본) 그림보다 그 세대 그림을 먼저 쓴다
    public static Sprite GetSlotIcon(ItemDataSO data, GenerationSO generation, RarityType rarity)
    {
        if (data == null) return null;

        GenerationVariant variant = FindVariant(data, generation);
        if (variant != null)
        {
            RarityIcon variantIcon = FindRarityIcon(variant.RarityIcons, rarity);
            if (variantIcon != null && variantIcon.SlotIcon != null) return variantIcon.SlotIcon;
            if (variantIcon != null && variantIcon.GridIcon != null) return variantIcon.GridIcon;
            if (variant.Icon != null) return variant.Icon;
        }

        Sprite dataSlot = FindRarityIcon(data.RarityIcons, rarity)?.SlotIcon;
        return dataSlot != null ? dataSlot : GetIcon(data, generation, rarity);
    }

    //유닛 Spine 스켈레톤: 세대 외형에 스켈레톤이 있으면 그것, 없으면 직업 기본(없으면 null = 스프라이트)
    public static SkeletonDataAsset GetSkeleton(ItemDataSO data, GenerationSO generation)
    {
        if (data is not WeaponItemSO weapon) return null;

        GenerationVariant variant = FindVariant(data, generation);
        if (variant != null && variant.Skeleton != null) return variant.Skeleton;
        return weapon.UnitClass != null ? weapon.UnitClass.Skeleton : null;
    }

    //격자·대기 칸 라벨: 이름(없으면 ID) + 강화 단계(+N, 0이면 생략)
    public static string GetLabel(ItemInstance item)
    {
        if (item == null || item.Data == null) return "?";

        string name = string.IsNullOrEmpty(item.Data.DisplayName) ? item.Data.Id : item.Data.DisplayName;
        return item.EnhanceLevel > 0 ? $"{name} +{item.EnhanceLevel}" : name;
    }

    private static GenerationVariant FindVariant(ItemDataSO data, GenerationSO generation)
    {
        if (generation == null || data is not WeaponItemSO weapon) return null;

        foreach (GenerationVariant variant in weapon.Variants)
        {
            if (variant != null && variant.Generation == generation) return variant;
        }
        return null;
    }

    private static RarityIcon FindRarityIcon(List<RarityIcon> icons, RarityType rarity)
    {
        if (icons == null) return null;

        foreach (RarityIcon icon in icons)
        {
            if (icon != null && icon.Rarity == rarity) return icon;
        }
        return null;
    }
}
