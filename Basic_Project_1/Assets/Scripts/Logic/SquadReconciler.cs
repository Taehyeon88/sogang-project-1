using System.Collections.Generic;

//부대 재구성 계산기. 현재 유닛과 목표 시너지 결과를 비교해 제거·생성·유지 계획을 만든다: 인원 그대로면 유지, 늘면 생성, 줄면 체력이 낮은 유닛부터 제거(동률은 나중 유닛 먼저).
public static class SquadReconciler
{
    public static SquadPlan Reconcile(IReadOnlyList<SquadMember> current, SynergyResult target)
    {
        List<SquadMember> removals = new();
        List<SquadSpawn> spawns = new();
        List<SquadUpdate> updates = new();
        HashSet<int> targetIds = new();

        foreach (WeaponSynergy synergy in target.Weapons)
        {
            int weaponId = synergy.Weapon.InstanceId;
            targetIds.Add(weaponId);

            List<SquadMember> members = GetMembers(current, weaponId);
            int desired = synergy.Headcount;

            while (members.Count > desired)
            {
                int index = FindLowestHpIndex(members);
                removals.Add(members[index]);
                members.RemoveAt(index);
            }

            foreach (SquadMember member in members)
            {
                bool changed = !member.Actor.HasStats(synergy.FinalStats, synergy.DamageMultiplier, synergy.TargetCount);
                updates.Add(new SquadUpdate(member, synergy, changed));
            }

            if (members.Count < desired) spawns.Add(new SquadSpawn(synergy, desired - members.Count));
        }

        foreach (SquadMember member in current)
        {
            if (!targetIds.Contains(member.WeaponInstanceId)) removals.Add(member);
        }

        return new SquadPlan(removals, spawns, updates);
    }

    //Privates
    private static List<SquadMember> GetMembers(IReadOnlyList<SquadMember> current, int weaponId)
    {
        List<SquadMember> members = new();
        foreach (SquadMember member in current)
        {
            if (member.WeaponInstanceId == weaponId) members.Add(member);
        }
        return members;
    }

    //체력이 가장 낮은 유닛의 인덱스. 동률이면 목록에서 더 뒤(나중에 만든) 유닛
    private static int FindLowestHpIndex(List<SquadMember> members)
    {
        int best = members.Count - 1;
        for (int i = members.Count - 2; i >= 0; i--)
        {
            if (members[i].Actor.HP < members[best].Actor.HP) best = i;
        }
        return best;
    }
}
