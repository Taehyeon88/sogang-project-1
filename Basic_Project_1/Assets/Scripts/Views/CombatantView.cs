using System.Collections;
using UnityEngine;

//전투 개체의 공통 표시(추상). 직업/적 색 직사각형, 머리 위 이름과 체력 바, 피격 흰색 깜빡임, 피해 숫자를 월드에 그린다. 상태는 CombatActor에서 읽기만 한다.
public abstract class CombatantView : MonoBehaviour
{
    public CombatActor Actor { get; private set; }
    public string LabelText => nameText != null ? nameText.text : string.Empty;
    public float HpFillRatio => hpFill != null ? hpFill.localScale.x / hpBarWidth : 0f;
    public bool IsVisible => visualRoot != null && visualRoot.gameObject.activeSelf;

    protected Transform VisualRoot => visualRoot;
    protected SpriteRenderer Body => body;

    private const float hpBarWidth = 0.5f;
    private const float hpBarHeight = 0.06f;
    private const float hpBarGap = 0.08f;
    private const float nameGap = 0.16f;
    private const float flashSeconds = 0.1f;
    private const float popupSeconds = 0.6f;
    private const float popupRise = 0.5f;

    private static readonly Color hpBackColor = new Color(0.08f, 0.08f, 0.08f, 1f);
    private static readonly Color damageColor = new Color(1f, 0.92f, 0.3f, 1f);
    private static readonly Color buffedDamageColor = new Color(1f, 0.5f, 0.12f, 1f);

    private Transform visualRoot;
    private SpriteRenderer body;
    private Transform hpFill;
    private TextMesh nameText;
    private Color baseColor;
    private float groundY;
    private float bodyHeight;

    //Publics
    public void Refresh()
    {
        if (Actor == null) return;

        transform.position = new Vector3(Actor.X, groundY, 0f);

        float ratio = Actor.MaxHP > 0f ? Mathf.Clamp01(Actor.HP / Actor.MaxHP) : 0f;
        hpFill.localScale = new Vector3(hpBarWidth * ratio, hpBarHeight, 1f);
        hpFill.localPosition = new Vector3((ratio - 1f) * hpBarWidth * 0.5f, bodyHeight + hpBarGap, 0f);

        SetVisible(Actor.IsAlive);
    }

    //피해 숫자 색. 공격자가 시너지로 공격력이 오른 유닛이면 버프 색
    public static Color GetDamageColor(bool buffed)
    {
        return buffed ? buffedDamageColor : damageColor;
    }

    //피격 표시: 0.1초 흰색 깜빡임 + 위로 떠오르는 피해 숫자(재생은 Play 모드에서만). buffed면 숫자를 버프 색으로 표시
    public void ShowDamage(float damage, bool buffed = false)
    {
        if (!Application.isPlaying) return;

        StartCoroutine(FlashRoutine());
        StartCoroutine(PopupRoutine(Mathf.RoundToInt(damage), buffed));
    }

    //Protecteds
    protected void Build(CombatActor actor, string label, Color color, Sprite sprite, Vector2 size,
        float groundY, Color hpColor)
    {
        Actor = actor;
        this.groundY = groundY;
        baseColor = color;
        bodyHeight = size.y;

        visualRoot = new GameObject("Visual").transform;
        visualRoot.SetParent(transform, false);

        body = CreateSprite(visualRoot, "Body", sprite != null ? sprite : PlaceholderSprites.White, color, 0);
        body.transform.localScale = new Vector3(size.x, size.y, 1f);

        Transform hpBack = CreateSprite(visualRoot, "HpBack", PlaceholderSprites.White, hpBackColor, 1).transform;
        hpBack.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
        hpBack.localPosition = new Vector3(0f, bodyHeight + hpBarGap, 0f);

        hpFill = CreateSprite(visualRoot, "HpFill", PlaceholderSprites.White, hpColor, 2).transform;

        nameText = PlaceholderSprites.CreateText(visualRoot, "Name", label, 0.03f, Color.white, 3);
        nameText.transform.localPosition = new Vector3(0f, bodyHeight + hpBarGap + nameGap, 0f);

        Refresh();
    }

    //Privates
    private static SpriteRenderer CreateSprite(Transform parent, string objectName, Sprite sprite, Color color, int sortingOrder)
    {
        GameObject spriteObject = new(objectName, typeof(SpriteRenderer));
        spriteObject.transform.SetParent(parent, false);

        SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private void SetVisible(bool visible)
    {
        if (visualRoot.gameObject.activeSelf != visible) visualRoot.gameObject.SetActive(visible);
    }

    private IEnumerator FlashRoutine()
    {
        body.color = Color.white;
        yield return new WaitForSeconds(flashSeconds);
        body.color = baseColor;
    }

    private IEnumerator PopupRoutine(int amount, bool buffed)
    {
        TextMesh popup = PlaceholderSprites.CreateText(transform, "Damage", amount.ToString(), 0.04f,
            GetDamageColor(buffed), 10);
        popup.transform.localPosition = new Vector3(0f, bodyHeight + hpBarGap + nameGap + 0.2f, 0f);

        Vector3 start = popup.transform.localPosition;
        Color color = popup.color;
        float elapsed = 0f;
        while (elapsed < popupSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popupSeconds);
            popup.transform.localPosition = start + Vector3.up * (popupRise * t);
            color.a = 1f - t;
            popup.color = color;
            yield return null;
        }
        Destroy(popup.gameObject);
    }
}
