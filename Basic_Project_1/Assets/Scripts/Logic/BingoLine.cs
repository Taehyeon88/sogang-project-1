using System.Collections.Generic;
using UnityEngine;

//완성된 빙고 줄 하나. 종류·번호와 줄을 이루는 셀 목록(줄 하이라이트 연출용)을 가진다.
public class BingoLine
{
    public BingoLineType Type { get; }
    public int Index { get; }
    public IReadOnlyList<Vector2Int> Cells { get; }

    public BingoLine(BingoLineType type, int index, IReadOnlyList<Vector2Int> cells)
    {
        Type = type;
        Index = index;
        Cells = cells;
    }
}
