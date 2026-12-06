using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

//웨이브 통계 오버레이(화면 구석). 진행 중 웨이브의 경과 시간·누적 피해량과 최근 웨이브 기록(처치 시간·직전 대비 증감·피해·DPS·유닛 수·배치 변경 표시)을 한 덩어리 글로 보여 준다. 표시만 담당하고 입력은 StatsSystem이 읽는다.
public class StatsOverlayUI : MonoBehaviour
{
    public bool IsContentVisible => panel != null && panel.activeSelf;
    public string BodyText => bodyText != null ? bodyText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private StatsSystem stats;
    [SerializeField] private BattleSystem battle;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text bodyText;

    private StatsSystem subscribed;

    private void OnEnable()
    {
        subscribed = stats;
        if (subscribed != null)
        {
            subscribed.OnRecordsChanged += Refresh;
            subscribed.OnVisibilityChanged += SetContentVisible;
            SetContentVisible(subscribed.OverlayVisible);
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (subscribed == null) return;

        subscribed.OnRecordsChanged -= Refresh;
        subscribed.OnVisibilityChanged -= SetContentVisible;
        subscribed = null;
    }

    private void Update()
    {
        Refresh();
    }

    //Publics
    //진행 중 줄과 기록 줄로 본문을 다시 만든다(글이 같으면 건드리지 않는다)
    public void Refresh()
    {
        if (bodyText == null) return;

        string text = BuildText();
        if (bodyText.text != text) bodyText.text = text;
    }

    //Privates
    private void SetContentVisible(bool visible)
    {
        if (panel != null) panel.SetActive(visible);
    }

    private string BuildText()
    {
        StringBuilder builder = new();
        builder.Append(WaveStatsFormatter.Header).Append('\n');

        bool inWave = battle != null && battle.WaveIndex > 0 && battle.State == WaveStateType.ENGAGE;
        builder.Append(inWave
            ? WaveStatsFormatter.FormatLive(stats != null ? stats.CurrentStageNumber : 0, stats != null ? stats.CurrentStageWave : 0,
                battle.WaveIndex, battle.WaveElapsed, battle.WaveDamage)
            : WaveStatsFormatter.FormatWaiting());

        IReadOnlyList<WaveRecord> records = stats != null ? stats.Records : null;
        if (records == null) return builder.ToString();

        //최신 기록이 위로 오도록 거꾸로 출력한다
        for (int i = records.Count - 1; i >= 0; i--)
        {
            builder.Append('\n').Append(WaveStatsFormatter.FormatRecord(records[i]));
        }
        return builder.ToString();
    }
}
