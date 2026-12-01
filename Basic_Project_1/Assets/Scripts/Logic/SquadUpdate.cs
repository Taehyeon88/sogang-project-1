//부대 재구성 결과 중 "유지할 유닛". 어떤 유닛이 어떤 시너지 결과를 받는지, 스탯이 실제로 바뀌었는지(갱신·발광 대상인지) 담는다.
public readonly struct SquadUpdate
{
    public SquadMember Member { get; }
    public WeaponSynergy Synergy { get; }
    public bool StatsChanged { get; }

    public SquadUpdate(SquadMember member, WeaponSynergy synergy, bool statsChanged)
    {
        Member = member;
        Synergy = synergy;
        StatsChanged = statsChanged;
    }
}
