using System.Collections.Generic;
using UnityEngine;

//웨이브 데이터. 한 번에 등장하는 적 목록과 배치 간격을 정의한다.
[CreateAssetMenu(menuName = "Data/Wave")]
public class WaveDataSO : ScriptableObject
{
    [field: SerializeField] public List<EnemyDataSO> Enemies { get; private set; } = new();
    [field: SerializeField] public float SpawnSpacing { get; private set; } = 1.2f;
}
