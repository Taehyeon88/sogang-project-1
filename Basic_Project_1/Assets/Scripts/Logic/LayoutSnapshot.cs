//레이아웃 스냅샷. 배치가 바뀔 때마다 발행되는 읽기 전용 데이터(격자 복제본 + 시너지 + 빙고 결과).
public class LayoutSnapshot
{
    public GridModel Grid { get; }
    public SynergyResult Synergy { get; }
    public BingoResult Bingo { get; }

    public LayoutSnapshot(GridModel grid, SynergyResult synergy, BingoResult bingo)
    {
        Grid = grid;
        Synergy = synergy;
        Bingo = bingo;
    }
}
