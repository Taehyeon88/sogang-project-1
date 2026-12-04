using System;
using UnityEngine;

//시작 배치 한 항목. 어떤 아이템을 어느 위치·회전·세대(무기만)·등급으로 격자에 놓을지 정의한다. 레벨은 세대 시작 레벨.
[Serializable]
public class StartingPlacement
{
    [field: SerializeField] public ItemDataSO Item { get; private set; }
    [field: SerializeField] public Vector2Int Position { get; private set; }
    [field: SerializeField] public int Rotation { get; private set; }
    [field: SerializeField] public GenerationSO Generation { get; private set; }
    [field: SerializeField] public RarityType Rarity { get; private set; }

    public StartingPlacement() { }

    public StartingPlacement(ItemDataSO item, Vector2Int position, int rotation)
    {
        Item = item;
        Position = position;
        Rotation = rotation;
    }
}
