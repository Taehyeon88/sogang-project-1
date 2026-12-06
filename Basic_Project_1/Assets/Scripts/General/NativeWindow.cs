using System;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

//게임 창 네이티브 제어. Windows 빌드에서만 user32 SetWindowPos로 창을 "항상 위"로 올리거나 내린다. 에디터·다른 플랫폼에서는 아무 일도 하지 않고 성공(true)을 돌려준다.
public static class NativeWindow
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private static IntPtr cachedHandle = IntPtr.Zero;
    private static uint searchProcessId;

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
#endif

    //Publics
    public static bool SetTopmost(bool topmost)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;

        return SetWindowPos(handle, topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
#else
        return true;
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    //Privates
    //창 핸들을 한 번만 찾아 캐시한다. 활성 창이 없으면 이 프로세스의 보이는 최상위 창 중 첫 번째를 쓴다
    private static IntPtr GetWindowHandle()
    {
        if (cachedHandle != IntPtr.Zero) return cachedHandle;

        cachedHandle = GetActiveWindow();
        if (cachedHandle != IntPtr.Zero) return cachedHandle;

        searchProcessId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        EnumWindows(OnEnumWindow, IntPtr.Zero);
        return cachedHandle;
    }

    //IL2CPP는 네이티브 콜백으로 정적 메서드만 넘길 수 있어 클로저 대신 정적 필드를 쓴다
    [AOT.MonoPInvokeCallback(typeof(EnumWindowsProc))]
    private static bool OnEnumWindow(IntPtr hWnd, IntPtr lParam)
    {
        GetWindowThreadProcessId(hWnd, out uint windowProcessId);
        if (windowProcessId != searchProcessId || !IsWindowVisible(hWnd)) return true;

        cachedHandle = hWnd;
        return false;
    }
#endif
}
