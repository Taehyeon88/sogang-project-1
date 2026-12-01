//부대의 유닛 한 명. 전투 개체와 그 유닛을 만든 무기(PlacedItem.InstanceId)를 묶는다. 부대 재구성의 입력 단위.
public readonly struct SquadMember
{
    public CombatActor Actor { get; }
    public int WeaponInstanceId { get; }

    public SquadMember(CombatActor actor, int weaponInstanceId)
    {
        Actor = actor;
        WeaponInstanceId = weaponInstanceId;
    }
}
