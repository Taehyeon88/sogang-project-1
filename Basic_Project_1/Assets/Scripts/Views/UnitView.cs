using System.Collections;
using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·색·스프라이트)로 몸체를 그린다. 스프라이트가 없으면 직업 색의 2:1 직사각형을 쓴다. 배치가 바뀐 유닛은 0.5초 발광한다.
public class UnitView : CombatantView
{
    public int SourceWeaponId { get; private set; } = -1;
    public int GlowPlayCount { get; private set; }

    private const float glowSeconds = 0.5f;
    private const float glowGrow = 0.5f;

    private static readonly Color hpColor = new Color(0.3f, 0.9f, 0.35f, 1f);
    private static readonly Color glowColor = new Color(1f, 0.9f, 0.3f, 0.85f);

    private SpriteRenderer glow;
    private Coroutine glowRoutine;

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

    //Privates
    private void EnsureGlow()
    {
        if (glow != null) return;

        GameObject glowObject = new("Glow", typeof(SpriteRenderer));
        glowObject.transform.SetParent(VisualRoot, false);

        glow = glowObject.GetComponent<SpriteRenderer>();
        glow.sprite = PlaceholderSprites.White;
        glow.sortingOrder = -1;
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
}
