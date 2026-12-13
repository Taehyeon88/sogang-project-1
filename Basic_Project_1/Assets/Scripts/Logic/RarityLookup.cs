using UnityEngine;

//등급 조회(순수 함수). 등급 표에서 열린 추가 수치 줄 수·등급 색·강화 재료 보너스·유물/지원 판매가·유물 분해 조각 수·드랍 빛기둥을 찾고, 등급을 굴릴 수 있는 아이템인지 판정한다.
public static class RarityLookup
{
    //Publics
    //표가 없거나 등급 행이 없으면 0줄
    public static int GetUnlockedLines(RarityTableSO table, RarityType rarity)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.UnlockedLines : 0;
    }

    //강화 재료 등급 보너스(%p). 표가 없거나 등급 행이 없으면 0
    public static float GetEnhanceBonus(RarityTableSO table, RarityType rarity)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.EnhanceBonus : 0f;
    }

    //유물·지원 아이템의 등급별 판매가. 표가 없거나 등급 행이 없으면 0
    public static int GetSellPrice(RarityTableSO table, RarityType rarity)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.SellPrice : 0;
    }

    //유물 분해 시 얻는 조각 수. 표가 없거나 등급 행이 없으면 0
    public static int GetDismantleFragments(RarityTableSO table, RarityType rarity)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.DismantleFragments : 0;
    }

    public static Color GetColor(RarityTableSO table, RarityType rarity, Color fallback)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.TileColor : fallback;
    }

    //바닥 드랍 빛기둥 클립. 표가 없거나 등급 행이 없거나 비어 있으면 null
    public static VfxClipSO GetDropBeam(RarityTableSO table, RarityType rarity)
    {
        RarityEntry entry = Find(table, rarity);
        return entry != null ? entry.DropBeam : null;
    }

    //추가 수치 줄이 있는 무기와 등급 버프 가산이 있는 지원 아이템만 등급을 굴린다(나머지는 일반 고정)
    public static bool CanHaveRarity(ItemDataSO item)
    {
        switch (item)
        {
            case WeaponItemSO weapon: return weapon.RarityLines.Count > 0;
            case SupportItemSO support: return support.RarityBuffBonus.Count > 0;
            default: return false;
        }
    }

    public static string GetName(RarityType rarity)
    {
        switch (rarity)
        {
            case RarityType.COMMON: return "일반";
            case RarityType.UNCOMMON: return "고급";
            case RarityType.RARE: return "희귀";
            case RarityType.EPIC: return "에픽";
            default: return "전설";
        }
    }

    //Privates
    private static RarityEntry Find(RarityTableSO table, RarityType rarity)
    {
        if (table == null) return null;

        foreach (RarityEntry entry in table.Entries)
        {
            if (entry != null && entry.Rarity == rarity) return entry;
        }
        return null;
    }
}
