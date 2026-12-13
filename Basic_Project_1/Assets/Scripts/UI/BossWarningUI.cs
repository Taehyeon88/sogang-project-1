using UnityEngine;
using UnityEngine.UI;

//보스 경고 표시(오버레이 Canvas). StageSystem이 보스 웨이브 직전 경고를 알리면 화면 가장자리 붉은 빛과 중앙 문구를 BossWarningLead초 동안 정해진 횟수만큼 깜빡이고 숨긴다. 전투는 멈추지 않는다.
public class BossWarningUI : MonoBehaviour
{
    public bool IsShowing { get; private set; }
    public float EdgeAlpha => edgeGlow != null ? edgeGlow.color.a : 0f;
    public float LabelAlpha => label != null ? label.color.a : 0f;

    [SerializeField] private StageSystem stage;

    [Header("표시")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Image edgeGlow;
    [SerializeField] private Text label;

    [Header("연출")]
    [SerializeField] private Color glowColor = new Color(0.9f, 0.1f, 0.1f, 1f);
    [SerializeField, Min(1)] private int blinkCount = 2;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;

    private float duration;
    private float elapsed;
    private StageSystem subscribedStage;

    private void OnEnable()
    {
        Hide();
        subscribedStage = stage;
        if (subscribedStage == null) return;

        subscribedStage.OnBossWarning += OnBossWarning;
        subscribedStage.OnProgressChanged += OnProgressChanged;
    }

    private void OnDisable()
    {
        if (subscribedStage != null)
        {
            subscribedStage.OnBossWarning -= OnBossWarning;
            subscribedStage.OnProgressChanged -= OnProgressChanged;
        }
        subscribedStage = null;
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    public void Tick(float dt)
    {
        if (!IsShowing) return;

        elapsed += dt;
        float t = elapsed / duration;
        if (t >= 1f)
        {
            Hide();
            return;
        }
        ApplyAlpha(maxAlpha * Mathf.Abs(Mathf.Sin(Mathf.PI * blinkCount * t)));
    }

    //Privates
    private void OnBossWarning()
    {
        duration = DataSystem.Instance != null ? DataSystem.Instance.Balance.BossWarningLead : 0f;
        if (duration <= 0f) return;

        IsShowing = true;
        elapsed = 0f;
        if (panel != null) panel.SetActive(true);
        ApplyAlpha(0f);
    }

    //전투가 시작되거나 스테이지가 다시 시작되면 경고를 바로 거둔다
    private void OnProgressChanged()
    {
        if (stage != null && stage.State == WaveStateType.ENGAGE) Hide();
    }

    private void Hide()
    {
        IsShowing = false;
        if (panel != null) panel.SetActive(false);
    }

    private void ApplyAlpha(float alpha)
    {
        if (edgeGlow != null)
        {
            Color glow = glowColor;
            glow.a = alpha;
            edgeGlow.color = glow;
        }
        if (label != null)
        {
            Color text = label.color;
            text.a = alpha;
            label.color = text;
        }
    }
}
