using UnityEngine;

//아이템 외형 조회(순수 함수). 무기는 개체 세대에 맞는 세대별 아이콘을, 없으면 아이템 기본 아이콘을 돌려준다.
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
}
