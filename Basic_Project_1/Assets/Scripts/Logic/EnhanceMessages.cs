//강화·판매 문구 생성기. 강화 창 재료 경고, 판매·분해 확인 문구와 결과 토스트 문구를 만든다.
public static class EnhanceMessages
{
    //Publics
    //재료의 세대·종류가 대상과 다를 때 강화 창에 띄우는 경고
    public static string MaterialMismatch()
    {
        return "재료는 세대와 종류가 같은 무기여야 합니다";
    }

    public static string SellConfirm(ItemInstance item, int price)
    {
        string name = ItemVisuals.GetLabel(item);
        return $"{name}{ToastMessages.ObjectParticle(name)} {price}G에 팔까요?";
    }

    public static string DismantleConfirm(ItemInstance item, int amount)
    {
        string name = ItemVisuals.GetLabel(item);
        return $"{name}{ToastMessages.ObjectParticle(name)} 분해해 조각 {amount}개를 얻을까요?";
    }

    public static string Enhanced(ItemInstance item, bool success)
    {
        string name = item != null && item.Data != null ? item.Data.DisplayName : "?";
        return success ? $"강화 성공 {name} +{item.EnhanceLevel}" : "강화 실패 — 재료와 골드가 소모되었습니다";
    }

    public static string Sold(int price)
    {
        return $"판매 +{price}G";
    }

    public static string Dismantled(int amount)
    {
        return $"분해 +{amount}조각";
    }
}
