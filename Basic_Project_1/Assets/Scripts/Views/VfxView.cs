using System;
using UnityEngine;

//전투 이펙트 한 개. 컷(VfxCue)의 위치·크기를 적용해 SpriteFrameAnimator로 재생하고, 한 번 재생이 끝나거나 컷의 재생 시간이 지나면 완료 콜백을 한 번 부른다(풀 반납은 VfxCreator가 한다). 컷의 재생 시간이 0인 반복 클립은 한 바퀴만 돈다.
public class VfxView : MonoBehaviour
{
    public bool IsPlaying { get; private set; }
    public VfxCue Cue { get; private set; }

    [Header("부품")]
    [SerializeField] private SpriteFrameAnimator animator;

    private Action<VfxView> onFinished;
    private float elapsed;
    private float lifetime;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //position에 컷의 오프셋을 더한 자리에서 컷의 클립을 재생한다
    public void Play(VfxCue cue, Vector3 position, Action<VfxView> finished = null)
    {
        Cue = cue;
        onFinished = finished;
        elapsed = 0f;
        lifetime = cue.Duration > 0f ? cue.Duration : GetOneShotSeconds(cue.Clip);
        transform.position = position + cue.Offset;
        transform.localScale = Vector3.one * cue.Scale;
        animator.Play(cue.Clip);
        IsPlaying = true;
    }

    //시간을 흘려 끝났는지 본다. 끝나면 이펙트를 멈추고 완료 콜백을 한 번 부른다
    public void Tick(float deltaTime)
    {
        if (!IsPlaying) return;

        elapsed += deltaTime;
        bool finished = Cue.Duration > 0f ? elapsed >= lifetime : !animator.IsPlaying || elapsed >= lifetime;
        if (!finished) return;

        IsPlaying = false;
        animator.Stop();
        Action<VfxView> callback = onFinished;
        onFinished = null;
        callback?.Invoke(this);
    }

    //풀에 돌려놓기 전 상태를 지운다
    public void ResetForReuse()
    {
        IsPlaying = false;
        Cue = null;
        onFinished = null;
        elapsed = 0f;
        lifetime = 0f;
        transform.localScale = Vector3.one;
        animator.Stop();
    }

    //Privates
    //재생 시간이 0인 컷의 최대 수명: 클립 한 바퀴 시간(반복 클립이 영원히 남지 않게 한다)
    private static float GetOneShotSeconds(VfxClipSO clip)
    {
        float total = 0f;
        if (clip == null || clip.FrameSeconds == null) return total;

        foreach (float seconds in clip.FrameSeconds) total += Mathf.Max(seconds, 0.0001f);
        return total;
    }
}
