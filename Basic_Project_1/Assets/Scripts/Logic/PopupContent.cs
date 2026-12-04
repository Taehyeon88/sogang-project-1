using System.Collections.Generic;
using UnityEngine;

//아이템 팝업의 내용. 위에서 아래로 그릴 줄 목록과 머리말의 등급·등급 색(읽기 전용).
public class PopupContent
{
    public IReadOnlyList<PopupLine> Lines { get; }
    public RarityType Rarity { get; }
    public Color HeadColor { get; }

    public PopupContent(IReadOnlyList<PopupLine> lines, RarityType rarity = RarityType.COMMON, Color? headColor = null)
    {
        Lines = lines;
        Rarity = rarity;
        HeadColor = headColor ?? Color.white;
    }
}
