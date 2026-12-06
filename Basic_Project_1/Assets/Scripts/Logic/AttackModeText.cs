using UnityEngine;

//공격 방식 하나를 한 문장으로 설명하는 순수 함수. 수치는 따로 나열하지 않고 문장에 녹인다(팝업 보조 상자용).
public static class AttackModeText
{
    //Publics
    //형식: [화살을 쏴 ][적 N명을 동시에 ]{P}%의 데미지로 [빠르게 |느리게 ]공격. null이면 빈 문자열
    public static string Describe(AttackModeSO mode)
    {
        if (mode == null) return string.Empty;

        string text = mode.UseProjectile ? "화살을 쏴 " : string.Empty;
        int targets = Mathf.Max(1, mode.MaxTargets);
        if (targets >= 2) text += $"적 {targets}명을 동시에 ";
        text += $"{Mathf.RoundToInt(mode.DamageMultiplier * 100f)}%의 데미지로 ";

        float speed = mode.AttackSpeedMultiplier;
        if (speed > 1f + SpeedTolerance) text += "빠르게 ";
        else if (speed < 1f - SpeedTolerance) text += "느리게 ";
        return text + "공격";
    }

    //Privates
    private const float SpeedTolerance = 0.0001f;
}
