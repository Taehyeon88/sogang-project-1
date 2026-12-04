//웨이브 진행 상태. 전투 중 / 드랍 회수 중 / 다음 웨이브 대기 / 제한 시간 초과로 실패. (스폰·클리어는 즉시 지나가는 순간이라 별도 상태로 두지 않는다)
public enum WaveStateType
{
    ENGAGE,
    COLLECT,
    NEXT,
    FAILED
}
