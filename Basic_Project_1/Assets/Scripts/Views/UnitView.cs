using System.Collections;
using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·스프라이트)로 몸체를 그리고, 이동 중에는 걷기 프레임을 반복하며 공격할 때는 공격 프레임을 한 번 재생한다(Animator 없이 스프라이트 교체). 배치가 바뀐 유닛은 0.5초 발광하고, 호버되면 캐릭터 모양을 따라 외곽선이 그려지며(외곽선 셰이더), 빙고가 완성되면 버프 후광이 뜬다. 발광·강조·후광은 프리팹에 미리 만든 자식을 켜고 끈다. 스프라이트 캔버스는 휘두르는 무기 여백이 커서, 발광·후광·호버 판정은 캔버스 전체가 아니라 가운데 캐릭터 영역(몸 판정 영역)에 맞춘다.
public class UnitView : CombatantView
{
    public int SourceWeaponId { get; private set; } = -1;
    public UnitClassSO UnitClass { get; private set; }
    public int GlowPlayCount { get; private set; }
    public int BuffEffectPlayCount { get; private set; }
    public bool IsHighlighted => highlight != null && highlight.gameObject.activeSelf;
    public bool IsAttackBuffed { get; private set; }
    public bool UsesProjectile { get; private set; }
    public int AttackPlayCount { get; private set; }

    //몸체 그림 중 실제 캐릭터가 차지하는 크기(월드 단위)
    private Vector2 HitSize => new(BodySize.x * hitWidthRatio, BodySize.y * hitHeightRatio);

    private const float glowSeconds = 0.5f;
    private const float glowGrow = 0.5f;
    private const float buffSeconds = 0.8f;
    private const float buffRise = 0.4f;

    [Header("연출 부품")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private SpriteRenderer buffAura;

    [Header("몸 판정 영역")]
    [SerializeField, Tooltip("몸체 그림 폭 대비 실제 캐릭터 폭 비율. 발광·후광·호버 판정에 쓴다")] private float hitWidthRatio = 0.4f;
    [SerializeField, Tooltip("몸체 그림 높이 대비 실제 캐릭터 높이 비율(발밑부터). 발광·후광·호버 판정에 쓴다")] private float hitHeightRatio = 0.8f;

    [Header("연출 색")]
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.3f, 0.85f);
    [SerializeField] private Color buffColor = new Color(0.4f, 1f, 0.5f, 0.8f);

    [Header("애니메이션")]
    [SerializeField, Tooltip("걷기 프레임 재생 속도(프레임/초)")] private float walkFramesPerSecond = 8f;
    [SerializeField, Tooltip("공격 프레임을 한 번 재생하는 시간(초)")] private float attackSeconds = 0.3f;
    [SerializeField, Tooltip("공격 간격 대비 공격 연출 최대 비율. 연출 시간 = min(공격 시간, 비율 ÷ 공격 속도)")] private float attackIntervalRatio = 0.9f;

    private Coroutine glowRoutine;
    private Coroutine buffRoutine;
    private Sprite idleSprite;
    private bool attacking;
    private float attackElapsed;
    private float walkElapsed;
    private float lastX;

    private const float moveEpsilon = 0.0001f;

    public void Initialize(CombatActor actor, UnitClassSO unitClass, float groundY, int sourceWeaponId = -1)
    {
        SourceWeaponId = sourceWeaponId;
        UnitClass = unitClass;
        Build(actor, unitClass.ClassName, unitClass.Sprite, groundY);
        FitHighlight();

        idleSprite = BodySprite;
        attacking = false;
        attackElapsed = 0f;
        walkElapsed = 0f;
        lastX = actor.X;
    }

    private void Update()
    {
        if (Application.isPlaying && Actor != null) TickAnimation(Time.deltaTime);
    }

    //Publics
    //공격 프레임을 처음부터 재생한다(재생 중이면 다시 시작)
    public void PlayAttack()
    {
        AttackPlayCount++;
        attacking = true;
        attackElapsed = 0f;
    }

    //공격 중이면 공격 프레임, 이동 중이면 걷기 프레임 반복, 아니면 기본 스프라이트를 몸체에 넣는다
    public void TickAnimation(float dt)
    {
        if (Actor == null || Body == null) return;

        Sprite[] attackFrames = UnitClass != null ? UnitClass.AttackFrames : null;
        Sprite[] walkFrames = UnitClass != null ? UnitClass.WalkFrames : null;
        bool moving = Mathf.Abs(Actor.X - lastX) > moveEpsilon;
        lastX = Actor.X;

        if (attacking && (attackFrames == null || attackFrames.Length == 0 || attackElapsed >= GetAttackDuration()))
            attacking = false;

        Sprite frame = idleSprite;
        if (attacking)
        {
            float duration = GetAttackDuration();
            int index = Mathf.Min(attackFrames.Length - 1, (int)(attackElapsed / duration * attackFrames.Length));
            frame = attackFrames[index];
            attackElapsed += dt;
            walkElapsed = 0f;
        }
        else if (moving && walkFrames != null && walkFrames.Length > 0)
        {
            int index = (int)(walkElapsed * walkFramesPerSecond) % walkFrames.Length;
            frame = walkFrames[index];
            walkElapsed += dt;
        }
        else
        {
            walkElapsed = 0f;
        }

        if (frame != null && Body.sprite != frame)
        {
            Body.sprite = frame;
            FitHighlight();
        }
    }

