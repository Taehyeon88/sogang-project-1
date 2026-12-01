using System.Collections.Generic;
using UnityEngine;

//드랍 테이블 데이터. 적 등급별 드랍 확률·개수, 종류 가중치, 희귀도 가중치, 드랍 풀을 정의한다. 굴림 규칙은 DropRoller가 처리한다.
[CreateAssetMenu(menuName = "Data/DropTable")]
public class DropTableSO : ScriptableObject
{
    [Header("드랍 여부·개수")]
    [field: SerializeField, Range(0f, 1f)] public float DropChance { get; private set; } = 0.3f;
    [field: SerializeField, Min(1)] public int Rolls { get; private set; } = 1;

    [Header("가중치 (순서: 종류 = 무기, 유물, 지원 / 희귀도 = 일반, 고급, 희귀, 전설)")]
    [field: SerializeField] public List<float> CategoryWeights { get; private set; } = new() { 45f, 35f, 20f };
    [field: SerializeField] public List<float> RarityWeights { get; private set; } = new() { 70f, 22f, 7f, 1f };

    [Header("드랍 풀")]
    [field: SerializeField] public List<DropPoolEntry> Pool { get; private set; } = new();
}
