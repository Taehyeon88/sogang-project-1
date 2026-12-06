using UnityEngine;

//아이템 하나의 획득 결과. 어떤 아이템 개체가 격자에 배치됐는지, 대기 슬롯 몇 번으로 갔는지, 창고가 가득 차 사라졌는지를 담는다.
public readonly struct AcquireResult
{
    public ItemInstance Item { get; }
    public AcquireOutcomeType Outcome { get; }
    public int InstanceId { get; }
    public Vector2Int Position { get; }
    public int Rotation { get; }
    public int SlotIndex { get; }

    private AcquireResult(ItemInstance item, AcquireOutcomeType outcome, int instanceId, Vector2Int position, int rotation, int slotIndex)
    {
        Item = item;
        Outcome = outcome;
        InstanceId = instanceId;
        Position = position;
        Rotation = rotation;
        SlotIndex = slotIndex;
    }

    //Publics
    public static AcquireResult Placed(ItemInstance item, int instanceId, Vector2Int position, int rotation)
    {
        return new AcquireResult(item, AcquireOutcomeType.PLACED, instanceId, position, rotation, -1);
    }

    public static AcquireResult Tray(ItemInstance item, int slotIndex)
    {
        return new AcquireResult(item, AcquireOutcomeType.TRAY, -1, default, 0, slotIndex);
    }

    //교체·이동으로 격자에서 밀려나 창고 slotIndex번으로 간 아이템(새로 얻은 것이 아님)
    public static AcquireResult Displaced(ItemInstance item, int slotIndex)
    {
        return new AcquireResult(item, AcquireOutcomeType.DISPLACED, -1, default, 0, slotIndex);
    }

    public static AcquireResult Discarded(ItemInstance item)
    {
        return new AcquireResult(item, AcquireOutcomeType.DISCARDED, -1, default, 0, -1);
    }
}
