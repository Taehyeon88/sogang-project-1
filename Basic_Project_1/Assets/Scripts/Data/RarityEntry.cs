using System;
using UnityEngine;

//등급 표의 한 행. 이 등급에서 열리는 추가 수치 줄 수, 격자·대기 칸·드랍 아이콘·팝업에 쓰는 등급 색, 이 등급 무기를 강화 재료로 쓸 때의 성공률 보너스(%p), 이 등급 유물·지원 아이템의 판매가, 이 등급 유물을 분해할 때 얻는 조각 수, 바닥 드랍에 재생하는 빛기둥.
[Serializable]
public class RarityEntry
{
    [field: SerializeField, Tooltip("이 행이 정의하는 등급")] public RarityType Rarity { get; private set; }
    [field: SerializeField, Min(0), Tooltip("이 등급에서 열리는 추가 수치 줄 수(무기 RarityLines, 지원 RarityBuffBonus의 앞에서부터)")] public int UnlockedLines { get; private set; }
    [field: SerializeField, Tooltip("격자·대기 칸, 드랍 아이콘, 팝업에 쓰는 등급 색")] public Color TileColor { get; private set; } = Color.white;
    [field: SerializeField, Min(0f), Tooltip("이 등급 무기를 강화 재료로 쓸 때 성공률에 더해지는 값(%p)")] public float EnhanceBonus { get; private set; }
    [field: SerializeField, Min(0), Tooltip("이 등급 유물·지원 아이템의 판매가(골드). 0 = 판매 불가. 무기 판매가는 세대 표(GenerationSO)를 쓴다")] public int SellPrice { get; private set; }

    [field: SerializeField, Min(0), Tooltip("이 등급 유물을 분해할 때 얻는 유물 조각 수. 0 = 분해 불가")] public int DismantleFragments { get; private set; }
    [field: SerializeField, Tooltip("드랍이 바닥에 있는 동안 재생하는 빛기둥(등급별)")] public VfxClipSO DropBeam { get; private set; }

    public RarityEntry() { }

    public RarityEntry(RarityType rarity, int unlockedLines, Color tileColor)
    {
        Rarity = rarity;
        UnlockedLines = unlockedLines;
        TileColor = tileColor;
    }
}
