using System.Collections;
using UnityEngine;
using UnityEngine.UI;

//칸 해금 팝업. CellUnlockSystem이 팝업을 열면 보유/필요 유물 조각과 부족 여부를 보여 주고, 예(해금 요청)·아니요·X·바깥 어두운 배경(닫기)만 System에 전달한다. 열려 있는 동안 보유량이 바뀌면 숫자와 예 버튼을 다시 계산한다.
//이 컴포넌트는 항상 켜진 부모에 두고, 화면에 보이는 부분(어두운 배경 + 창)은 panel 자식으로 켜고 끈다(꺼진 오브젝트는 이벤트를 받지 못하므로). 닫을 때는 짧게 페이드아웃한다.
public class CellUnlockPopupUI : MonoBehaviour
{
    public bool IsVisible => panel != null && panel.activeSelf;
    public bool YesInteractable => yesButton != null && yesButton.interactable;
    public string OwnedMessage => ownedText != null ? ownedText.text : string.Empty;
    public string NeedMessage => needText != null ? needText.text : string.Empty;

    [Header("참조")]
    [SerializeField] private CellUnlockSystem system;
    [SerializeField] private FragmentSystem fragments;

    [Header("화면")]
    [SerializeField, Tooltip("어두운 배경과 창을 담은 자식. 팝업이 열릴 때만 켠다")] private GameObject panel;
    [SerializeField, Tooltip("panel의 페이드용 CanvasGroup. 비우면 페이드 없이 바로 끈다")] private CanvasGroup panelGroup;
    [SerializeField] private Text ownedText;
    [SerializeField] private Text needText;
    [SerializeField, Tooltip("유물 조각이 모자랄 때만 켜는 경고 줄")] private GameObject warningObject;
    [SerializeField] private CanvasGroup yesGroup;

    [Header("버튼")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;
    [SerializeField] private Button closeButton;
    [SerializeField, Tooltip("창 바깥 어두운 배경. 누르면 닫는다")] private Button dimButton;

    [Header("색·연출")]
    [SerializeField, Tooltip("보유량이 충분할 때 보유 숫자 색(시안 #E6C27A)")] private Color enoughColor = new Color(0.902f, 0.761f, 0.478f, 1f);
    [SerializeField, Tooltip("보유량이 부족할 때 보유 숫자 색(시안 #D0766A)")] private Color poorColor = new Color(0.816f, 0.463f, 0.416f, 1f);
    [SerializeField, Range(0f, 1f), Tooltip("부족해서 비활성인 예 버튼의 불투명도(시안 40%)")] private float disabledAlpha = 0.4f;
    [SerializeField, Min(0f), Tooltip("닫을 때 팝업과 배경이 사라지는 시간(초). 0이면 바로 끈다(시안 0.12)")] private float fadeOutDuration = 0.12f;

    private CellUnlockSystem subscribedSystem;
    private FragmentSystem subscribedFragments;
    private Coroutine fading;

    private void OnEnable()
    {
        subscribedSystem = system;
        subscribedFragments = fragments;
        if (subscribedSystem != null) subscribedSystem.OnPopupChanged += OnPopupChanged;
        if (subscribedFragments != null) subscribedFragments.OnFragmentsChanged += OnFragmentsChanged;

        if (yesButton != null) yesButton.onClick.AddListener(OnYes);
        if (noButton != null) noButton.onClick.AddListener(OnClose);
        if (closeButton != null) closeButton.onClick.AddListener(OnClose);
        if (dimButton != null) dimButton.onClick.AddListener(OnClose);

        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (subscribedSystem != null) subscribedSystem.OnPopupChanged -= OnPopupChanged;
        if (subscribedFragments != null) subscribedFragments.OnFragmentsChanged -= OnFragmentsChanged;
        subscribedSystem = null;
        subscribedFragments = null;

        if (yesButton != null) yesButton.onClick.RemoveListener(OnYes);
        if (noButton != null) noButton.onClick.RemoveListener(OnClose);
        if (closeButton != null) closeButton.onClick.RemoveListener(OnClose);
        if (dimButton != null) dimButton.onClick.RemoveListener(OnClose);

        fading = null;
    }

    //Privates
    private void OnPopupChanged(bool open, Vector2Int cell)
    {
        if (open) Show();
        else Hide();
    }

    private void OnFragmentsChanged(int amount)
    {
        if (system != null && system.IsPopupOpen) Refresh();
    }

    private void Show()
    {
        if (fading != null)
        {
            StopCoroutine(fading);
            fading = null;
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 1f;
            panelGroup.blocksRaycasts = true;
        }
        if (panel != null) panel.SetActive(true);
        Refresh();
    }

    //닫을 때: 바로 입력을 막는 일 없이(System은 이미 닫힘) 짧게 사라진 뒤 끈다
    private void Hide()
    {
        if (panel == null || !panel.activeSelf) return;

        if (panelGroup == null || fadeOutDuration <= 0f || !isActiveAndEnabled)
        {
            panel.SetActive(false);
            return;
        }

        panelGroup.blocksRaycasts = false;
        fading = StartCoroutine(FadeOut());
    }

    private IEnumerator FadeOut()
    {
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            panelGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
            yield return null;
        }

        panel.SetActive(false);
        fading = null;
    }

    //보유/필요 숫자, 부족 경고, 예 버튼 활성을 다시 그린다
    private void Refresh()
    {
        if (system == null) return;

        bool canAfford = system.CanAfford;
        if (ownedText != null)
        {
            ownedText.text = system.Owned.ToString();
            ownedText.color = canAfford ? enoughColor : poorColor;
        }
        if (needText != null) needText.text = $"/ {system.Cost}";
        if (warningObject != null) warningObject.SetActive(!canAfford);
        if (yesButton != null) yesButton.interactable = canAfford;
        if (yesGroup != null) yesGroup.alpha = canAfford ? 1f : disabledAlpha;
    }

    //예: 버튼을 먼저 잠가 연타를 막고 해금을 요청한다
    private void OnYes()
    {
        if (yesButton != null) yesButton.interactable = false;
        if (system != null) system.ConfirmUnlock();
    }

    private void OnClose()
    {
        if (system != null) system.ClosePopup();
    }
}
