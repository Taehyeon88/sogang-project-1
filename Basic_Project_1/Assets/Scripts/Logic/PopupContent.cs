using System.Collections.Generic;
using UnityEngine;

//아이템 팝업의 내용. 위에서 아래로 그릴 줄 목록과 머리말의 등급·등급 색, (유물만) 미니 격자, (무기만) 옆 보조 상자 목록(읽기 전용).
public class PopupContent
{
    public IReadOnlyList<PopupLine> Lines { get; }
    public RarityType Rarity { get; }
    public Color HeadColor { get; }
    public PopupMiniGrid MiniGrid { get; }
    public IReadOnlyList<PopupSideNote> SideNotes { get; }

    public PopupContent(IReadOnlyList<PopupLine> lines, RarityType rarity = RarityType.COMMON, Color? headColor = null, PopupMiniGrid miniGrid = null,
        IReadOnlyList<PopupSideNote> sideNotes = null)
    {
        SideNotes = sideNotes ?? System.Array.Empty<PopupSideNote>();
        Lines = lines;
        Rarity = rarity;
        HeadColor = headColor ?? Color.white;
        MiniGrid = miniGrid;
    }
}
