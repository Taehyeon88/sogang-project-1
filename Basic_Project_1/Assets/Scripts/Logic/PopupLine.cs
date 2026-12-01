//아이템 팝업의 한 줄. 종류(색을 결정)와 문장.
public readonly struct PopupLine
{
    public PopupLineType Type { get; }
    public string Text { get; }

    public PopupLine(PopupLineType type, string text)
    {
        Type = type;
        Text = text;
    }
}
