//강화·판매 문구 생성기. 강화 창의 불가 사유 줄, 판매 확인 문구, 결과 토스트 문구를 만든다.
public static class EnhanceMessages
{
    //Publics
    //강화 버튼을 누를 수 없는 사유. OK면 빈 문자열
    public static string GetReason(EnhanceCheckType check)
    {
        switch (check)
        {
            case EnhanceCheckType.NO_TARGET: return "강화할 무기를 올려 주세요";
            case EnhanceCheckType.NOT_ENHANCEABLE: return "강화할 수 없는 아이템입니다";
            case EnhanceCheckType.MAX_LEVEL: return "최대 강화 단계입니다";
            case EnhanceCheckType.NO_MATERIAL: return "재료 무기를 올려 주세요";
            case EnhanceCheckType.SAME_ITEM: return "대상과 다른 무기가 필요합니다";
            case EnhanceCheckType.MATERIAL_MISMATCH: return "같은 세대·같은 종류 무기가 필요합니다";
            case EnhanceCheckType.NOT_ENOUGH_GOLD: return "골드가 부족합니다";
            default: return string.Empty;
        }
    }

    public static string SellConfirm(ItemInstance item, int price)
    {
        string name = ItemVisuals.GetLabel(item);
        return $"{name}{ToastMessages.ObjectParticle(name)} {price}골드에 팔까요?";
    }

    public static string Enhanced(ItemInstance item, bool success)
    {
        string name = item != null && item.Data != null ? item.Data.DisplayName : "?";
        return success ? $"강화 성공 {name} +{item.EnhanceLevel}" : "강화 실패 — 재료와 골드가 소모되었습니다";
    }

    public static string Sold(int price)
    {
        return $"판매 +{price}골드";
    }
}
