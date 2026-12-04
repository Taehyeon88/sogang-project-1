using System;
using UnityEngine;

//시작 배치 한 항목. 어떤 아이템을 어느 위치·회전·세대(무기만)·등급으로 격자에 놓을지 정의한다. 레벨은 세대 시작 레벨.
[Serializable]
public class StartingPlacement
{
    [field: SerializeField, Tooltip("미리 놓을 아이템")] public ItemDataSO Item { get; private set; }
    [field: SerializeField, Tooltip("아이템 기준점(회전 후 모양의 왼쪽 아래)이 놓일 격자 좌표")] public Vector2Int Position { get; private set; }
    [field: SerializeField, Tooltip("회전 단계(0~3, 시계 방향 90°씩). 0·2 = 세로, 1·3 = 가로")] public int Rotation { get; private set; }
    [field: SerializeField, Tooltip("아이템의 세대(무기만 의미 있음). 레벨은 그 세대의 시작 레벨")] public GenerationSO Generation { get; private set; }
    [field: SerializeField, Tooltip("아이템 등급")] public RarityType Rarity { get; private set; }

    public StartingPlacement() { }

    public StartingPlacement(ItemDataSO item, Vector2Int position, int rotation)
    {
        Item = item;
        Position = position;
        Rotation = rotation;
    }
}
