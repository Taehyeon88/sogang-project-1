using System;
using System.Collections;
using UnityEngine;

//게임 창 해상도 시스템. 설정 창 요청으로 창 크기를 기본 해상도와 작은 해상도 사이에서 바꾼다. NativeWindow로 창 크기를 직접 바꾸고(Windows 빌드 전용), 렌더 버퍼가 옛 크기로 남아 화면이 늘어져 뭉개지지 않게 Screen.SetResolution도 함께 부른 뒤, 그 처리가 끝난 다음 프레임에 테두리 없음·투명·창 크기·항상 위(켜져 있을 때, SetResolution이 풀어 작업표시줄 뒤로 들어감)를 다시 적용한다. 커진 창의 바닥이 화면 아래로 벗어나면 WindowDragSystem이 위로 올린다. 저장하지 않는 런타임 상태(시작 시 현재 창 크기로 절반 여부를 판정).
public class ResolutionSystem : Singleton<ResolutionSystem>
{
    public event Action<bool> OnHalfChanged;
    public bool IsHalf { get; private set; }

    [Header("설정")]
    [SerializeField, Tooltip("기본 창 해상도(가로)")] private int fullWidth = 1280;
    [SerializeField, Tooltip("기본 창 해상도(세로)")] private int fullHeight = 720;
    [SerializeField, Range(0.1f, 1f), Tooltip("작은 해상도 배율")] private float halfScale = 0.75f;
    [SerializeField, Min(1), Tooltip("Screen.SetResolution 처리 후 창 모양을 다시 적용하기까지 기다릴 프레임 수")] private int reapplyDelayFrames = 2;

    private void Start()
    {
        if (cannotInitialize) return;
        IsHalf = IsHalfWidth(Screen.width);
    }

    //Publics
    public void SetHalf(bool half)
    {
        if (IsHalf == half) return;
        Vector2Int size = GetSize(half);
        if (!NativeWindow.ResizeWindow(size))
        {
            Debug.LogWarning("[ResolutionSystem] 창 크기 변경 실패(Windows 빌드에서만 동작)");
            return;
        }

        Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        IsHalf = half;
        StartCoroutine(ReapplyWindow(size));
        OnHalfChanged?.Invoke(half);
    }

    public Vector2Int GetSize(bool half)
    {
        float scale = half ? halfScale : 1f;
        return new Vector2Int(Mathf.RoundToInt(fullWidth * scale), Mathf.RoundToInt(fullHeight * scale));
    }

    //Privates
    //SetResolution이 프레임 끝에 창 모양을 바꿀 수 있어, 끝난 뒤 테두리 없음·투명·크기·항상 위를 다시 맞추고 실제 버퍼 크기를 로그로 남긴다(Player.log 확인용)
    private IEnumerator ReapplyWindow(Vector2Int size)
    {
        for (int i = 0; i < reapplyDelayFrames; i++) yield return null;

        NativeWindow.SetBorderless();
        NativeWindow.SetTransparent();
        NativeWindow.ResizeWindow(size);
        if (TopmostSystem.Instance != null && TopmostSystem.Instance.IsTopmost) NativeWindow.SetTopmost(true);
        if (WindowDragSystem.Instance != null) WindowDragSystem.Instance.KeepOnScreen();
        if (WindowShapeSystem.Instance != null) WindowShapeSystem.Instance.Reapply();
        Debug.Log($"[ResolutionSystem] 요청 {size.x}x{size.y} / 화면 {Screen.width}x{Screen.height}");
    }

    //기본·작은 해상도 가로의 가운데보다 작으면 작은 해상도로 본다(Unity가 지난 실행의 창 크기를 되살리는 경우 대비)
    private bool IsHalfWidth(int width)
    {
        return width < (GetSize(false).x + GetSize(true).x) * 0.5f;
    }
}
