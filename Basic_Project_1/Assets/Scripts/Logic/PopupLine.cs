//아이템 팝업의 한 줄. 종류(색), 모양(크기·배치), 왼쪽 문장, 값(값 색으로 따로 칠함)과 값 뒤에 붙는 글.
//TITLE·SUBTITLE은 값을 오른쪽 끝에, STAT은 값을 고정 열에, BODY는 문장 바로 뒤에 값·뒷글을 잇는다.
public readonly struct PopupLine
{
    public PopupLineType Type { get; }
    public string Text { get; }
    public PopupLineStyle Style { get; }
    public string Value { get; }
    public PopupLineType ValueType { get; }
    public string Suffix { get; }

    //테스트·평문 표시용. 문장과 값을 이은 글(오른쪽·열 값은 공백 하나로 구분)
    public string PlainText
    {
        get
        {
            if (string.IsNullOrEmpty(Value) && string.IsNullOrEmpty(Suffix)) return Text ?? string.Empty;

            string gap = Style == PopupLineStyle.BODY ? string.Empty : " ";
            return $"{Text}{gap}{Value}{Suffix}";
        }
    }

    public PopupLine(PopupLineType type, string text, PopupLineStyle style = PopupLineStyle.BODY, string value = null,
        PopupLineType valueType = PopupLineType.INFO, string suffix = null)
    {
        Type = type;
        Text = text;
        Style = style;
        Value = value;
        ValueType = valueType;
        Suffix = suffix;
    }
}
