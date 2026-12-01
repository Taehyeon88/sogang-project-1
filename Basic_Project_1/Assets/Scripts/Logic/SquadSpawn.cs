//부대 재구성 결과 중 "새로 만들 유닛". 어떤 무기(시너지 결과)로 몇 명을 만들지 담는다.
public readonly struct SquadSpawn
{
    public WeaponSynergy Synergy { get; }
    public int Count { get; }

    public SquadSpawn(WeaponSynergy synergy, int count)
    {
        Synergy = synergy;
        Count = count;
    }
}
