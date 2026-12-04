//드래그 중인 커서가 가리키는 놓을 곳. 없음 / 격자 칸 / 대기 슬롯 칸 / 휴지통 / 강화 창 대상 칸 / 강화 창 재료 칸.
public enum DropTargetType
{
    NONE,
    GRID,
    TRAY_SLOT,
    TRASH,
    ENHANCE_TARGET,
    ENHANCE_MATERIAL
}
