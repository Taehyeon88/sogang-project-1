using UnityEngine;

//마우스가 올라가 있는 대상. 종류, 격자 아이템·유닛·부대 줄의 원본 무기 InstanceId, 대기 슬롯 번호, 팝업 위치를 잡을 화면 사각형을 담는다. 부대 패널의 '빙고 n줄' 글자(BINGO_LABEL)는 ID·슬롯이 없다.
public readonly struct HoverTarget
{
    public static HoverTarget None => new HoverTarget(HoverTargetType.NONE, -1, -1, default(Rect));

    public HoverTargetType Type { get; }
    public int InstanceId { get; }
    public int SlotIndex { get; }
    public Rect ScreenRect { get; }
    public bool IsNone => Type == HoverTargetType.NONE;

    //격자 칸·유닛·부대 줄 강조에 쓸 InstanceId. 대기 슬롯·없음은 -1
    public int HighlightId => Type == HoverTargetType.NONE || Type == HoverTargetType.TRAY_ITEM ? -1 : InstanceId;

    private HoverTarget(HoverTargetType type, int instanceId, int slotIndex, Rect screenRect)
    {
        Type = type;
        InstanceId = instanceId;
        SlotIndex = slotIndex;
        ScreenRect = screenRect;
    }

    //Publics
    public static HoverTarget GridItem(int instanceId, Rect screenRect)
    {
        return new HoverTarget(HoverTargetType.GRID_ITEM, instanceId, -1, screenRect);
    }

    public static HoverTarget TrayItem(int slotIndex, Rect screenRect)
    {
        return new HoverTarget(HoverTargetType.TRAY_ITEM, -1, slotIndex, screenRect);
    }

    public static HoverTarget Unit(int sourceWeaponId, Rect screenRect)
    {
        return new HoverTarget(HoverTargetType.UNIT, sourceWeaponId, -1, screenRect);
    }

    public static HoverTarget SquadRow(int weaponId, Rect screenRect)
    {
        return new HoverTarget(HoverTargetType.SQUAD_ROW, weaponId, -1, screenRect);
    }

    public static HoverTarget BingoLabel(Rect screenRect)
    {
        return new HoverTarget(HoverTargetType.BINGO_LABEL, -1, -1, screenRect);
    }

    //같은 대상인지(종류·ID·슬롯이 같으면 true, 화면 사각형은 비교하지 않는다)
    public bool IsSameTarget(HoverTarget other)
    {
        return Type == other.Type && InstanceId == other.InstanceId && SlotIndex == other.SlotIndex;
    }
}
