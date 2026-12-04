using UnityEngine;

//유물 조건 판정(순수 함수). 배치 조건(회전 불가·맨 아래 줄)은 배치 가능 여부를, 발동 조건(벽·고립)은 표식 유효 여부를 정한다. 벽 = 격자 가장자리.
public static class RelicRules
{
    //Publics
    //유물이 아니면 항상 허용. cells는 회전·위치가 적용된 점유 셀
    public static bool IsPlacementAllowed(ItemDataSO data, Vector2Int[] cells, int rotation)
    {
        if (!(data is RelicItemSO relic)) return true;
        if (relic.RotationLocked && ItemShape.NormalizeRotation(rotation) != 0) return false;

        if (relic.Placement == RelicPlacementType.BOTTOM_ROW)
        {
            int minY = int.MaxValue;
            foreach (Vector2Int cell in cells) minY = Mathf.Min(minY, cell.y);
            if (minY != 0) return false;
        }
        return true;
    }

    //유물이 아니면 항상 true. 다른 아이템 판정은 grid 기준이며 item 자신은 격자에 없어도 된다(드래그 후보)
    public static bool IsActive(GridModel grid, PlacedItem item)
    {
        if (!(item.Data is RelicItemSO relic)) return true;

        Vector2Int[] cells = item.GetOccupiedCells();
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
    private static bool TouchesWall(GridModel grid, Vector2Int[] cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (cell.x == 0 || cell.y == 0 || cell.x == grid.Width - 1 || cell.y == grid.Height - 1) return true;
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