    //배치가 바뀐 유닛 표시: 몸체 뒤 후광이 커지며 옅어진다(unscaled time, 재생은 Play 모드에서만)
    public void PlayChangeGlow()
    {
        GlowPlayCount++;
        if (!Application.isPlaying) return;

        if (glowRoutine != null) StopCoroutine(glowRoutine);
        glowRoutine = StartCoroutine(GlowRoutine());
    }

    //빙고 완성 버프 표시: 연두색 후광이 위로 번지며 옅어진다(unscaled time, 재생은 Play 모드에서만)
    public void PlayBuffEffect()
    {
        BuffEffectPlayCount++;
        if (!Application.isPlaying) return;

        if (buffRoutine != null) StopCoroutine(buffRoutine);
        buffRoutine = StartCoroutine(BuffRoutine());
    }

    //호버 강조: 몸체 뒤의 노란 외곽 사각형을 켜고 끈다
    public void SetHighlighted(bool highlighted)
    {
        if (highlight != null) highlight.gameObject.SetActive(highlighted);
    }

    //풀 반납 시 발광·후광·강조를 끄고 원본 무기·버프 기록을 지운다
    public override void ResetForReuse()
    {
        base.ResetForReuse();
        glowRoutine = null;
        buffRoutine = null;
        if (glow != null) glow.gameObject.SetActive(false);
        if (buffAura != null) buffAura.gameObject.SetActive(false);
        if (highlight != null) highlight.gameObject.SetActive(false);

        SourceWeaponId = -1;
        UnitClass = null;
        IsAttackBuffed = false;
        UsesProjectile = false;
        GlowPlayCount = 0;
        BuffEffectPlayCount = 0;
        AttackPlayCount = 0;
        attacking = false;
        attackElapsed = 0f;
        walkElapsed = 0f;
        idleSprite = null;
    }

    //시너지로 공격력이 기본보다 오른 유닛인지(이 유닛이 낸 피해 숫자의 색을 바꾼다)
    public void SetAttackBuffed(bool buffed)
    {
        IsAttackBuffed = buffed;
    }

    //지금 공격 방식이 투사체를 쏘는지(전투에서 발사 여부를 정한다)
    public void SetUsesProjectile(bool usesProjectile)
    {
        UsesProjectile = usesProjectile;
    }

    //월드 좌표가 보이는 몸 판정 영역 위인지(호버 판정)
    public bool ContainsWorldPoint(Vector3 worldPoint)
    {
        if (!IsVisible || Body == null) return false;

        Bounds bounds = GetHitBounds();
        return worldPoint.x >= bounds.min.x && worldPoint.x <= bounds.max.x
            && worldPoint.y >= bounds.min.y && worldPoint.y <= bounds.max.y;
    }

    //몸 판정 영역의 화면 사각형(팝업 위치용)
    public Rect GetScreenRect(Camera camera)
    {
        Bounds bounds = GetHitBounds();
        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    //Privates
    //몸 판정 영역의 월드 경계: 몸체 가운데 x, 발밑(피벗이 아래 가운데)부터 판정 높이까지
    private Bounds GetHitBounds()
    {
        Bounds body = Body.bounds;
        Vector2 size = HitSize;
        return new Bounds(new Vector3(body.center.x, body.min.y + size.y * 0.5f, body.center.z), new Vector3(size.x, size.y, body.size.z));
    }

    //공격 연출 시간: 공격 간격을 넘지 않게 제한한다
    private float GetAttackDuration()
    {
        if (Actor.AttackSpeed <= 0f) return attackSeconds;
        return Mathf.Min(attackSeconds, attackIntervalRatio / Actor.AttackSpeed);
    }

    //강조 외곽선 렌더러를 몸체와 같은 스프라이트·스케일·위치로 맞춘다(외곽선 셰이더가 캐릭터 모양을 따라 선을 그린다). 초기화와 프레임이 바뀔 때마다
    private void FitHighlight()
    {
        if (highlight == null) return;

        highlight.sprite = Body.sprite;
        highlight.transform.localScale = Body.transform.localScale;
        highlight.transform.localPosition = Body.transform.localPosition;
    }

    private IEnumerator GlowRoutine()
    {
        if (glow == null) yield break;
        glow.gameObject.SetActive(true);

        Vector2 size = HitSize;
        float elapsed = 0f;
        while (elapsed < glowSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / glowSeconds);

            glow.transform.localScale = new Vector3(size.x * (1.4f + glowGrow * t), size.y * (1.1f + glowGrow * t * 0.5f), 1f);
            Color color = glowColor;
            color.a = glowColor.a * (1f - t);
            glow.color = color;
            yield return null;
        }

        glow.gameObject.SetActive(false);
        glowRoutine = null;
    }

    private IEnumerator BuffRoutine()
    {
        if (buffAura == null) yield break;
        buffAura.gameObject.SetActive(true);

        Vector2 size = HitSize;
        float elapsed = 0f;
        while (elapsed < buffSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / buffSeconds);

            buffAura.transform.localScale = new Vector3(size.x * 1.5f, size.y * (1.1f + 0.6f * t), 1f);
            buffAura.transform.localPosition = new Vector3(0f, buffRise * t, 0f);
            Color color = buffColor;
            color.a = buffColor.a * (1f - t);
            buffAura.color = color;
            yield return null;
        }

        buffAura.gameObject.SetActive(false);
        buffRoutine = null;
    }
}
