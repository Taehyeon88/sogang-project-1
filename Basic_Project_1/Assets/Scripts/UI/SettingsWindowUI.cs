using UnityEngine;
using UnityEngine.UI;

//설정 창. 해상도(기본/절반) 선택, 항상 위 토글, 사운드 볼륨·백그라운드 재생 토글 요청을 ResolutionSystem·TopmostSystem·SfxSystem에 전달하고, 선택·켜짐 상태를 라벨 색으로 보여 준다. [닫기]로 닫는다. 화면을 가리는 막 없이 패널만 뜬다.
public class SettingsWindowUI : MonoBehaviour
{
    public bool IsOpen => gameObject.activeSelf;
    public Color FullResLabelColor => fullResLabel != null ? fullResLabel.color : Color.clear;
    public Color HalfResLabelColor => halfResLabel != null ? halfResLabel.color : Color.clear;
    public Color TopmostLabelColor => topmostLabel != null ? topmostLabel.color : Color.clear;
    public Color BackgroundLabelColor => backgroundLabel != null ? backgroundLabel.color : Color.clear;

    [Header("참조")]
    [SerializeField] private ResolutionSystem resolution;
    [SerializeField] private TopmostSystem topmost;
    [SerializeField] private SfxSystem sfx;

    [Header("해상도")]
    [SerializeField] private Button fullResButton;
    [SerializeField] private Text fullResLabel;
    [SerializeField] private Button halfResButton;
    [SerializeField] private Text halfResLabel;

    [Header("항상 위")]
    [SerializeField] private Button topmostButton;
    [SerializeField] private Text topmostLabel;

    [Header("사운드")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button backgroundButton;
    [SerializeField] private Text backgroundLabel;

    [Header("공통")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Color toggleOnColor = new Color(0.6275f, 0.5255f, 0.3451f, 1f);
    [SerializeField] private Color toggleOffColor = new Color(0.4902f, 0.4549f, 0.4f, 1f);

    private void OnEnable()
    {
        if (fullResButton != null) fullResButton.onClick.AddListener(OnFullResClicked);
        if (halfResButton != null) halfResButton.onClick.AddListener(OnHalfResClicked);
        if (topmostButton != null) topmostButton.onClick.AddListener(OnTopmostClicked);
        if (backgroundButton != null) backgroundButton.onClick.AddListener(OnBackgroundClicked);
        if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (resolution != null) resolution.OnHalfChanged += Refresh;
        if (topmost != null) topmost.OnTopmostChanged += Refresh;
        if (sfx != null)
        {
            sfx.OnVolumeChanged += OnVolumeChanged;
            sfx.OnBackgroundChanged += Refresh;
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (fullResButton != null) fullResButton.onClick.RemoveListener(OnFullResClicked);
        if (halfResButton != null) halfResButton.onClick.RemoveListener(OnHalfResClicked);
        if (topmostButton != null) topmostButton.onClick.RemoveListener(OnTopmostClicked);
        if (backgroundButton != null) backgroundButton.onClick.RemoveListener(OnBackgroundClicked);
        if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (resolution != null) resolution.OnHalfChanged -= Refresh;
        if (topmost != null) topmost.OnTopmostChanged -= Refresh;
        if (sfx != null)
        {
            sfx.OnVolumeChanged -= OnVolumeChanged;
            sfx.OnBackgroundChanged -= Refresh;
        }
    }

    //Publics
    public void Open() => gameObject.SetActive(true);

    public void Close() => gameObject.SetActive(false);

    public void Toggle() => gameObject.SetActive(!gameObject.activeSelf);

    public void Refresh()
    {
        bool isHalf = resolution != null && resolution.IsHalf;
        SetColor(fullResLabel, resolution != null && !isHalf);
        SetColor(halfResLabel, isHalf);
        SetColor(topmostLabel, topmost != null && topmost.IsTopmost);
        SetColor(backgroundLabel, sfx != null && sfx.IsBackgroundOn);
        if (volumeSlider != null && sfx != null) volumeSlider.SetValueWithoutNotify(sfx.Volume);
    }

    //Privates
    private void OnFullResClicked()
    {
        if (resolution != null) resolution.SetHalf(false);
    }

    private void OnHalfResClicked()
    {
        if (resolution != null) resolution.SetHalf(true);
    }

    private void OnTopmostClicked()
    {
        if (topmost != null) topmost.ToggleTopmost();
    }

    private void OnBackgroundClicked()
    {
        if (sfx != null) sfx.ToggleBackground();
    }

    private void OnVolumeSliderChanged(float value)
    {
        if (sfx != null) sfx.SetVolume(value);
    }

    private void OnVolumeChanged(float volume)
    {
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
    }

    private void Refresh(bool changed) => Refresh();

    private void SetColor(Text label, bool on)
    {
        if (label != null) label.color = on ? toggleOnColor : toggleOffColor;
    }
}
