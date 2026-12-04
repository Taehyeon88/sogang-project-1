using System;
using UnityEngine;

//스테이지 안의 웨이브 한 개. 등장할 적(외형·이름)과 마리 수, 마리당 체력·방어력을 정한다. 같은 적이라도 스테이지·웨이브마다 체력·방어력이 다르므로 적 SO가 아니라 여기에 둔다.
[Serializable]
public class WaveSpec
{
    [field: SerializeField, Tooltip("이 웨이브에 등장하는 적(외형·이름)")] public EnemyDataSO Enemy { get; private set; }
    [field: SerializeField, Min(1), Tooltip("등장하는 적 마리 수")] public int Count { get; private set; } = 1;
    [field: SerializeField, Min(1f), Tooltip("적 한 마리의 최대 체력")] public float MaxHP { get; private set; } = 1f;
    [field: SerializeField, Min(0f), Tooltip("적 한 마리의 방어력")] public float Defense { get; private set; }

    public WaveSpec() { }

    public WaveSpec(EnemyDataSO enemy, int count, float maxHP, float defense)
    {
        Enemy = enemy;
        Count = count;
        MaxHP = maxHP;
        Defense = defense;
    }
}
