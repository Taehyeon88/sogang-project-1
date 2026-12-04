//레벨업 계산(순수 함수). 경험치를 더해 필요 경험치를 채울 때마다 레벨을 올리고, 레벨 상한에 닿으면 남은 경험치를 버린다.
public static class ItemLeveling
{
    public static LevelProgress AddExp(GenerationSO generation, int level, int exp, int amount)
    {
        if (generation == null) return new LevelProgress(level, exp);
        if (level >= generation.LevelCap) return new LevelProgress(generation.LevelCap, 0);

        exp += amount;
        while (level < generation.LevelCap)
        {
            int index = level - generation.StartLevel;
            if (index < 0 || index >= generation.ExpToNext.Count) break;

            int need = generation.ExpToNext[index];
            if (exp < need) break;

            exp -= need;
            level++;
        }

        if (level >= generation.LevelCap) exp = 0;
        return new LevelProgress(level, exp);
    }

    //다음 레벨까지 필요한 경험치. 상한이거나 표에 없으면 0
    public static int GetExpToNext(GenerationSO generation, int level)
    {
        if (generation == null || level >= generation.LevelCap) return 0;

        int index = level - generation.StartLevel;
        return index >= 0 && index < generation.ExpToNext.Count ? generation.ExpToNext[index] : 0;
    }
}
