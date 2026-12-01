//무기 한 개의 인원 변화(배치 전 → 후). 드래그 미리보기가 "활 3 → 2 (-1)"을 표시하는 데 쓴다.
public readonly struct HeadcountChange
{
    public PlacedItem Weapon { get; }
    public int Before { get; }
    public int After { get; }
    public int Delta => After - Before;

    public HeadcountChange(PlacedItem weapon, int before, int after)
    {
        Weapon = weapon;
        Before = before;
        After = after;
    }
}
