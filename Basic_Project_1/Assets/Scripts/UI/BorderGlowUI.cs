using UnityEngine;
using UnityEngine.UI;

//Image 하나에 UIBorderGlow 머티리얼의 복제본을 달아 사각형 테두리 빛을 그린다. Travel은 둘레를 도는 빛(마우스를 올린 동안 유지), Flash는 도는 빛 없이 즉시 터졌다 사그라드는 번쩍임이다. 둘 다 unscaled time.
//Image의 Material 칸에 Custom/UIBorderGlow 머티리얼 에셋을 넣어 두면 처음 쓸 때 그 복제본을 만들어 쓴다(Image는 스프라이트 없음, 색은 Travel/Flash가 넣는다). 크기는 이 오브젝트의 RectTransform 크기를 따른다.
[RequireComponent(typeof(Image))]
public class BorderGlowUI : MonoBehaviour
{
    private const float ClockWrap = 600f;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int GlowStrengthId = Shader.PropertyToID("_GlowStrength");
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int TravelLengthId = Shader.PropertyToID("_TravelLength");
    private static readonly int BaseAlphaId = Shader.PropertyToID("_BaseAlpha");
    private static readonly int ShimmerId = Shader.PropertyToID("_Shimmer");
    private static readonly int ClockId = Shader.PropertyToID("_Clock");

    public bool IsTravelling { get; private set; }
    public bool IsFlashing { get; private set; }
    public float Intensity { get; private set; }
    public float Phase { get; private set; }
    public Color GlowColor { get; private set; }
    public Material MaterialInstance { get; private set; }

    [Header("모양")]
    [SerializeField, Tooltip("테두리 선 두께(px)")] private float thickness = 4f;
    [SerializeField, Tooltip("모서리 둥글기(px)")] private float cornerRadius = 6f;
    [SerializeField, Tooltip("선 안쪽으로 번지는 빛의 폭(px). 0 = 번짐 없음")] private float glowWidth = 10f;
    [SerializeField, Range(0f, 1f), Tooltip("번지는 빛의 세기(선 대비)")] private float glowStrength = 0.5f;

    [Header("도는 빛 (Travel)")]
    [SerializeField, Tooltip("1초에 둘레를 도는 횟수")] private float travelSpeed = 0.6f;
    [SerializeField, Range(0.01f, 1f), Tooltip("빛 꼬리가 차지하는 둘레 비율")] private float travelLength = 0.22f;
    [SerializeField, Range(0f, 1f), Tooltip("빛이 지나가지 않는 곳의 테두리 밝기")] private float baseAlpha = 0.25f;

    [Header("번쩍임 (Flash)")]
    [SerializeField, Tooltip("밝기가 1에서 0으로 줄어드는 곡선의 거듭제곱. 클수록 처음에 확 밝고 빨리 꺼진다")] private float flashPower = 2f;

    private Image image;
    private RectTransform rectTransform;
    private float clock;
    private float flashSeconds;
    private float flashElapsed;
    private float shimmer;

    //창이 닫히는 등으로 꺼지면 연출을 멈추고 밝기를 0으로 내려, 다시 켜졌을 때 멈춘 빛이 남지 않게 한다
    private void OnDisable()
    {
        IsTravelling = false;
        IsFlashing = false;
        Intensity = 0f;
        if (MaterialInstance != null) MaterialInstance.SetFloat(IntensityId, 0f);
    }

    private void Update()
    {
        Tick(Time.unscaledDeltaTime);
    }

    private void OnDestroy()
    {
        if (MaterialInstance == null) return;

        if (Application.isPlaying) Destroy(MaterialInstance);
        else DestroyImmediate(MaterialInstance);
    }

    //Publics
    //둘레를 도는 빛을 켠다(이미 돌고 있으면 색만 바꾸고 위치는 이어간다)
    public void Travel(Color color)
    {
        bool continuing = IsTravelling;
        Begin(color);
        IsTravelling = true;
        IsFlashing = false;
        shimmer = 0f;
        Intensity = 1f;
        if (!continuing) Phase = 0f;
        Apply();
    }

    //도는 빛 없이 테두리 전체를 즉시 번쩍이고 seconds초에 걸쳐 사그라들게 한다. shimmer > 0이면 둘레를 따라 반짝임 노이즈를 섞는다
    public void Flash(Color color, float seconds, float shimmerAmount = 0f)
    {
        if (seconds <= 0f)
        {
            Hide();
            return;
        }

        Begin(color);
        IsTravelling = false;
        IsFlashing = true;
        flashSeconds = seconds;
        flashElapsed = 0f;
        shimmer = shimmerAmount;
        Intensity = 1f;
        Apply();
    }

    public void Hide()
    {
        IsTravelling = false;
        IsFlashing = false;
        Intensity = 0f;
        gameObject.SetActive(false);
    }

    //시간을 흘린다(Update에서 호출, 테스트에서도 직접 호출). 번쩍임이 끝나면 숨긴다
    public void Tick(float deltaTime)
    {
        if (!IsTravelling && !IsFlashing) return;

        clock = Mathf.Repeat(clock + deltaTime, ClockWrap);
        if (IsTravelling)
        {
            Phase = Mathf.Repeat(Phase + deltaTime * travelSpeed, 1f);
        }
        else
        {
            flashElapsed += deltaTime;
            float t = flashElapsed / flashSeconds;
            if (t >= 1f)
            {
                Hide();
                return;
            }
            Intensity = Mathf.Pow(1f - t, flashPower);
        }
        Apply();
    }

    //Privates
    //복제 머티리얼을 준비하고 켠다
    private void Begin(Color color)
    {
        EnsureMaterial();
        GlowColor = color;
        gameObject.SetActive(true);
    }

    private void EnsureMaterial()
    {
        if (MaterialInstance != null) return;

        image = GetComponent<Image>();
        rectTransform = (RectTransform)transform;
        Material source = image.material;
        if (!source.HasProperty(SizeId))
        {
            Debug.LogWarning($"[BorderGlowUI] Image의 Material에 Custom/UIBorderGlow 머티리얼이 연결되지 않음: {name}");
        }

        MaterialInstance = new Material(source) { name = source.name + " (Instance)" };
        image.material = MaterialInstance;
        image.raycastTarget = false;
        clock = 0f;
        Phase = 0f;
    }

    private void Apply()
    {
        Material material = MaterialInstance;
        Vector2 size = rectTransform.rect.size;
        bool travelling = IsTravelling;

        material.SetColor(ColorId, GlowColor);
        material.SetVector(SizeId, new Vector4(size.x, size.y, 0f, 0f));
        material.SetFloat(ThicknessId, thickness);
        material.SetFloat(RadiusId, cornerRadius);
        material.SetFloat(GlowId, glowWidth);
        material.SetFloat(GlowStrengthId, glowStrength);
        material.SetFloat(IntensityId, Intensity);
        material.SetFloat(PhaseId, Phase);
        material.SetFloat(TravelLengthId, travelling ? travelLength : 0f);
        material.SetFloat(BaseAlphaId, travelling ? baseAlpha : 1f);
        material.SetFloat(ShimmerId, shimmer);
        material.SetFloat(ClockId, clock);
    }
}
