using UnityEngine;

//토스트 문구 생성기. 획득 결과를 한글 알림 문구로 바꾼다(받침에 맞춰 을/를을 고르고, 한글이 아니면 을(를)).
public static class ToastMessages
{
    //Publics
    //이름은 등급 색 태그로 감싼다(표가 없거나 아이템이 없으면 흰색). 조사는 태그 밖에서 원래 이름 기준으로 고른다
    public static string Acquired(AcquireResult result, RarityTableSO rarityTable = null)
    {
        string name = GetName(result.Item?.Data);
        Color color = result.Item != null ? RarityLookup.GetColor(rarityTable, result.Item.Rarity, Color.white) : Color.white;
        string colored = $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{name}</color>";
        switch (result.Outcome)
        {
            case AcquireOutcomeType.PLACED:
            case AcquireOutcomeType.TRAY: return $"{colored} 획득!";
            case AcquireOutcomeType.DISPLACED: return $"{colored} → 창고";
            default: return $"창고가 가득 차 {colored}{ObjectParticle(name)} 얻지 못했습니다";
        }
    }

    public static string ObjectParticle(string word)
    {
        if (string.IsNullOrEmpty(word)) return "을(를)";

        char last = word[word.Length - 1];
        if (last < 0xAC00 || last > 0xD7A3) return "을(를)";
        return (last - 0xAC00) % 28 != 0 ? "을" : "를";
    }

    //Privates
    private static string GetName(ItemDataSO item)
    {
        if (item == null) return "?";
        return string.IsNullOrEmpty(item.DisplayName) ? item.Id : item.DisplayName;
    }
}
