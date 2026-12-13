using UnityEngine;

//강화 결과 번쩍임. EnhanceSystem.OnEnhanced를 받아 강화 창 대상 칸 테두리(BorderGlowUI)를 즉시 번쩍인다: 성공은 금색 반짝임, 실패는 빨강. 도는 빛 없이 한 번 터졌다 사그라든다(unscaled time).
//이벤트를 놓치지 않도록 EnhanceWindowUI처럼 항상 켜 둔 오브젝트(창 루트)에 둔다. 테두리 빛 오브젝트는 대상 칸 테두리의 자식으로 두고 꺼 둔다.
public class EnhanceFlashUI : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField, Tooltip("대상 칸 테두리를 덮는 BorderGlowUI(칸 테두리의 자식, 꽉 채움, 꺼 둠)")] private BorderGlowUI targetGlow;

    [Header("성공")]
    [SerializeField] private Color successColor = new Color(1f, 0.82f, 0.25f, 1f);
    [SerializeField, Tooltip("번쩍임이 사그라드는 시간(초)")] private float successSeconds = 0.5f;
    [SerializeField, Range(0f, 1f), Tooltip("둘레를 따라 반짝이는 노이즈 세기")] private float successShimmer = 0.6f;

    [Header("실패")]
    [SerializeField] private Color failColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField, Tooltip("번쩍임이 사그라드는 시간(초)")] private float failSeconds = 0.4f;

    private EnhanceSystem subscribedEnhance;

    private void OnEnable()
    {
        subscribedEnhance = enhance;
        if (subscribedEnhance != null) subscribedEnhance.OnEnhanced += OnEnhanced;
    }

    private void OnDisable()
    {
        if (subscribedEnhance != null) subscribedEnhance.OnEnhanced -= OnEnhanced;
        subscribedEnhance = null;
    }

    //Privates
    private void OnEnhanced(ItemInstance item, bool success)
    {
        if (targetGlow == null) return;

        if (success) targetGlow.Flash(successColor, successSeconds, successShimmer);
        else targetGlow.Flash(failColor, failSeconds);
    }
}
