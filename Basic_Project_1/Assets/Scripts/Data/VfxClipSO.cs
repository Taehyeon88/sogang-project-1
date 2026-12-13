using UnityEngine;

//스프라이트 시트 이펙트 한 개의 재생 데이터. 프레임 스프라이트와 프레임별 표시 시간, 반복 여부만 든다(재생은 SpriteFrameAnimator).
[CreateAssetMenu(menuName = "Data/VfxClip")]
public class VfxClipSO : ScriptableObject
{
    [field: SerializeField, Tooltip("재생 순서대로 나열한 프레임 스프라이트")] public Sprite[] Frames { get; private set; }
    [field: SerializeField, Tooltip("프레임별 표시 시간(초). Frames와 같은 길이여야 한다")] public float[] FrameSeconds { get; private set; }
    [field: SerializeField, Tooltip("마지막 프레임 뒤 처음부터 반복할지 여부. 끄면 한 번 재생하고 사라진다")] public bool Loop { get; private set; }
}
