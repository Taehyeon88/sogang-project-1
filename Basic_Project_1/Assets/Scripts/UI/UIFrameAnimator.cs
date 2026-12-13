using UnityEngine;
using UnityEngine.UI;

//VfxClipSO를 UI Image에서 프레임 단위로 재생한다(SpriteFrameAnimator의 UI판, unscaled time이라 일시정지 중에도 돈다). 반복 클립은 계속 돌고, 한 번짜리는 마지막 프레임에서 멈추며 이미지를 숨긴다.
[RequireComponent(typeof(Image))]
public class UIFrameAnimator : MonoBehaviour
{
    public bool IsPlaying { get; private set; }
    public int FrameIndex { get; private set; }

    [Header("부품")]
    [SerializeField, Tooltip("비우면 같은 오브젝트의 Image를 쓴다")] private Image target;

    private VfxClipSO clip;
    private float timer;

    private void Update()
    {
        Tick(Time.unscaledDeltaTime);
    }

    //Publics
    //클립을 startFrame부터 재생한다. 클립이 비었으면 이미지를 숨긴다
    public void Play(VfxClipSO newClip, int startFrame = 0)
    {
        clip = newClip;
        timer = 0f;
        if (target == null) target = GetComponent<Image>();

        if (clip == null || clip.Frames == null || clip.Frames.Length == 0)
        {
            FrameIndex = 0;
            Stop();
            return;
        }

        FrameIndex = Mathf.Clamp(startFrame, 0, clip.Frames.Length - 1);
        IsPlaying = true;
        target.raycastTarget = false;
        target.preserveAspect = true;
        target.sprite = clip.Frames[FrameIndex];
        target.enabled = true;
    }

    public void Stop()
    {
        IsPlaying = false;
        clip = null;
        if (target != null) target.enabled = false;
    }

    //시간을 흘려 프레임을 넘긴다(재생 중일 때만)
    public void Tick(float deltaTime)
    {
        if (!IsPlaying) return;

        timer += deltaTime;
        int last = clip.Frames.Length - 1;
        while (timer >= GetSeconds(FrameIndex))
        {
            timer -= GetSeconds(FrameIndex);
            if (FrameIndex >= last)
            {
                if (!clip.Loop)
                {
                    Stop();
                    return;
                }
                FrameIndex = 0;
            }
            else
            {
                FrameIndex++;
            }
            target.sprite = clip.Frames[FrameIndex];
        }
    }

    //Privates
    //프레임 시간이 없거나 0 이하면 무한 루프를 막으려고 아주 작은 값으로 본다
    private float GetSeconds(int index)
    {
        float[] seconds = clip.FrameSeconds;
        float value = seconds != null && index < seconds.Length ? seconds[index] : 0f;
        return Mathf.Max(value, 0.0001f);
    }
}
