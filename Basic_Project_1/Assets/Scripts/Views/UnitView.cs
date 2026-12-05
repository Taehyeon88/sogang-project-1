using System.Collections;
using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·스프라이트)로 몸체를 그린다. 배치가 바뀐 유닛은 0.5초 발광하고, 호버되면 외곽이 강조되며, 빙고가 완성되면 버프 후광이 뜬다. 발광·강조·후광은 프리팹에 미리 만든 자식을 켜고 끈다.
public class UnitView : CombatantView
{
    public int SourceWeaponId { get; private set; } = -1;
    public UnitClassSO UnitClass { get; private set; }
    public int GlowPlayCount { get; private set; }
    public int BuffEffectPlayCount { get; private set; }
    public bool IsHighlighted => highlight != null && highlight.gameObject.activeSelf;
    public bool IsAttackBuffed { get; private set; }
    public bool UsesProjectile { get; private set; }

    private const float glowSeconds = 0.5f;
    private const float glowGrow = 0.5f;
    private const float buffSeconds = 0.8f;
    private const float buffRise = 0.4f;

    [Header("연출 부품")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private SpriteRenderer buffAura;

    [Header("연출 색")]
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.3f, 0.85f);
    [SerializeField] private Color buffColor = new Color(0.4f, 1f, 0.5f, 0.8f);

    private Coroutine glowRoutine;
    private Coroutine buffRoutine;

    public void Initialize(CombatActor actor, UnitClassSO unitClass, float groundY, int sourceWeaponId = -1)
    {
        SourceWeaponId = sourceWeaponId;
        UnitClass = unitClass;
        Build(actor, unitClass.ClassName, unitClass.Sprite, groundY);
        FitHighlight();
    }

    //Publics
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

    //월드 좌표가 보이는 몸체 위인지(호버 판정)
    public bool ContainsWorldPoint(Vector3 worldPoint)
    {
        if (!IsVisible || Body == null) return false;

        Bounds bounds = Body.bounds;
        return worldPoint.x >= bounds.min.x && worldPoint.x <= bounds.max.x
            && worldPoint.y >= bounds.min.y && worldPoint.y <= bounds.max.y;
    }

    //몸체의 화면 사각형(팝업 위치용)
    public Rect GetScreenRect(Camera camera)
    {
        Bounds bounds = Body.bounds;
        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    //Privates
    //강조 외곽을 몸체 크기에 맞춘다(스프라이트가 바뀌어도 맞도록 초기화마다)
    private void FitHighlight()
    {
        if (highlight == null) return;

        Vector2 size = BodySize;
        highlight.transform.localScale = new Vector3(size.x * 1.35f, size.y * 1.12f, 1f);
        highlight.transform.localPosition = new Vector3(0f, size.y * -0.04f, 0f);
    }

    private IEnumerator GlowRoutine()
    {
        if (glow == null) yield break;
        glow.gameObject.SetActive(true);

        Vector2 size = BodySize;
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

        Vector2 size = BodySize;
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
