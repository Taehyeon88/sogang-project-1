using System.Collections.Generic;

//격자 전체의 시너지 계산 결과. 무기별 결과를 InstanceId 오름차순으로 보관한다.
public class SynergyResult
{
    public IReadOnlyList<WeaponSynergy> Weapons { get; }

    private readonly Dictionary<int, WeaponSynergy> byId = new();

    public SynergyResult(IReadOnlyList<WeaponSynergy> weapons)
    {
        Weapons = weapons;
        foreach (WeaponSynergy weapon in weapons)
        {
            byId.Add(weapon.Weapon.InstanceId, weapon);
        }
    }

    //Publics
    public WeaponSynergy Get(int instanceId)
    {
        return byId.TryGetValue(instanceId, out WeaponSynergy result) ? result : null;
    }
}
