using UnityEngine;

//유물 조건 판정(순수 함수). 조건(맨 아래 줄·벽·고립)은 어겨도 배치는 되며 표식 유효 여부만 정한다. 벽 = 격자 가장자리이거나 잠긴 칸에 맞닿은 변, 맨 아래 줄 = 아래가 격자 밖이거나 잠긴 칸.
public static class RelicRules
{
    //Publics
    //유물이 아니면 항상 true. 다른 아이템 판정은 grid 기준이며 item 자신은 격자에 없어도 된다(드래그 후보)
    public static bool IsActive(GridModel grid, PlacedItem item)
    {
        if (!(item.Data is RelicItemSO relic)) return true;

        Vector2Int[] cells = item.GetOccupiedCells();
        if (relic.Placement == RelicPlacementType.BOTTOM_ROW && !TouchesBottomRow(grid, cells)) return false;

        switch (relic.Condition)
        {
            case RelicConditionType.TOUCH_WALL: return TouchesWall(grid, cells);
            case RelicConditionType.AVOID_WALL: return !TouchesWall(grid, cells);
            case RelicConditionType.ISOLATED: return !HasNearbyRelic(grid, item, cells);
            default: return true;
        }
    }

    //빙고 판정에서 빈칸으로 보는 칸인지
    public static bool IsExcludedFromBingo(GridModel grid, Vector2Int cell)
    {
        PlacedItem item = grid.GetItemAt(cell);
        return item != null && item.Data is RelicItemSO relic && relic.ExcludeFromBingo;
    }

    //Privates
    //맨 아래 줄 = 아래 칸이 격자 밖이거나 잠긴 칸
    private static bool TouchesBottomRow(GridModel grid, Vector2Int[] cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (!grid.IsUnlocked(cell + Vector2Int.down)) return true;
        }
        return false;
    }

    //벽 = 4방향 이웃 중 하나가 격자 밖이거나 잠긴 칸
    private static bool TouchesWall(GridModel grid, Vector2Int[] cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (!grid.IsUnlocked(cell + Vector2Int.left) || !grid.IsUnlocked(cell + Vector2Int.right)
                || !grid.IsUnlocked(cell + Vector2Int.down) || !grid.IsUnlocked(cell + Vector2Int.up)) return true;
        }
        return false;
    }

    //자기 칸 주변 8칸에 다른 유물이 있는지
    private static bool HasNearbyRelic(GridModel grid, PlacedItem item, Vector2Int[] cells)
    {
        foreach (Vector2Int cell in cells)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    PlacedItem other = grid.GetItemAt(cell + new Vector2Int(dx, dy));
                    if (other != null && other.InstanceId != item.InstanceId && other.Data is RelicItemSO) return true;
                }
            }
        }
        return false;
    }
}
