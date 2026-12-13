using System;
using UnityEngine;

//빙고 줄 하나를 감싸는 테두리 사각형 계산. 가로·세로 줄은 줄의 양 끝 칸을 한 칸 두께로 감싸고, 대각선 줄은 칸 중심을 따라 ±45° 기울인 사각형 하나(두께 한 칸, 칸 모서리는 조금 밖으로 나옴)로 만든다. 칸 중심 위치는 호출자가 넘긴다.
public static class BingoBorderLayout
{
    //Publics
    public static BorderRect Compute(BingoLine line, Func<Vector2Int, Vector2> cellCenter, float cellSize)
    {
        if (line == null || line.Cells == null || line.Cells.Count == 0) return default;

        //양 끝 칸: x가 가장 작은(같으면 y가 작은) 칸과 가장 큰(같으면 y가 큰) 칸. 줄 안 칸 순서에 의존하지 않는다
        Vector2Int first = line.Cells[0];
        Vector2Int last = line.Cells[0];
        foreach (Vector2Int cell in line.Cells)
        {
            if (cell.x < first.x || (cell.x == first.x && cell.y < first.y)) first = cell;
            if (cell.x > last.x || (cell.x == last.x && cell.y > last.y)) last = cell;
        }

        Vector2 from = cellCenter(first);
        Vector2 to = cellCenter(last);
        Vector2 center = (from + to) * 0.5f;
        Vector2 delta = to - from;

        if (line.Type == BingoLineType.DIAGONAL)
        {
            float angle = delta == Vector2.zero ? 0f : Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            return new BorderRect(center, new Vector2(delta.magnitude + cellSize, cellSize), angle);
        }

        return new BorderRect(center, new Vector2(Mathf.Abs(delta.x) + cellSize, Mathf.Abs(delta.y) + cellSize), 0f);
    }
}
