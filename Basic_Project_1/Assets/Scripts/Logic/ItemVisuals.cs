using UnityEngine;

//아이템 외형 조회(순수 함수). 무기는 개체 세대에 맞는 세대별 아이콘을, 없으면 아이템 기본 아이콘을 돌려준다. 칸 라벨(이름 + 강화 단계)도 만든다.
public static class ItemVisuals
{
    public static Sprite GetIcon(ItemDataSO data, GenerationSO generation)
    {
        if (data == null) return null;

        if (generation != null && data is WeaponItemSO weapon)
        {
            foreach (GenerationVariant variant in weapon.Variants)
            {
                if (variant != null && variant.Generation == generation && variant.Icon != null) return variant.Icon;
            }
        }
        return data.Icon;
    }

    //격자·대기 칸 라벨: 이름(없으면 ID) + 강화 단계(+N, 0이면 생략)
    public static string GetLabel(ItemInstance item)
    {
        if (item == null || item.Data == null) return "?";

        string name = string.IsNullOrEmpty(item.Data.DisplayName) ? item.Data.Id : item.Data.DisplayName;
        return item.EnhanceLevel > 0 ? $"{name} +{item.EnhanceLevel}" : name;
    }
}
