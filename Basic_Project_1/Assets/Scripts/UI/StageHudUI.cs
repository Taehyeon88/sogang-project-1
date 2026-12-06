using UnityEngine;
using UnityEngine.UI;

//스테이지 표시(전투 창). 스테이지 번호·웨이브 n/전체·남은 시간을 보여 주고, 이전·다음 스테이지 버튼 입력을 StageSystem에 요청으로 전달한다.
//스테이지 고정·항상 위 토글 버튼도 맡아, 요청을 StageSystem·TopmostSystem에 전달하고 켜짐/꺼짐을 라벨 색으로 보여 준다.
public class StageHudUI : MonoBehaviour
{
    public string StageMessage => stageText != null ? stageText.text : string.Empty;
    public string WaveMessage => waveText != null ? waveText.text : string.Empty;
    public string TimerMessage => timerText != null ? timerText.text : string.Empty;
    public Color LockLabelColor => lockLabel != null ? lockLabel.color : Color.clear;
    public Color TopmostLabelColor => topmostLabel != null ? topmostLabel.color : Color.clear;

    [SerializeField] private StageSystem stage;

    [Header("표시")]
    [SerializeField] private Text stageText;
    [SerializeField] private Text waveText;
    [SerializeField] private Text timerText;

    [Header("스테이지 이동")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    [Header("토글")]
    [SerializeField] private TopmostSystem topmost;
    [SerializeField] private Button lockButton;
    [SerializeField] private Text lockLabel;
    [SerializeField] private Button topmostButton;
    [SerializeField] private Text topmostLabel;
    [SerializeField] private Color toggleOnColor = new Color(0.6275f, 0.5255f, 0.3451f, 1f);
    [SerializeField] private Color toggleOffColor = new Color(0.4902f, 0.4549f, 0.4f, 1f);

    private void OnEnable()
    {
        if (previousButton != null) previousButton.onClick.AddListener(OnPreviousClicked);
        if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
        if (lockButton != null) lockButton.onClick.AddListener(OnLockClicked);
        if (topmostButton != null) topmostButton.onClick.AddListener(OnTopmostClicked);
        if (topmost != null) topmost.OnTopmostChanged += RefreshTopmost;
        RefreshTopmost();
        if (stage == null) return;

        stage.OnProgressChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (previousButton != null) previousButton.onClick.RemoveListener(OnPreviousClicked);
        if (nextButton != null) nextButton.onClick.RemoveListener(OnNextClicked);
        if (lockButton != null) lockButton.onClick.RemoveListener(OnLockClicked);
        if (topmostButton != null) topmostButton.onClick.RemoveListener(OnTopmostClicked);
        if (topmost != null) topmost.OnTopmostChanged -= RefreshTopmost;
        if (stage != null) stage.OnProgressChanged -= Refresh;
    }

    private void Update()
    {
        RefreshTimer();
    }

    //Publics
    public void Refresh()
    {
        if (stage == null) return;

        StageSO current = stage.CurrentStage;
        if (stageText != null) stageText.text = current != null ? $"스테이지 {current.Number}" : string.Empty;
        if (waveText != null) waveText.text = $"웨이브 {stage.WaveNumber}/{stage.WaveCount}";
        if (previousButton != null) previousButton.interactable = stage.CanGoPrevious;
        if (nextButton != null) nextButton.interactable = stage.CanGoNext;
        if (lockLabel != null) lockLabel.color = stage.IsStageLocked ? toggleOnColor : toggleOffColor;
        RefreshTimer();
    }

    //Privates
    private void RefreshTopmost()
    {
        if (topmost == null || topmostLabel == null) return;

        topmostLabel.color = topmost.IsTopmost ? toggleOnColor : toggleOffColor;
    }

    private void RefreshTopmost(bool isTopmost)
    {
        RefreshTopmost();
    }

    //전투 중에만 남은 시간을 올림한 초로 보여 준다
    private void RefreshTimer()
    {
        if (timerText == null || stage == null) return;

        bool fighting = stage.State == WaveStateType.ENGAGE;
        timerText.gameObject.SetActive(fighting);
        if (fighting) timerText.text = $"{Mathf.CeilToInt(stage.RemainingTime)}초";
    }

    private void OnPreviousClicked()
    {
        if (stage != null) stage.GoPrevious();
    }

    private void OnNextClicked()
    {
        if (stage != null) stage.GoNext();
    }

    private void OnLockClicked()
    {
        if (stage != null) stage.ToggleStageLock();
    }

    private void OnTopmostClicked()
    {
        if (topmost != null) topmost.ToggleTopmost();
    }
}
