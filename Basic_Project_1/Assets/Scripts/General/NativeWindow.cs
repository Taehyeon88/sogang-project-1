using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using UnityEngine.InputSystem;
#endif

//게임 창 네이티브 제어. Windows 빌드에서만 user32로 창을 "항상 위"로 올리거나 내리고, 제목 표시줄·테두리를 없애고, 창 배경을 투명하게 하고, 창을 옮기며, OS 커서 위치를 읽는다. 에디터·다른 플랫폼에서는 아무 일도 하지 않고 성공(true)을 돌려준다.
public static class NativeWindow
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const int GWL_STYLE = -16;
    private const int WS_CAPTION = 0x00C00000;
    private const int WS_THICKFRAME = 0x00040000;
    private const int WS_SYSMENU = 0x00080000;
    private const int WS_MINIMIZEBOX = 0x00020000;
    private const int WS_MAXIMIZEBOX = 0x00010000;
    private const int WS_POPUP = unchecked((int)0x80000000);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int left;
        public int right;
        public int top;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    private const uint MONITOR_DEFAULTTONEAREST = 2;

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

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ScreenToClient(IntPtr hWnd, ref POINT point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr region, [MarshalAs(UnmanagedType.Bool)] bool redraw);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    private static extern int CombineRgn(IntPtr destination, IntPtr source1, IntPtr source2, int mode);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr obj);

    private const int RGN_OR = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS margins);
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

    //제목 표시줄·테두리를 없앤다. 게임 화면(클라이언트 영역)의 화면 위치와 크기는 그대로 둔다
    public static bool SetBorderless()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;
        if (!GetClientRect(handle, out RECT client)) return false;

        POINT origin = new POINT();
        if (!ClientToScreen(handle, ref origin)) return false;

        int style = GetWindowLong(handle, GWL_STYLE);
        style &= ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
        style |= WS_POPUP;
        SetWindowLong(handle, GWL_STYLE, style);

        int width = client.right - client.left;
        int height = client.bottom - client.top;
        return SetWindowPos(handle, IntPtr.Zero, origin.x, origin.y, width, height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
#else
        return true;
#endif
    }

    //창 배경을 투명하게 한다: 게임 화면에서 알파 0인 픽셀(카메라 배경)은 뒤가 비쳐 보인다. 클릭은 통과하지 않는다. 카메라 배경 알파 0, D3D11·flip model 끔, URP 알파 출력이 함께 필요하다
    public static bool SetTransparent()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;

        MARGINS margins = new MARGINS { left = -1, right = -1, top = -1, bottom = -1 };
        return DwmExtendFrameIntoClientArea(handle, ref margins) == 0;
#else
        return true;
#endif
    }

    //창의 유효 영역을 주어진 사각형들의 합으로 자른다(창 왼쪽 위 원점, 아래가 +). 영역 밖은 그려지지도 클릭을 받지도 않아 뒤의 앱이 그대로 동작한다. 창 크기·렌더 해상도는 그대로다
    public static bool SetWindowRegion(IReadOnlyList<RectInt> rects)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero || rects == null || rects.Count == 0) return false;

        IntPtr combined = CreateRectRgn(0, 0, 0, 0);
        for (int i = 0; i < rects.Count; i++)
        {
            IntPtr piece = CreateRectRgn(rects[i].xMin, rects[i].yMin, rects[i].xMax, rects[i].yMax);
            CombineRgn(combined, combined, piece, RGN_OR);
            DeleteObject(piece);
        }

        //성공하면 OS가 영역을 소유하므로 직접 지우지 않는다. 실패했을 때만 정리한다
        if (SetWindowRgn(handle, combined, true) != 0) return true;

        DeleteObject(combined);
        return false;
#else
        return true;
#endif
    }

    //창 영역 자르기를 풀어 창 전체를 쓴다
    public static bool ClearWindowRegion()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;

        return SetWindowRgn(handle, IntPtr.Zero, true) != 0;
#else
        return true;
#endif
    }

    //OS 커서의 데스크톱(화면) 좌표. 왼쪽 위 원점, 아래가 +
    public static bool TryGetCursorScreenPosition(out Vector2Int position)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        bool ok = GetCursorPos(out POINT point);
        position = new Vector2Int(point.x, point.y);
        return ok;
#else
        position = Vector2Int.zero;
        return false;
#endif
    }

    //창 왼쪽 위 모서리의 데스크톱 좌표
    public static bool TryGetWindowPosition(out Vector2Int position)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        position = Vector2Int.zero;
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero || !GetWindowRect(handle, out RECT rect)) return false;

        position = new Vector2Int(rect.left, rect.top);
        return true;
#else
        position = Vector2Int.zero;
        return false;
#endif
    }

    //왼쪽 버튼을 누르고 있는지. Windows 빌드는 OS 상태를 읽어 커서가 창 밖에서 버튼을 떼도 알 수 있다. 에디터·다른 플랫폼은 Input System 마우스를 쓴다
    public static bool IsLeftButtonHeld()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        const int VK_LBUTTON = 0x01;
        return (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
#else
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
#endif
    }

    //창 높이(픽셀)와 창이 있는 모니터 화면의 아래쪽 y(작업 표시줄 포함). 데스크톱 좌표
    public static bool TryGetMonitorBottom(out int windowHeight, out int monitorBottom)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        windowHeight = 0;
        monitorBottom = 0;
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero || !GetWindowRect(handle, out RECT rect)) return false;

        MONITORINFO info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
        IntPtr monitor = MonitorFromWindow(handle, MONITOR_DEFAULTTONEAREST);
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return false;

        windowHeight = rect.bottom - rect.top;
        monitorBottom = info.rcMonitor.bottom;
        return true;
#else
        windowHeight = 0;
        monitorBottom = 0;
        return false;
#endif
    }

    //창 왼쪽 위 모서리를 데스크톱 좌표로 옮긴다(크기·쌓임 순서·포커스는 그대로)
    public static bool MoveWindow(Vector2Int position)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;

        return SetWindowPos(handle, IntPtr.Zero, position.x, position.y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
#else
        return false;
#endif
    }

    //창 크기를 바꾼다(왼쪽 위 위치·쌓임 순서·포커스는 그대로). 테두리 없는 창이라 창 크기 = 게임 화면 크기
    public static bool ResizeWindow(Vector2Int size)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;

        return SetWindowPos(handle, IntPtr.Zero, 0, 0, size.x, size.y, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
#else
        return false;
#endif
    }

    //OS 커서 위치를 게임 화면 좌표(왼쪽 아래 원점)로 돌려준다. 창 안이면 true. Windows 빌드는 포커스와 무관하게 OS 커서를 읽고, 에디터·다른 플랫폼은 Input System 마우스를 쓴다
    public static bool TryGetCursorPosition(out Vector2 position)
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        position = Vector2.zero;
        IntPtr handle = GetWindowHandle();
        if (handle == IntPtr.Zero) return false;
        if (!GetCursorPos(out POINT point)) return false;
        if (!ScreenToClient(handle, ref point)) return false;
        if (!GetClientRect(handle, out RECT rect)) return false;

        int width = rect.right - rect.left;
        int height = rect.bottom - rect.top;
        position = new Vector2(point.x, height - point.y);
        return point.x >= 0 && point.x < width && point.y >= 0 && point.y < height;
#else
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            position = Vector2.zero;
            return false;
        }

        position = mouse.position.ReadValue();
        return position.x >= 0f && position.x < Screen.width && position.y >= 0f && position.y < Screen.height;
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
