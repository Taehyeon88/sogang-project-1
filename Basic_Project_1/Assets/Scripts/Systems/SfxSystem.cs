using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//효과음 시스템(F22). 드래그·창·판매·강화·빙고 알림을 받아 효과음을 재생하고, 씬의 모든 Button에 클릭음을 붙인다. 볼륨과 백그라운드 재생 여부를 소유하며(저장하지 않는 런타임 상태) AudioListener.volume으로 반영한다.
//조작할 때만 소리를 낸다: 빙고는 직접 놓을 때만 울리고(자동 배치로 온 알림은 같은 프레임에 비운다), 자동 진행 이벤트에는 소리가 없다. 재생할 클립이 비어 있으면 조용히 넘어간다.
public class SfxSystem : Singleton<SfxSystem>
{
    public event Action<float> OnVolumeChanged;
    public event Action<bool> OnBackgroundChanged;
    public float Volume { get; private set; } = 1f;
    public bool IsBackgroundOn { get; private set; } = true;

    [Header("데이터")]
    [SerializeField] private SfxLibrarySO library;
    [SerializeField, Tooltip("효과음 재생기. 비우면 이 오브젝트에서 찾거나 새로 붙인다")] private AudioSource source;

    [Header("참조")]
    [SerializeField] private DragDropSystem dragDrop;
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField] private WindowSystem window;
    [SerializeField] private HighlightSystem highlight;

    [Header("클릭음")]
    [SerializeField, Tooltip("클릭음을 붙이지 않을 버튼(자체 소리가 있는 버튼 등)")] private Button[] clickExcluded;

    private AudioSource pitchSource;
    private DragDropSystem subscribedDragDrop;
    private EnhanceSystem subscribedEnhance;
    private WindowSystem subscribedWindow;
    private HighlightSystem subscribedHighlight;
    private readonly List<Button> clickButtons = new();
    private int pendingBingoLines;
    private bool focused = true;
    private float lastInvalidTime = float.NegativeInfinity;
    private float lastClickTime = float.NegativeInfinity;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        Volume = library != null ? Mathf.Clamp01(library.DefaultVolume) : 1f;
        if (source == null) source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        pitchSource = gameObject.AddComponent<AudioSource>();
        pitchSource.playOnAwake = false;
        ApplyListenerVolume();
    }

    private void OnEnable()
    {
        subscribedDragDrop = dragDrop;
        subscribedEnhance = enhance;
        subscribedWindow = window;
        subscribedHighlight = highlight;

        if (subscribedDragDrop != null)
        {
            subscribedDragDrop.OnPickedUp += OnPickedUp;
            subscribedDragDrop.OnRotated += OnRotated;
            subscribedDragDrop.OnDropped += OnDropped;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced += OnEnhanced;
            subscribedEnhance.OnSold += OnSold;
        }
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnWindowToggled;
        if (subscribedHighlight != null) subscribedHighlight.OnBingoCompleted += OnBingoCompleted;
    }

    private void OnDisable()
    {
        if (subscribedDragDrop != null)
        {
            subscribedDragDrop.OnPickedUp -= OnPickedUp;
            subscribedDragDrop.OnRotated -= OnRotated;
            subscribedDragDrop.OnDropped -= OnDropped;
        }
        if (subscribedEnhance != null)
        {
            subscribedEnhance.OnEnhanced -= OnEnhanced;
            subscribedEnhance.OnSold -= OnSold;
        }
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnWindowToggled;
        if (subscribedHighlight != null) subscribedHighlight.OnBingoCompleted -= OnBingoCompleted;
        subscribedDragDrop = null;
        subscribedEnhance = null;
        subscribedWindow = null;
        subscribedHighlight = null;
    }

    private void Start()
    {
        if (cannotInitialize) return;
        AttachClickSounds();
    }

    private void LateUpdate()
    {
        pendingBingoLines = 0;
    }

    protected override void OnDestroy()
    {
        foreach (Button button in clickButtons)
        {
            if (button != null) button.onClick.RemoveListener(OnButtonClicked);
        }
        clickButtons.Clear();
        base.OnDestroy();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        focused = hasFocus;
        ApplyListenerVolume();
    }

    //Publics
    //볼륨을 0~1로 맞춰 바꾸고 알린다. 저장하지 않는다
    public void SetVolume(float volume)
    {
        float next = Mathf.Clamp01(volume);
        if (Mathf.Approximately(next, Volume)) return;

        Volume = next;
        ApplyListenerVolume();
        OnVolumeChanged?.Invoke(Volume);
    }

    public void SetBackground(bool on)
    {
        if (IsBackgroundOn == on) return;

        IsBackgroundOn = on;
        ApplyListenerVolume();
        OnBackgroundChanged?.Invoke(on);
    }

    public void ToggleBackground() => SetBackground(!IsBackgroundOn);

    //Privates
    private void ApplyListenerVolume()
    {
        AudioListener.volume = SfxRules.EffectiveVolume(Volume, IsBackgroundOn, focused);
    }

    //씬의 모든 버튼(비활성 포함)에 클릭음을 붙인다. 제외 목록의 버튼은 건너뛴다
    private void AttachClickSounds()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button button in buttons)
        {
            if (clickExcluded != null && Array.IndexOf(clickExcluded, button) >= 0) continue;

            button.onClick.AddListener(OnButtonClicked);
            clickButtons.Add(button);
        }
    }

    private void OnButtonClicked()
    {
        if (library == null) return;
        PlayCooled(library.Click, ref lastClickTime);
    }

    private void OnPickedUp(ItemInstance item)
    {
        PlayRandom(PickUpClips(MaterialOf(item)));
    }

    private void OnRotated()
    {
        if (library != null) Play(library.Rotate);
    }

    private void OnDropped(ItemInstance item, DropOutcomeType outcome)
    {
        switch (outcome)
        {
            case DropOutcomeType.PLACED:
            case DropOutcomeType.ENHANCE_SLOT:
                PlayRandom(DropClips(MaterialOf(item)));
                break;
            case DropOutcomeType.REPLACED:
                PlayRandom(DropClips(MaterialOf(item)));
                if (library != null) StartCoroutine(PlayDelayed(library.Store, library.StoreDelay));
                break;
            case DropOutcomeType.STORED:
                if (library != null) Play(library.Store);
                break;
            default:
                if (library != null) PlayCooled(library.Invalid, ref lastInvalidTime);
                break;
        }

        if (pendingBingoLines > 0)
        {
            PlayBingo(pendingBingoLines);
            pendingBingoLines = 0;
        }
    }

    //자동 배치에서도 오는 알림이므로 줄 수만 저장하고, 직접 놓은 OnDropped에서만 소리를 낸다(LateUpdate에서 비움)
    private void OnBingoCompleted(IReadOnlyList<BingoLine> lines)
    {
        pendingBingoLines = lines != null ? lines.Count : 0;
    }

    private void OnWindowToggled(bool open)
    {
        if (library != null) Play(library.InventoryToggle);
    }

    private void OnSold(ItemInstance item, int price)
    {
        if (library != null) Play(library.Sell);
    }

    private void OnEnhanced(ItemInstance item, bool success)
    {
        if (library != null) Play(success ? library.EnhanceSuccess : library.EnhanceFail);
    }

    private void PlayBingo(int lines)
    {
        if (library == null || library.Bingo == null || pitchSource == null) return;

        pitchSource.pitch = SfxRules.BingoPitch(lines, library.BingoPitchStep);
        pitchSource.PlayOneShot(library.Bingo);
    }

    private IEnumerator PlayDelayed(AudioClip clip, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        Play(clip);
    }

    private void PlayCooled(AudioClip clip, ref float lastTime)
    {
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (!SfxRules.IsOffCooldown(lastTime, now, library.RepeatCooldown)) return;

        lastTime = now;
        Play(clip);
    }

    private void PlayRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        Play(clips[UnityEngine.Random.Range(0, clips.Length)]);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && source != null) source.PlayOneShot(clip);
    }

    private static SfxMaterialType MaterialOf(ItemInstance item)
    {
        return SfxRules.MaterialOf(item != null ? DropRoller.GetCategory(item.Data) : ItemCategoryType.SUPPORT);
    }

    private AudioClip[] PickUpClips(SfxMaterialType material)
    {
        if (library == null) return null;

        switch (material)
        {
            case SfxMaterialType.METAL: return library.MetalPickUp;
            case SfxMaterialType.STONE: return library.StonePickUp;
            default: return library.WoodPickUp;
        }
    }

    private AudioClip[] DropClips(SfxMaterialType material)
    {
        if (library == null) return null;

        switch (material)
        {
            case SfxMaterialType.METAL: return library.MetalDrop;
            case SfxMaterialType.STONE: return library.StoneDrop;
            default: return library.WoodDrop;
        }
    }
}
