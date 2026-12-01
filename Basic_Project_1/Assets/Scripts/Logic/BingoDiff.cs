using System.Collections.Generic;

//빙고 줄 변화 비교. 이전 결과에 없던(종류·번호가 새로운) 줄만 골라 "새로 완성된 줄"을 구한다.
public static class BingoDiff
{
    //previous가 null이면 current의 모든 줄이 새 줄이다
    public static List<BingoLine> NewLines(IReadOnlyList<BingoLine> previous, IReadOnlyList<BingoLine> current)
    {
        HashSet<(BingoLineType, int)> known = new();
        if (previous != null)
        {
            foreach (BingoLine line in previous) known.Add((line.Type, line.Index));
        }

        List<BingoLine> result = new();
        foreach (BingoLine line in current)
        {
            if (!known.Contains((line.Type, line.Index))) result.Add(line);
        }
        return result;
    }
}
