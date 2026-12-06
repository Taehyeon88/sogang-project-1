using UnityEngine;

//효과음 라이브러리. SfxSystem이 재생할 클립(재질별 집기·놓기 변형, 단일 소리)과 재생 수치를 담는다.
[CreateAssetMenu(menuName = "Data/SfxLibrary", fileName = "SfxLibrary")]
public class SfxLibrarySO : ScriptableObject
{
    [Header("재질별 집기 (변형 중 무작위)")]
    [field: SerializeField, Tooltip("무기(금속)를 집을 때 소리 변형")] public AudioClip[] MetalPickUp { get; private set; }
    [field: SerializeField, Tooltip("유물(돌)을 집을 때 소리 변형")] public AudioClip[] StonePickUp { get; private set; }
    [field: SerializeField, Tooltip("지원 아이템(나무)을 집을 때 소리 변형")] public AudioClip[] WoodPickUp { get; private set; }

    [Header("재질별 놓기 (변형 중 무작위)")]
    [field: SerializeField, Tooltip("무기(금속)를 놓을 때 소리 변형")] public AudioClip[] MetalDrop { get; private set; }
    [field: SerializeField, Tooltip("유물(돌)을 놓을 때 소리 변형")] public AudioClip[] StoneDrop { get; private set; }
    [field: SerializeField, Tooltip("지원 아이템(나무)을 놓을 때 소리 변형")] public AudioClip[] WoodDrop { get; private set; }

    [Header("단일 소리")]
    [field: SerializeField, Tooltip("인벤토리 창 열기·닫기")] public AudioClip InventoryToggle { get; private set; }
    [field: SerializeField, Tooltip("드래그 중 회전")] public AudioClip Rotate { get; private set; }
    [field: SerializeField, Tooltip("놓을 수 없는 곳에 놓아 원위치되거나 드래그를 취소할 때")] public AudioClip Invalid { get; private set; }
    [field: SerializeField, Tooltip("창고에 넣을 때, 교체로 밀려난 아이템이 창고로 갈 때")] public AudioClip Store { get; private set; }
    [field: SerializeField, Tooltip("직접 배치해 빙고 줄이 완성됐을 때(줄 수에 따라 피치가 오른다)")] public AudioClip Bingo { get; private set; }
    [field: SerializeField, Tooltip("아이템 판매")] public AudioClip Sell { get; private set; }
    [field: SerializeField, Tooltip("강화 성공")] public AudioClip EnhanceSuccess { get; private set; }
    [field: SerializeField, Tooltip("강화 실패")] public AudioClip EnhanceFail { get; private set; }
    [field: SerializeField, Tooltip("일반 버튼 클릭")] public AudioClip Click { get; private set; }

    [Header("수치")]
    [field: SerializeField, Range(0f, 1f), Tooltip("시작 효과음 볼륨 (0~1)")] public float DefaultVolume { get; private set; } = 1f;
    [field: SerializeField, Min(0f), Tooltip("같은 소리를 다시 재생하지 않는 최소 간격(초). 놓을 수 없음·버튼 클릭에 적용")] public float RepeatCooldown { get; private set; } = 0.05f;
    [field: SerializeField, Min(0f), Tooltip("교체 때 놓는 소리 뒤에 창고 소리를 늦추는 시간(초)")] public float StoreDelay { get; private set; } = 0.08f;
    [field: SerializeField, Min(0f), Tooltip("빙고 소리 피치 증가량. 1줄 = 1.0, 한 줄 늘 때마다 이 값만큼 오른다")] public float BingoPitchStep { get; private set; } = 0.08f;
}
