using System.Collections.Generic;
using UnityEngine;

//드랍 테이블 데이터. 스테이지 구간별 드랍 확률(미드랍 시 증가분 포함)·개수, 종류 가중치, 아이템 등급 가중치, 드랍 풀을 정의한다. 굴림 규칙은 DropRoller가 처리한다.
[CreateAssetMenu(menuName = "Data/DropTable")]
public class DropTableSO : ScriptableObject
{
    [Header("드랍 여부·개수 (확률 = 기본 + 증가분 × 연속 미드랍 횟수)")]
    [field: SerializeField, Range(0f, 1f), Tooltip("웨이브 클리어 시 드랍이 나올 기본 확률(0~1)")] public float DropChance { get; private set; } = 0.3f;
    [field: SerializeField, Range(0f, 1f), Tooltip("드랍이 안 나올 때마다 다음 드랍 확률에 더해지는 값(0~1). 확률 = 기본 + 증가분 × 연속 미드랍 횟수")] public float ChanceIncrease { get; private set; }
    [field: SerializeField, Min(1), Tooltip("드랍이 나올 때 뽑는 아이템 개수")] public int Rolls { get; private set; } = 1;

    [Header("가중치 (순서: 종류 = 무기, 유물, 지원 / 등급 = 일반, 희귀, 에픽)")]
    [field: SerializeField, Tooltip("아이템 종류 가중치. 순서: 무기, 유물, 지원")] public List<float> CategoryWeights { get; private set; } = new() { 45f, 35f, 20f };
    [field: SerializeField, Tooltip("아이템 등급 가중치. 순서: 일반, 희귀, 에픽 (유물은 굴리지 않고 SO에 고정된 등급을 쓴다)")] public List<float> RarityWeights { get; private set; } = new() { 70f, 25f, 5f };

    [Header("드랍 풀")]
    [field: SerializeField, Tooltip("이 테이블에서 드랍될 수 있는 아이템과 가중치 목록")] public List<DropPoolEntry> Pool { get; private set; } = new();
}
