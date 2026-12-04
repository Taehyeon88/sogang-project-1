//토스트 문구 생성기. 획득 결과를 한글 알림 문구로 바꾼다(받침에 맞춰 을/를을 고르고, 한글이 아니면 을(를)).
public static class ToastMessages
{
    //Publics
    public static string Acquired(AcquireResult result)
    {
        string name = GetName(result.Item?.Data);
        switch (result.Outcome)
        {
            case AcquireOutcomeType.PLACED: return $"+ {name} 획득 (자동 배치)";
            case AcquireOutcomeType.TRAY: return $"{name} → 대기 슬롯";
            default: return $"대기 슬롯이 가득 차 {name}{ObjectParticle(name)} 버렸습니다";
        }
    }

    public static string Discarded(ItemDataSO item)
    {
        string name = GetName(item);
        return $"{name}{ObjectParticle(name)} 버렸습니다";
    }

    public static string DiscardConfirm(ItemDataSO item)
    {
        string name = GetName(item);
        return $"{name}{ObjectParticle(name)} 버릴까요?";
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
