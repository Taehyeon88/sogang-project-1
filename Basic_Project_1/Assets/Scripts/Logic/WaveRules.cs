//웨이브 판정 규칙. 순수 함수.
public static class WaveRules
{
    //보스 등급 적이 나오는 웨이브인지(적 SO가 비어 있으면 아님)
    public static bool IsBoss(WaveSpec wave)
    {
        return wave != null && wave.Enemy != null && wave.Enemy.Tier == EnemyTierType.BOSS;
    }
}
