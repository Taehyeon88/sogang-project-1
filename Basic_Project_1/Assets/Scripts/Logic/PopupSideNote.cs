//아이템 팝업 옆에 띄우는 보조 상자 한 개의 내용(제목·본문·활성 여부). 읽기 전용.
public class PopupSideNote
{
    public string Title { get; }
    public string Body { get; }
    public bool Active { get; }

    public PopupSideNote(string title, string body, bool active)
    {
        Title = title;
        Body = body;
        Active = active;
    }
}
