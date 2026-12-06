using System;
using UnityEngine;

//피해 숫자 표시. 프리팹의 텍스트에 숫자·색을 넣고 정해진 시간 동안 위로 떠오르며 옅어진 뒤, 끝났음을 알린다(풀 반납은 DamageTextCreator가 한다). 치명타는 굵은 글씨에 어두운 외곽선(같은 숫자를 8방향으로 밀어 뒤에 깐 복제 텍스트, 처음 필요할 때 한 번 만든다)을 두른다.
public class DamageTextView : MonoBehaviour
{
    public bool IsPlaying { get; private set; }
    public string Text => label != null ? label.text : string.Empty;
    public Color TextColor => label != null ? label.color : Color.clear;
    public bool IsOutlined => outlines != null && outlines.Length > 0 && outlines[0].gameObject.activeSelf;

    [Header("부품")]
    [SerializeField] private TextMesh label;

    [Header("연출")]
    [SerializeField] private float duration = 0.6f;
    [SerializeField] private float rise = 0.5f;

    [Header("치명타 외곽선")]
    [SerializeField, Tooltip("치명타 숫자 외곽선 색")] private Color outlineColor = new Color(0.12f, 0.02f, 0.02f, 1f);
    [SerializeField, Tooltip("외곽선 두께(월드 단위). 복제 텍스트를 이만큼 8방향으로 민다")] private float outlineWidth = 0.02f;

    private static readonly Vector2[] outlineDirections =
    {
        new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f),
        new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f)
    };

    private Action<DamageTextView> onFinished;
    private Vector3 start;
    private Color baseColor;
    private float elapsed;
    private TextMesh[] outlines;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //crit: 치명타면 굵은 글씨 + 외곽선
    public void Play(int amount, Color color, Action<DamageTextView> finished, bool crit = false)
    {
        label.text = amount.ToString();
        label.color = color;
        label.fontStyle = crit ? FontStyle.Bold : FontStyle.Normal;
        SetOutlined(crit);
        baseColor = color;
        start = transform.position;
        elapsed = 0f;
        onFinished = finished;
        IsPlaying = true;
    }

    //시간을 흘려 위로 띄우고 옅게 만든다. 끝나면 완료 콜백을 한 번 부른다
    public void Tick(float deltaTime)
    {
        if (!IsPlaying) return;

        elapsed = Mathf.Min(elapsed + deltaTime, duration);
        float t = duration > 0f ? elapsed / duration : 1f;
        transform.position = start + Vector3.up * (rise * t);
        Color color = baseColor;
        color.a = baseColor.a * (1f - t);
        label.color = color;
        FadeOutlines(1f - t);

        if (t < 1f) return;

        IsPlaying = false;
        Action<DamageTextView> finished = onFinished;
        onFinished = null;
        finished?.Invoke(this);
    }

    //풀 반납 시 진행 상태를 지운다
    public void ResetForReuse()
    {
        IsPlaying = false;
        onFinished = null;
        elapsed = 0f;
        SetOutlined(false);
    }

    //Privates
    //외곽선 복제 텍스트를 켜고 끈다. 켤 때는 지금 숫자·글씨 모양을 따라간다
    private void SetOutlined(bool outlined)
    {
        if (outlined && outlines == null) BuildOutlines();
        if (outlines == null) return;

        foreach (TextMesh outline in outlines)
        {
            outline.gameObject.SetActive(outlined);
            if (!outlined) continue;

            outline.text = label.text;
            outline.fontStyle = label.fontStyle;
            outline.color = outlineColor;
        }
    }

    private void FadeOutlines(float alpha)
    {
        if (outlines == null || !IsOutlined) return;

        Color color = outlineColor;
        color.a = outlineColor.a * alpha;
        foreach (TextMesh outline in outlines) outline.color = color;
    }

    //라벨을 8번 복제해 라벨 바로 뒤(Order −1)에 방향별로 밀어 둔다
    private void BuildOutlines()
    {
        Transform labelTransform = label.transform;
        int order = label.GetComponent<MeshRenderer>().sortingOrder - 1;
        outlines = new TextMesh[outlineDirections.Length];
        for (int i = 0; i < outlineDirections.Length; i++)
        {
            GameObject copy = Instantiate(label.gameObject, labelTransform.parent);
            copy.name = "Outline" + i;
            copy.transform.localPosition = labelTransform.localPosition + (Vector3)(outlineDirections[i] * outlineWidth);
            copy.GetComponent<MeshRenderer>().sortingOrder = order;
            outlines[i] = copy.GetComponent<TextMesh>();
        }
    }
}
