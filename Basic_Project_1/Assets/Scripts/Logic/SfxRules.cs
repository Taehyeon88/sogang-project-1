using UnityEngine;

//효과음 순수 규칙. 아이템 종류 → 재질, 빙고 줄 수 → 피치, 쿨다운 판정, 창 포커스·백그라운드 설정에 따른 실제 볼륨을 계산한다.
public static class SfxRules
{
    public static SfxMaterialType MaterialOf(ItemCategoryType category)
    {
        switch (category)
        {
            case ItemCategoryType.WEAPON: return SfxMaterialType.METAL;
            case ItemCategoryType.RELIC: return SfxMaterialType.STONE;
            default: return SfxMaterialType.WOOD;
        }
    }

    //1줄 1.0, 한 줄 늘 때마다 +step. 줄 수가 0 이하면 1.0
    public static float BingoPitch(int lines, float step)
    {
        if (lines <= 1) return 1f;
        return 1f + (lines - 1) * Mathf.Max(0f, step);
    }

    public static bool IsOffCooldown(float lastTime, float now, float cooldown)
    {
        return now - lastTime >= cooldown;
    }

    //볼륨은 0~1로 맞추고, 창에 포커스가 없고 백그라운드 재생이 꺼져 있으면 0
    public static float EffectiveVolume(float volume, bool backgroundOn, bool focused)
    {
        if (!focused && !backgroundOn) return 0f;
        return Mathf.Clamp01(volume);
    }
}
