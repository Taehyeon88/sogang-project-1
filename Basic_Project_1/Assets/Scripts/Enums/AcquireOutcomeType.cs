//아이템 획득 결과. 격자에 자동 배치됨 / 대기 슬롯으로 감 / 창고(대기 슬롯)가 가득 차 사라짐 / 교체·이동으로 격자에서 밀려나 창고로 감(새 획득 아님).
public enum AcquireOutcomeType
{
    PLACED,
    TRAY,
    DISCARDED,
    DISPLACED
}
