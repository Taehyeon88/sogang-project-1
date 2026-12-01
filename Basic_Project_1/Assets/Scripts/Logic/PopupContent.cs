using System.Collections.Generic;

//아이템 팝업의 내용. 위에서 아래로 그릴 줄 목록과 머리말 색을 정할 희귀도(읽기 전용).
public class PopupContent
{
    public IReadOnlyList<PopupLine> Lines { get; }
    public RarityType Rarity { get; }

    public PopupContent(IReadOnlyList<PopupLine> lines, RarityType rarity = RarityType.COMMON)
    {
        Lines = lines;
        Rarity = rarity;
    }
}
