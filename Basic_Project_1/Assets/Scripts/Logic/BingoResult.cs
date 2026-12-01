using System.Collections.Generic;

//빙고 판정 결과. 완성된 줄 목록과 그 줄 수에 따른 전체 버프를 가진다.
public class BingoResult
{
    public IReadOnlyList<BingoLine> Lines { get; }
    public IReadOnlyList<StatBuff> Buffs { get; }
    public int Count => Lines.Count;

    public BingoResult(IReadOnlyList<BingoLine> lines, IReadOnlyList<StatBuff> buffs)
    {
        Lines = lines;
        Buffs = buffs;
    }
}
