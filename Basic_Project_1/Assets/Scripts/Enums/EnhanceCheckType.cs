//강화 가능 여부 검사 결과. 가능 / 대상 없음 / 강화할 수 없는 아이템(세대 있는 무기만) / 최대 단계 / 재료 없음 / 재료 불일치(같은 무기·같은 세대가 아님) / 대상과 같은 개체 / 골드 부족
public enum EnhanceCheckType
{
    OK,
    NO_TARGET,
    NOT_ENHANCEABLE,
    MAX_LEVEL,
    NO_MATERIAL,
    MATERIAL_MISMATCH,
    SAME_ITEM,
    NOT_ENOUGH_GOLD
}
