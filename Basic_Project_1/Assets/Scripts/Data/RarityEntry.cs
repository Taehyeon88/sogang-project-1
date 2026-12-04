using System;
using UnityEngine;

//등급 표의 한 행. 이 등급에서 열리는 추가 수치 줄 수와 격자·대기 칸·드랍 아이콘·팝업에 쓰는 등급 색.
[Serializable]
public class RarityEntry
{
    [field: SerializeField] public RarityType Rarity { get; private set; }
    [field: SerializeField, Min(0)] public int UnlockedLines { get; private set; }
    [field: SerializeField] public Color TileColor { get; private set; } = Color.white;

    public RarityEntry() { }

    public RarityEntry(RarityType rarity, int unlockedLines, Color tileColor)
    {
        Rarity = rarity;
        UnlockedLines = unlockedLines;
        TileColor = tileColor;
    }
}
