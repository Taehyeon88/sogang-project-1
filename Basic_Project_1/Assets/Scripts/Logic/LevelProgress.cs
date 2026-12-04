//레벨·경험치 한 쌍. 경험치를 더한 결과로 쓰인다.
public readonly struct LevelProgress
{
    public int Level { get; }
    public int Exp { get; }

    public LevelProgress(int level, int exp)
    {
        Level = level;
        Exp = exp;
    }
}
