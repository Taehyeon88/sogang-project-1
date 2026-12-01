using UnityEngine;

//자동 배치기. 기존 배치를 건드리지 않고 빈칸에서 첫 위치를 찾는다: 회전 0°→90°→180°→270° 순, 각 회전에서 왼쪽 아래부터 행 우선(→, ↑).
public static class AutoPlacer
{
    public static bool TryFind(GridModel grid, ItemShape shape, out AutoPlacement placement)
    {
        for (int rotation = 0; rotation < 4; rotation++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector2Int position = new(x, y);
                    if (!grid.CanPlace(shape, position, rotation)) continue;

                    placement = new AutoPlacement(position, rotation);
                    return true;
                }
            }
        }

        placement = default;
        return false;
    }
}
