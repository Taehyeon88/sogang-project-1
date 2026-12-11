using System.Collections;
using UnityEngine;

//전투 개체의 공통 표시(추상). 프리팹에 미리 만든 몸체·피격 깜빡임·체력 바·이름을 참조해 SO 스프라이트와 이름을 넣고, 체력 바와 쓰러짐을 반영한다. 배치 원 오프셋의 dy만큼 위아래로 서고, 아래에 선 개체가 통째로 앞에 그려지도록 부품마다 Order in Layer를 (프리팹 기본 순서 + 깊이) 로 맞춘다(드랍·피해 숫자보다는 항상 아래). 상태는 CombatActor에서 읽기만 한다.
public abstract class CombatantView : MonoBehaviour
{
    public CombatActor Actor { get; private set; }
    public string LabelText => nameText != null ? nameText.text : string.Empty;
    public float HpFillRatio => hpFill != null ? hpFill.localScale.x / hpBarWidth : 0f;
    public bool IsVisible => visualRoot != null && visualRoot.gameObject.activeSelf;
    public Sprite BodySprite => body != null ? body.sprite : null;
    //몸통 한가운데 월드 좌표(투사체가 나가고 닿는 지점)
    public Vector3 BodyCenter => transform.position + Vector3.up * (BodySize.y * 0.5f);
    //피해 숫자가 뜨는 머리 위 월드 좌표
    public Vector3 DamageTextPosition => transform.position + Vector3.up * (BodySize.y + hpBarGap + nameGap + damageTextGap);

    protected SpriteRenderer Body => body;
    //몸체가 실제로 그려지는 크기(스프라이트 크기 × 스케일)
    protected virtual Vector2 BodySize => body != null && body.sprite != null
        ? Vector2.Scale(body.sprite.bounds.size, body.transform.localScale)
        : Vector2.zero;

    private const float hpBarWidth = 0.5f;
    private const float hpBarHeight = 0.06f;
    private const float hpBarGap = 0.08f;
    private const float nameGap = 0.16f;
    private const float damageTextGap = 0.2f;
    private const float flashSeconds = 0.1f;
    //깊이 정렬: dy 0.01 단위로 구분, |dy| 1까지. 한 개체 안 부품 순서 폭(−2~3)보다 큰 간격으로 띄우고, 가장 앞이어도 0 이하 + 기본 순서라 드랍(5)·피해 숫자(10) 아래에 남는다
    private const float depthPerUnitY = 100f;
    private const int depthRange = 100;
    private const int depthStride = 10;

    private static readonly Color damageColor = new Color(1f, 0.92f, 0.3f, 1f);
    private static readonly Color buffedDamageColor = new Color(1f, 0.5f, 0.12f, 1f);
    private static readonly Color critDamageColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Header("부품")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer hitFlash;
    [SerializeField] private Transform hpBack;
    [SerializeField] private Transform hpFill;
    [SerializeField] private TextMesh nameText;

    private Sprite defaultSprite;
    private Renderer[] parts;
    private int[] baseOrders;
    private float groundY;

    //Publics
    public void Refresh()
    {
        if (Actor == null) return;

        float y = groundY + Actor.Offset.y;
        transform.position = new Vector3(Actor.X, y, 0f);
        ApplyDepthOrder(Actor.Offset.y);

        float ratio = Actor.MaxHP > 0f ? Mathf.Clamp01(Actor.HP / Actor.MaxHP) : 0f;
        hpFill.localScale = new Vector3(hpBarWidth * ratio, hpBarHeight, 1f);
        hpFill.localPosition = new Vector3((ratio - 1f) * hpBarWidth * 0.5f, BodySize.y + hpBarGap, 0f);

        SetVisible(Actor.IsAlive);
    }

    //피해 숫자 색. 치명타면 치명타 색(버프보다 우선), 공격자가 시너지로 공격력이 오른 유닛이면 버프 색
    public static Color GetDamageColor(bool buffed, bool crit = false)
    {
        if (crit) return critDamageColor;
        return buffed ? buffedDamageColor : damageColor;
    }

    //피격 표시: 0.1초 흰색 깜빡임(재생은 Play 모드에서만)
    public void PlayHitFlash()
    {
        if (!Application.isPlaying) return;

        StartCoroutine(FlashRoutine());
    }

    //풀 반납 시 진행 중 연출과 깜빡임을 지운다
    public virtual void ResetForReuse()
    {
        StopAllCoroutines();
        if (hitFlash != null) hitFlash.gameObject.SetActive(false);
    }

    //Protecteds
    //SO의 스프라이트(없으면 프리팹 기본 스프라이트)와 이름을 넣고, 몸체 높이에 맞춰 체력 바·이름 위치를 잡는다
    protected void Build(CombatActor actor, string label, Sprite sprite, float groundY)
    {
        Actor = actor;
        this.groundY = groundY;
        CacheParts();

        if (defaultSprite == null) defaultSprite = body.sprite;
        body.sprite = sprite != null ? sprite : defaultSprite;

        Vector2 size = BodySize;
        if (hitFlash != null)
        {
            FitHitFlash();
            hitFlash.gameObject.SetActive(false);
        }
        hpBack.localPosition = new Vector3(0f, size.y + hpBarGap, 0f);

        nameText.text = label;
        nameText.transform.localPosition = new Vector3(0f, size.y + hpBarGap + nameGap, 0f);

        Refresh();
    }

    //Privates
    //부품 렌더러와 프리팹 기본 순서는 처음 한 번만 모은다(풀 재사용 시 순서가 누적되지 않게)
    private void CacheParts()
    {
        if (parts != null) return;

        parts = GetComponentsInChildren<Renderer>(true);
        baseOrders = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) baseOrders[i] = parts[i].sortingOrder;
    }

    //지면보다 아래(dy가 작을수록) 앞에 그린다
    private void ApplyDepthOrder(float dy)
    {
        if (parts == null) return;

        int depth = Mathf.Clamp(-Mathf.RoundToInt(dy * depthPerUnitY), -depthRange, depthRange);
        int offset = (depth - depthRange) * depthStride;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null) parts[i].sortingOrder = baseOrders[i] + offset;
        }
    }

    private void SetVisible(bool visible)
    {
        if (visualRoot.gameObject.activeSelf != visible) visualRoot.gameObject.SetActive(visible);
    }

    //피격 섬광 렌더러를 몸체와 같은 스프라이트·스케일·위치로 맞춘다(실루엣 셰이더가 몸체 모양만큼만 칠한다). 걷기 프레임이 바뀌므로 켤 때마다
    private void FitHitFlash()
    {
        hitFlash.sprite = body.sprite;
        hitFlash.transform.localScale = body.transform.localScale;
        hitFlash.transform.localPosition = body.transform.localPosition;
    }

    private IEnumerator FlashRoutine()
    {
        if (hitFlash == null) yield break;

        FitHitFlash();
        hitFlash.gameObject.SetActive(true);
        yield return new WaitForSeconds(flashSeconds);
        hitFlash.gameObject.SetActive(false);
    }
}
