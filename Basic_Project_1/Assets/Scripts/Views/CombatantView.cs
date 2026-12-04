using System.Collections;
using UnityEngine;

//전투 개체의 공통 표시(추상). 프리팹에 미리 만든 몸체·피격 깜빡임·체력 바·이름을 참조해 SO 스프라이트와 이름을 넣고, 체력 바와 쓰러짐을 반영한다. 상태는 CombatActor에서 읽기만 한다.
public abstract class CombatantView : MonoBehaviour
{
    public CombatActor Actor { get; private set; }
    public string LabelText => nameText != null ? nameText.text : string.Empty;
    public float HpFillRatio => hpFill != null ? hpFill.localScale.x / hpBarWidth : 0f;
    public bool IsVisible => visualRoot != null && visualRoot.gameObject.activeSelf;
    public Sprite BodySprite => body != null ? body.sprite : null;
    //피해 숫자가 뜨는 머리 위 월드 좌표
    public Vector3 DamageTextPosition => transform.position + Vector3.up * (BodySize.y + hpBarGap + nameGap + damageTextGap);

    protected SpriteRenderer Body => body;
    //몸체가 실제로 그려지는 크기(스프라이트 크기 × 스케일)
    protected Vector2 BodySize => body != null && body.sprite != null
        ? Vector2.Scale(body.sprite.bounds.size, body.transform.localScale)
        : Vector2.zero;

    private const float hpBarWidth = 0.5f;
    private const float hpBarHeight = 0.06f;
    private const float hpBarGap = 0.08f;
    private const float nameGap = 0.16f;
    private const float damageTextGap = 0.2f;
    private const float flashSeconds = 0.1f;

    private static readonly Color damageColor = new Color(1f, 0.92f, 0.3f, 1f);
    private static readonly Color buffedDamageColor = new Color(1f, 0.5f, 0.12f, 1f);

    [Header("부품")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer hitFlash;
    [SerializeField] private Transform hpBack;
    [SerializeField] private Transform hpFill;
    [SerializeField] private TextMesh nameText;

    private Sprite defaultSprite;
    private float groundY;

    //Publics
    public void Refresh()
    {
        if (Actor == null) return;

        transform.position = new Vector3(Actor.X, groundY, 0f);

        float ratio = Actor.MaxHP > 0f ? Mathf.Clamp01(Actor.HP / Actor.MaxHP) : 0f;
        hpFill.localScale = new Vector3(hpBarWidth * ratio, hpBarHeight, 1f);
        hpFill.localPosition = new Vector3((ratio - 1f) * hpBarWidth * 0.5f, BodySize.y + hpBarGap, 0f);

        SetVisible(Actor.IsAlive);
    }

    //피해 숫자 색. 공격자가 시너지로 공격력이 오른 유닛이면 버프 색
    public static Color GetDamageColor(bool buffed)
    {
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

        if (defaultSprite == null) defaultSprite = body.sprite;
        body.sprite = sprite != null ? sprite : defaultSprite;

        Vector2 size = BodySize;
        if (hitFlash != null)
        {
            hitFlash.transform.localScale = new Vector3(size.x, size.y, 1f);
            hitFlash.gameObject.SetActive(false);
        }
        hpBack.localPosition = new Vector3(0f, size.y + hpBarGap, 0f);

        nameText.text = label;
        nameText.transform.localPosition = new Vector3(0f, size.y + hpBarGap + nameGap, 0f);

        Refresh();
    }

    //Privates
    private void SetVisible(bool visible)
    {
        if (visualRoot.gameObject.activeSelf != visible) visualRoot.gameObject.SetActive(visible);
    }

    private IEnumerator FlashRoutine()
    {
        if (hitFlash == null) yield break;

        hitFlash.gameObject.SetActive(true);
        yield return new WaitForSeconds(flashSeconds);
        hitFlash.gameObject.SetActive(false);
    }
}
