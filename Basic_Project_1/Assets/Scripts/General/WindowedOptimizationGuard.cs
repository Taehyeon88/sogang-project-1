using System.Text;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
#endif

//Windows 11 "창 모드 게임 최적화"가 켜져 있으면 투명 창 배경이 무시되고 검게 나온다. 이 exe만 최적화를 끄는 사용자 설정(HKCU UserGpuPreferences, "SwapEffectUpgradeEnable=0;")을 확인하고, 사용자가 허용하면 써 넣은 뒤 게임을 다시 실행한다(설정은 게임 시작 때만 읽힌다). 레지스트리 접근은 Windows 빌드 전용이고, 에디터·다른 플랫폼에서는 끌 필요 없음(false)으로 본다.
public static class WindowedOptimizationGuard
{
    public const string DISABLE_TOKEN = "SwapEffectUpgradeEnable=0;";
    private const string TOKEN_PREFIX = "SwapEffectUpgradeEnable=";

    //기존 값에서 SwapEffectUpgradeEnable 항목을 지우고 끔(0)으로 붙인다. 다른 항목(GpuPreference 등)은 유지
    public static string WithUpgradeDisabled(string current)
    {
        StringBuilder result = new StringBuilder();
        if (!string.IsNullOrEmpty(current))
        {
            foreach (string part in current.Split(';'))
            {
                if (part.Length == 0 || part.StartsWith(TOKEN_PREFIX)) continue;
                result.Append(part).Append(';');
            }
        }
        return result.Append(DISABLE_TOKEN).ToString();
    }

    public static bool IsUpgradeDisabled(string current)
    {
        return !string.IsNullOrEmpty(current) && (";" + current).Contains(";" + DISABLE_TOKEN);
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static readonly UIntPtr HKEY_CURRENT_USER = new UIntPtr(0x80000001u);
    private const string SUB_KEY = @"Software\Microsoft\DirectX\UserGpuPreferences";
    private const uint RRF_RT_REG_SZ = 0x00000002;
    private const uint REG_SZ = 1;

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegGetValueW(UIntPtr hKey, string subKey, string valueName, uint flags, out uint type, StringBuilder data, ref uint dataSize);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegSetKeyValueW(UIntPtr hKey, string subKey, string valueName, uint type, string data, uint dataSize);

#endif

    //이 exe의 창 모드 게임 최적화가 아직 꺼져 있지 않은지
    public static bool IsOptOutNeeded()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        try
        {
            return !IsUpgradeDisabled(ReadValue(GetExePath()));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[WindowedOptimizationGuard] {e.Message}");
            return false;
        }
#else
        return false;
#endif
    }

    //최적화를 끄는 값을 써 넣고 게임을 다시 실행한다. 사용자 허용 뒤에만 부른다. 실패하면 false
    public static bool ApplyAndRestart()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        try
        {
            string exePath = GetExePath();
            string next = WithUpgradeDisabled(ReadValue(exePath));
            int status = RegSetKeyValueW(HKEY_CURRENT_USER, SUB_KEY, exePath, REG_SZ, next, (uint)((next.Length + 1) * 2));
            if (status != 0 || !IsUpgradeDisabled(ReadValue(exePath)))
            {
                Debug.LogWarning($"[WindowedOptimizationGuard] 창 모드 게임 최적화 끄기 실패({status})");
                return false;
            }

            System.Diagnostics.Process.Start(exePath);
            Application.Quit();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[WindowedOptimizationGuard] {e.Message}");
            return false;
        }
#else
        return false;
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private static string GetExePath() => System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;

    private static string ReadValue(string valueName)
    {
        uint size = 0;
        if (RegGetValueW(HKEY_CURRENT_USER, SUB_KEY, valueName, RRF_RT_REG_SZ, out _, null, ref size) != 0 || size == 0) return null;

        StringBuilder data = new StringBuilder((int)(size / 2) + 1);
        return RegGetValueW(HKEY_CURRENT_USER, SUB_KEY, valueName, RRF_RT_REG_SZ, out _, data, ref size) == 0 ? data.ToString() : null;
    }
#endif
}
