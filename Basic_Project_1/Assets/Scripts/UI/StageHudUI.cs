using UnityEngine;
using UnityEngine.UI;

//스테이지 표시(전투 창). 스테이지 번호·웨이브 n/전체·남은 시간을 보여 주고, 이전·다음 스테이지 버튼 입력을 StageSystem에 요청으로 전달한다.
public class StageHudUI : MonoBehaviour
{
    public string StageMessage => stageText != null ? stageText.text : string.Empty;
    public string WaveMessage => waveText != null ? waveText.text : string.Empty;
    public string TimerMessage => timerText != null ? timerText.text : string.Empty;

    [SerializeField] private StageSystem stage;

    [Header("표시")]
    [SerializeField] private Text stageText;
    [SerializeField] private Text waveText;
    [SerializeField] private Text timerText;

    [Header("스테이지 이동")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    private void OnEnable()
    {
        if (previousButton != null) previousButton.onClick.AddListener(OnPreviousClicked);
        if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
        if (stage == null) return;

        stage.OnProgressChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (previousButton != null) previousButton.onClick.RemoveListener(OnPreviousClicked);
        if (nextButton != null) nextButton.onClick.RemoveListener(OnNextClicked);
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
        RefreshTimer();
    }

    //Privates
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
}
