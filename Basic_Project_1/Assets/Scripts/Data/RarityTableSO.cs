using System.Collections.Generic;
using UnityEngine;

//등급 표 데이터. 등급별로 열리는 추가 수치 줄 수와 등급 색을 한곳에 모은다(드랍 확률은 DropTableSO.RarityWeights).
[CreateAssetMenu(menuName = "Data/RarityTable")]
public class RarityTableSO : ScriptableObject
{
    [field: SerializeField] public List<RarityEntry> Entries { get; private set; } = new();
}
