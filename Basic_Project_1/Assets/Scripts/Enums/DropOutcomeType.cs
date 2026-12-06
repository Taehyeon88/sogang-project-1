//드래그를 끝낸 결과. 격자 이동·창고→격자 / 교체 / 격자→창고 / 강화 창 칸 지정 / 실패(원위치) / 취소.
public enum DropOutcomeType
{
    PLACED,
    REPLACED,
    STORED,
    ENHANCE_SLOT,
    FAILED,
    CANCELLED
}
