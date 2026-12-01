using System.Collections;
using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·색·스프라이트)로 몸체를 그린다. 스프라이트가 없으면 직업 색의 2:1 직사각형을 쓴다. 배치가 바뀐 유닛은 0.5초 발광하고, 호버되면 외곽이 강조되며, 빙고가 완성되면 버프 후광이 뜬다.
public class UnitView : CombatantView
{
    public int SourceWeaponId { get; private set; } = -1;
    public int GlowPlayCount { get; private set; }
    public int BuffEffectPlayCount { get; private set; }
    public bool IsHighlighted => highlight != null && highlight.gameObject.activeSelf;
    public bool IsAttackBuffed { get; private set; }

    private const float glowSeconds = 0.5f;
    private const float glowGrow = 0.5f;
    private const float buffSeconds = 0.8f;
    private const float buffRise = 0.4f;

    private static readonly Color hpColor = new Color(0.3f, 0.9f, 0.35f, 1f);
    private static readonly Color glowColor = new Color(1f, 0.9f, 0.3f, 0.85f);
    private static readonly Color highlightColor = new Color(1f, 0.95f, 0.2f, 0.9f);
    private static readonly Color buffColor = new Color(0.4f, 1f, 0.5f, 0.8f);

    private SpriteRenderer glow;
    private SpriteRenderer highlight;
    private SpriteRenderer buffAura;
    private Coroutine glowRoutine;
    private Coroutine buffRoutine;

    public void Initialize(CombatActor actor, UnitClassSO unitClass, float groundY, int sourceWeaponId = -1)
    {
        SourceWeaponId = sourceWeaponId;
        Build(actor, unitClass.ClassName, unitClass.BodyColor, unitClass.Sprite,
            PlaceholderSprites.DefaultBodySize, groundY, hpColor);
    }

    //Publics
    //배치가 바뀐 유닛 표시: 몸체 뒤 후광이 커지며 옅어진다. 일시정지(timeScale 0) 중에도 보이도록 unscaled time을 쓴다(재생은 Play 모드에서만)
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

    //호버 강조: 몸체 뒤에 노란 외곽 사각형을 켜고 끈다
    public void SetHighlighted(bool highlighted)
    {
        if (highlighted) EnsureHighlight();
        if (highlight != null) highlight.gameObject.SetActive(highlighted);
    }

    //시너지로 공격력이 기본보다 오른 유닛인지(이 유닛이 낸 피해 숫자의 색을 바꾼다)
    public void SetAttackBuffed(bool buffed)
    {
        IsAttackBuffed = buffed;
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
    private SpriteRenderer CreateBackSprite(string objectName, int sortingOrder)
    {
        GameObject spriteObject = new(objectName, typeof(SpriteRenderer));
        spriteObject.transform.SetParent(VisualRoot, false);

        SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
        renderer.sprite = PlaceholderSprites.White;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private void EnsureGlow()
    {
        if (glow != null) return;

        glow = CreateBackSprite("Glow", -1);
    }

    private void EnsureHighlight()
    {
        if (highlight != null) return;

        highlight = CreateBackSprite("Highlight", -2);
        highlight.color = highlightColor;
        Vector3 bodyScale = Body.transform.localScale;
        highlight.transform.localScale = new Vector3(bodyScale.x * 1.35f, bodyScale.y * 1.12f, 1f);
        highlight.transform.localPosition = new Vector3(0f, bodyScale.y * -0.04f, 0f);
        highlight.gameObject.SetActive(false);
    }

    private void EnsureBuffAura()
    {
        if (buffAura != null) return;

        buffAura = CreateBackSprite("BuffAura", -1);
    }

    private IEnumerator GlowRoutine()
    {
        EnsureGlow();
        glow.gameObject.SetActive(true);

        Vector3 baseScale = Body.transform.localScale;
        float elapsed = 0f;
        while (elapsed < glowSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / glowSeconds);

            glow.transform.localScale = new Vector3(baseScale.x * (1.4f + glowGrow * t), baseScale.y * (1.1f + glowGrow * t * 0.5f), 1f);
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
        EnsureBuffAura();
        buffAura.gameObject.SetActive(true);

        Vector3 baseScale = Body.transform.localScale;
        float elapsed = 0f;
        while (elapsed < buffSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / buffSeconds);

            buffAura.transform.localScale = new Vector3(baseScale.x * 1.5f, baseScale.y * (1.1f + 0.6f * t), 1f);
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
