using System;
using UnityEngine;

//게임 창 항상 위(F20) 시스템. 시작 시 설정값대로 창을 항상 위로 올리고, HUD 토글 요청으로 켜고 끈다. 실제 창 제어는 NativeWindow(Windows 빌드 전용)가 한다. 저장하지 않는 런타임 상태.
public class TopmostSystem : Singleton<TopmostSystem>
{
    public event Action<bool> OnTopmostChanged;
    public bool IsTopmost { get; private set; }

    [Header("설정")]
    [SerializeField, Tooltip("게임 시작 시 창을 항상 위로 올릴지 여부")] private bool topmostOnStart = true;

    private void Start()
    {
        if (cannotInitialize) return;
        Apply(topmostOnStart);
    }

    //Publics
    public void SetTopmost(bool topmost)
    {
        if (IsTopmost == topmost) return;
        Apply(topmost);
    }

    public void ToggleTopmost() => SetTopmost(!IsTopmost);

    //Privates
    private void Apply(bool topmost)
    {
        IsTopmost = topmost;
        if (!NativeWindow.SetTopmost(topmost)) Debug.LogWarning("[TopmostSystem] 창 항상 위 적용 실패");
        OnTopmostChanged?.Invoke(topmost);
    }
}
