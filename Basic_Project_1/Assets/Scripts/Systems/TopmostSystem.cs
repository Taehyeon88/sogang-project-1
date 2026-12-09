using System;
using UnityEngine;

//게임 창 항상 위(F20) 시스템. 시작 시 설정값대로 창 제목 표시줄·테두리를 없애고 배경을 투명하게 하고(2026-12-06) 창을 항상 위로 올리고, HUD 토글 요청으로 켜고 끈다. 실제 창 제어는 NativeWindow(Windows 빌드 전용)가 한다. 저장하지 않는 런타임 상태.
public class TopmostSystem : Singleton<TopmostSystem>
{
    public event Action<bool> OnTopmostChanged;
    public bool IsTopmost { get; private set; }

    [Header("설정")]
    [SerializeField, Tooltip("게임 시작 시 창을 항상 위로 올릴지 여부")] private bool topmostOnStart = true;
    [SerializeField, Tooltip("게임 시작 시 창 제목 표시줄·테두리를 없앨지 여부(Windows 빌드 전용)")] private bool borderlessOnStart = true;
    [SerializeField, Tooltip("게임 시작 시 창 배경(카메라 배경 알파 0인 부분)을 투명하게 할지 여부(Windows 빌드 전용)")] private bool transparentOnStart = true;
    [SerializeField, Tooltip("투명이 안 될 때(창 모드 게임 최적화가 켜짐) 쓸 불투명 카메라 배경색")] private Color fallbackBackground = new Color(0.09f, 0.1f, 0.14f, 1f);
    [SerializeField, TextArea, Tooltip("창 모드 게임 최적화 끄기 허용을 묻는 문구")] private string optOutMessage = "투명 창: '창 모드 게임 최적화'를\n끄고 다시 시작할까요?";

    [Header("참조")]
    [SerializeField] private Camera worldCamera;
    [SerializeField, Tooltip("창 모드 게임 최적화 끄기 허용을 묻는 팝업")] private ConfirmPopupUI confirmPopup;

    private void Start()
    {
        if (cannotInitialize) return;
        if (borderlessOnStart && !NativeWindow.SetBorderless()) Debug.LogWarning("[TopmostSystem] 창 테두리 제거 실패");
        if (transparentOnStart && !NativeWindow.SetTransparent()) Debug.LogWarning("[TopmostSystem] 창 배경 투명화 실패");
        Apply(topmostOnStart);
        if (WindowShapeSystem.Instance != null) WindowShapeSystem.Instance.Reapply();
        if (transparentOnStart) AskOptOutIfNeeded();
    }

    //Publics
    public void SetTopmost(bool topmost)
    {
        if (IsTopmost == topmost) return;
        Apply(topmost);
    }

    public void ToggleTopmost() => SetTopmost(!IsTopmost);

    //Privates
    //창 모드 게임 최적화가 켜져 있으면 투명이 무시되므로 불투명 배경으로 바꾸고, 끄기 허용을 묻는다(거절하면 이번 실행은 불투명, 다음 실행에서 다시 묻는다)
    private void AskOptOutIfNeeded()
    {
        if (!WindowedOptimizationGuard.IsOptOutNeeded()) return;

        if (worldCamera != null) worldCamera.backgroundColor = fallbackBackground;
        if (confirmPopup != null) confirmPopup.Show(optOutMessage, RestartWithOptOut);
    }

    private void RestartWithOptOut()
    {
        if (!WindowedOptimizationGuard.ApplyAndRestart()) Debug.LogWarning("[TopmostSystem] 창 모드 게임 최적화 끄기 실패");
    }

    private void Apply(bool topmost)
    {
        IsTopmost = topmost;
        if (!NativeWindow.SetTopmost(topmost)) Debug.LogWarning("[TopmostSystem] 창 항상 위 적용 실패");
        OnTopmostChanged?.Invoke(topmost);
    }
}
