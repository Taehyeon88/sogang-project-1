using UnityEngine;

//잠긴 칸 외형 데이터. 빗금·자물쇠 스프라이트, 상태별(기본·호버·배치 불가) 칸 바탕·외곽선·자물쇠 색, 해금 툴팁 문구·색·프레임, 해금 연출 수치를 정의한다. 임시 에셋이므로 스프라이트만 갈아끼우면 된다.
[CreateAssetMenu(menuName = "Data/LockedCellSkin")]
public class LockedCellSkinSO : ScriptableObject
{
    [Header("스프라이트")]
    [field: SerializeField, Tooltip("빗금 패턴(흰 선). 칸 위에 Tiled로 깐다")] public Sprite HatchSprite { get; private set; }
    [field: SerializeField, Tooltip("자물쇠 아이콘(흰색). 색은 상태별 자물쇠 색을 입힌다")] public Sprite LockSprite { get; private set; }
    [field: SerializeField, Tooltip("열린 자물쇠 아이콘(흰색). 유물 조각이 충분해 해금할 수 있는 칸에 마우스를 올렸을 때 자물쇠 대신 쓴다. 비우면 닫힌 자물쇠를 그대로 쓴다")] public Sprite UnlockableLockSprite { get; private set; }
    [field: SerializeField, Tooltip("유물 조각 작은 아이콘(간략형). 툴팁 비용 줄에 쓴다")] public Sprite CostIcon { get; private set; }
    [field: SerializeField, Tooltip("해금 순간 칸 위에 겹치는 빛(칸 + 빛 번짐). 비우면 빛 연출을 건너뛴다")] public Sprite UnlockFlashSprite { get; private set; }
    [field: SerializeField, Tooltip("툴팁 바탕 프레임(9-slice). 유물 조각이 충분할 때(금색 테두리)")] public Sprite TooltipFrame { get; private set; }
    [field: SerializeField, Tooltip("툴팁 바탕 프레임(9-slice). 유물 조각이 부족할 때(빨간 테두리). 비우면 TooltipFrame을 쓴다")] public Sprite TooltipFramePoor { get; private set; }

    [Header("기본 상태")]
    [field: SerializeField] public Color LockedFill { get; private set; } = new Color(0.027f, 0.027f, 0.027f, 1f);
    [field: SerializeField] public Color LockedOutline { get; private set; } = new Color(0.18f, 0.18f, 0.18f, 1f);
    [field: SerializeField] public Color LockedIcon { get; private set; } = new Color(0.365f, 0.349f, 0.31f, 1f);

    [Header("호버")]
    [field: SerializeField] public Color HoverFill { get; private set; } = new Color(0.114f, 0.09f, 0.031f, 1f);
    [field: SerializeField] public Color HoverOutline { get; private set; } = new Color(0.847f, 0.722f, 0.471f, 1f);
    [field: SerializeField] public Color HoverIcon { get; private set; } = new Color(0.847f, 0.722f, 0.471f, 1f);

    [Header("배치 불가 (드래그 중 겹침)")]
    [field: SerializeField] public Color RejectFill { get; private set; } = new Color(0.086f, 0.043f, 0.035f, 1f);
    [field: SerializeField] public Color RejectOutline { get; private set; } = new Color(0.478f, 0.227f, 0.196f, 1f);
    [field: SerializeField] public Color RejectIcon { get; private set; } = new Color(0.753f, 0.4f, 0.353f, 1f);

    [Header("빗금")]
    [field: SerializeField, Range(0f, 1f), Tooltip("빗금 투명도(시안 11/255)")] public float HatchAlpha { get; private set; } = 0.043f;
    [field: SerializeField, Min(1f), Tooltip("빗금 타일 한 장의 화면 크기(px). 시안 16px 패턴을 1080p로 키운 값")] public float HatchTileSize { get; private set; } = 24f;
    [field: SerializeField, Min(1f), Tooltip("자물쇠 아이콘 높이(px). 가로는 스프라이트 비율대로")] public float LockHeight { get; private set; } = 28f;

    [Header("툴팁 문구")]
    [field: SerializeField, Tooltip("툴팁 첫 줄")] public string TooltipTitle { get; private set; } = "잠긴 칸 · 1칸 해금";
    [field: SerializeField, Tooltip("툴팁 둘째 줄의 앞 글자(비용 아이콘 앞)")] public string TooltipCostLabel { get; private set; } = "비용:";
    [field: SerializeField, Tooltip("툴팁 둘째 줄의 비용 글자(비용 아이콘 뒤). {0} = 필요한 유물 조각 수")] public string TooltipCostFormat { get; private set; } = "유물 조각 {0}";
    [field: SerializeField, Tooltip("툴팁 셋째 줄: 유물 조각이 충분할 때")] public string TooltipHintEnough { get; private set; } = "클릭하여 해금";
    [field: SerializeField, Tooltip("툴팁 셋째 줄: 유물 조각이 부족할 때")] public string TooltipHintPoor { get; private set; } = "유물 조각이 부족합니다";

    [Header("툴팁 색")]
    [field: SerializeField] public Color TooltipTitleColor { get; private set; } = new Color(0.847f, 0.722f, 0.471f, 1f);
    [field: SerializeField] public Color TooltipCostColor { get; private set; } = new Color(0.788f, 0.761f, 0.690f, 1f);
    [field: SerializeField] public Color TooltipHintEnoughColor { get; private set; } = new Color(0.541f, 0.514f, 0.455f, 1f);
    [field: SerializeField] public Color TooltipHintPoorColor { get; private set; } = new Color(0.816f, 0.463f, 0.416f, 1f);

    [Header("해금 연출")]
    [field: SerializeField, Min(0f), Tooltip("해금 처리 뒤 연출이 시작되기까지 기다리는 시간(초). 팝업이 사라지는 시간(시안 0.12)")] public float UnlockEffectDelay { get; private set; } = 0.12f;
    [field: SerializeField, Min(0.01f), Tooltip("열린 자물쇠가 떠오르며 사라지는 시간(초, 시안 0.20)")] public float UnlockLockFadeDuration { get; private set; } = 0.2f;
    [field: SerializeField, Tooltip("열린 자물쇠가 떠오르는 높이(px). 시안 4px을 1080p로 키운 값")] public float UnlockLockRise { get; private set; } = 6f;
    [field: SerializeField, Min(0.01f), Tooltip("빛이 0 → 최대 → 0으로 변하는 전체 시간(초, 시안 0.35)")] public float UnlockFlashDuration { get; private set; } = 0.35f;
    [field: SerializeField, Min(0.01f), Tooltip("빛이 최대가 되는 시점(초, 시안 0.10). 전체 시간보다 짧아야 한다")] public float UnlockFlashPeak { get; private set; } = 0.1f;
    [field: SerializeField, Min(0.1f), Tooltip("빛 이미지 크기 = 칸 크기 × 이 값(시안 74 / 46)")] public float UnlockFlashScale { get; private set; } = 1.609f;
    [field: SerializeField, Min(0f), Tooltip("연출 시작 뒤 잠긴 칸 바탕이 열린 칸으로 바뀌기 시작하는 시점(초, 시안 0.08)")] public float UnlockFillFadeStart { get; private set; } = 0.08f;
    [field: SerializeField, Min(0.01f), Tooltip("잠긴 칸 바탕이 열린 칸으로 바뀌는 시간(초, 시안 0.20)")] public float UnlockFillFadeDuration { get; private set; } = 0.2f;
}
