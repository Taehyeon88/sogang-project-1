using System;
using UnityEngine;

//피해 숫자 표시. 프리팹의 텍스트에 숫자·색을 넣고 정해진 시간 동안 위로 떠오르며 옅어진 뒤, 끝났음을 알린다(풀 반납은 DamageTextCreator가 한다).
public class DamageTextView : MonoBehaviour
{
    public bool IsPlaying { get; private set; }
    public string Text => label != null ? label.text : string.Empty;
    public Color TextColor => label != null ? label.color : Color.clear;

    [Header("부품")]
    [SerializeField] private TextMesh label;

    [Header("연출")]
    [SerializeField] private float duration = 0.6f;
    [SerializeField] private float rise = 0.5f;

    private Action<DamageTextView> onFinished;
    private Vector3 start;
    private Color baseColor;
    private float elapsed;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    public void Play(int amount, Color color, Action<DamageTextView> finished)
    {
        label.text = amount.ToString();
        label.color = color;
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
    }
}
