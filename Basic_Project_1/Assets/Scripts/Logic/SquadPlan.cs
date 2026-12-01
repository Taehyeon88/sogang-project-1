using System.Collections.Generic;

//부대 재구성 계획. 제거할 유닛, 새로 만들 유닛, 유지하며 갱신할 유닛을 담는 읽기 전용 결과.
public class SquadPlan
{
    public IReadOnlyList<SquadMember> Removals { get; }
    public IReadOnlyList<SquadSpawn> Spawns { get; }
    public IReadOnlyList<SquadUpdate> Updates { get; }

    public SquadPlan(IReadOnlyList<SquadMember> removals, IReadOnlyList<SquadSpawn> spawns, IReadOnlyList<SquadUpdate> updates)
    {
        Removals = removals;
        Spawns = spawns;
        Updates = updates;
    }
}
