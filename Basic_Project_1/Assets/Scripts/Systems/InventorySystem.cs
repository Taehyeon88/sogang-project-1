using System;
using System.Collections.Generic;
using UnityEngine;

//인벤토리 시스템. 격자와 대기 슬롯(아이템 개체)을 소유하고, 아이템 이동·획득(자동 배치 → 대기(창고) → 가득 차면 소멸)을 처리한 뒤 LayoutCalculator로 빙고·시너지를 계산해 이벤트로 알린다. 개체 ID는 여기서만 발급하며 격자↔대기를 오가도 유지된다. 초기화와 시작 배치 실행은 StartSettingSystem이 요청한다.
[DefaultExecutionOrder(-100)]
public class InventorySystem : Singleton<InventorySystem>
{
    public event Action<LayoutSnapshot> OnLayoutChanged;
    public event Action<AcquireResult> OnItemAcquired;
    public event Action<IReadOnlyList<ItemInstance>> OnTrayChanged;
    public LayoutSnapshot Current { get; private set; }
    public bool TrayHasRoom => tray != null && tray.HasRoom;
    public IReadOnlyList<ItemInstance> TrayItems => tray != null ? tray.Slots : null;
    public int TrayCount => tray != null ? tray.Count : 0;
    public int UnlockCount { get; private set; }

    private readonly AcquisitionQueue queue = new();
    private GridModel grid;
    private TrayModel tray;
    private int nextInstanceId = 1;

    //Publics
    //빈 격자·대기 슬롯으로 초기화하고 레이아웃·대기 이벤트를 한 번씩 발행한다
    public void Initialize()
    {
        GameBalanceSO balance = DataSystem.Instance.Balance;
        int border = balance.LockedBorder;
        int width = balance.GridWidth;
        int height = balance.GridHeight;
        grid = new GridModel(width, height, cell => cell.x >= border && cell.x < width - border && cell.y >= border && cell.y < height - border);
        tray = new TrayModel(balance.TrayCapacity);
        nextInstanceId = 1;
        UnlockCount = 0;

        Recalculate();
        OnTrayChanged?.Invoke(tray.Slots);
    }

    //잠긴 칸 하나를 열고 레이아웃 이벤트를 발행한다. 이미 열린 칸·격자 밖이면 false(상태 불변). 조각 차감은 호출한 쪽(CellUnlockSystem) 몫
    public bool UnlockCell(Vector2Int cell)
    {
        if (grid == null || !grid.Unlock(cell)) return false;

        UnlockCount++;
        Recalculate();
        return true;
    }

    //새 아이템을 지정한 위치·회전에 바로 놓는다(시작 배치용). 성공할 때만 개체 ID를 발급하며, 이벤트는 발행하지 않으므로 끝나면 Recalculate를 호출해야 한다
    public bool TryPlaceNew(ItemSpec spec, Vector2Int position, int rotation)
    {
        if (grid == null || spec.Data == null) return false;

        ItemInstance instance = spec.ToInstance(nextInstanceId);
        PlacedItem item = new(nextInstanceId, new ItemShape(spec.Data.ShapeCells), position, rotation, instance);
        if (!grid.Place(item)) return false;

        nextInstanceId++;
        return true;
    }

    //아이템을 획득한다. 등급 높은 순으로 처리해 개체 ID를 붙이고 자동 배치(빈칸에만, 유물은 하지 않음) → 실패 시 대기 슬롯 → 가득 차면 들어오지 않고 사라진다.
    //배치가 하나라도 있으면 레이아웃 변경 이벤트는 호출당 한 번만 발행한다. 결과(OnItemAcquired로 알리는 것과 같음)를 처리한 순서대로 돌려준다
    public IReadOnlyList<AcquireResult> Acquire(IReadOnlyList<ItemSpec> items)
    {
        if (grid == null || items == null) return Array.Empty<AcquireResult>();

        List<AcquireResult> results = new();

        foreach (ItemSpec spec in items) queue.Enqueue(spec);

        bool layoutChanged = false;
        bool trayChanged = false;
        while (queue.TryDequeue(out ItemSpec spec))
        {
            if (spec.Data.ShapeCells.Count == 0)
            {
                Debug.LogError($"[InventorySystem] 모양이 비어 있는 아이템은 획득할 수 없음: {spec.Data.name}");
                continue;
            }

            ItemInstance item = spec.ToInstance(nextInstanceId++);
            ItemShape shape = new(item.Data.ShapeCells);
            if (!(item.Data is RelicItemSO) && AutoPlacer.TryFind(grid, shape, out AutoPlacement placement))
            {
                PlacedItem placed = new(item.Id, shape, placement.Position, placement.Rotation, item);
                grid.Place(placed);
                layoutChanged = true;
                AcquireResult result = AcquireResult.Placed(item, placed.InstanceId, placement.Position, placement.Rotation);
                results.Add(result);
                OnItemAcquired?.Invoke(result);
            }
            else if (tray.TryAdd(item, out int slotIndex))
            {
                trayChanged = true;
                AcquireResult result = AcquireResult.Tray(item, slotIndex);
                results.Add(result);
                OnItemAcquired?.Invoke(result);
            }
            else
            {
                AcquireResult result = AcquireResult.Discarded(item);
                results.Add(result);
                OnItemAcquired?.Invoke(result);
            }
        }

        if (layoutChanged) Recalculate();
        if (trayChanged) OnTrayChanged?.Invoke(tray.Slots);
        return results;
    }

    //아이템을 새 위치·회전으로 옮긴다. 목적지가 유효할 때만 이동(같은 자리면 변경·이벤트 없음). 이미 그 자리거나 이동하면 true
    public bool TryMove(int instanceId, Vector2Int position, int rotation)
    {
        if (grid == null) return false;

        PlacedItem removed = grid.Remove(instanceId);
        if (removed == null) return false;

        PlaceCheckResult check = grid.Check(removed.Shape, position, rotation);
        if (check.Type != PlaceCheckType.VALID)
        {
            grid.Place(removed);
            return false;
        }

        PlacedItem moved = new(instanceId, removed.Shape, position, rotation, removed.Item);
        grid.Place(moved);

        bool changed = moved.Position != removed.Position || moved.Rotation != removed.Rotation;
        if (changed) Recalculate();
        return true;
    }

    //격자 아이템을 다른 아이템 위로 옮겨 교체한다. 밀려난 아이템은 대기 슬롯으로 가며, 대기 슬롯이 가득 차 있으면 실패(상태 불변)
    public bool TryReplace(int instanceId, Vector2Int position, int rotation)
    {
        if (grid == null || !tray.HasRoom) return false;

        PlacedItem removed = grid.Remove(instanceId);
        if (removed == null) return false;

        PlaceCheckResult check = grid.Check(removed.Shape, position, rotation);
        if (check.Type != PlaceCheckType.REPLACE || check.Overlapped.Data == null)
        {
            grid.Place(removed);
            return false;
        }

        PlacedItem moved = new(instanceId, removed.Shape, position, rotation, removed.Item);
        PlacedItem displaced = grid.Replace(moved);
        SendDisplacedToTray(displaced);
        return true;
    }

    //대기 슬롯의 아이템을 격자에 놓는다. 빈칸이면 배치, 아이템 1개와 겹치면 교체(밀려난 아이템은 방금 빈 슬롯으로). 개체 ID를 그대로 InstanceId로 쓴다
    public bool PlaceFromTray(int slotIndex, Vector2Int position, int rotation)
    {
        if (grid == null || slotIndex < 0 || slotIndex >= tray.Capacity) return false;

        ItemInstance item = tray.Slots[slotIndex];
        if (item == null || item.Data.ShapeCells.Count == 0) return false;

        ItemShape shape = new(item.Data.ShapeCells);
        PlaceCheckResult check = grid.Check(shape, position, rotation);
        if (check.Type == PlaceCheckType.VALID)
        {
            tray.Remove(slotIndex);
            grid.Place(new PlacedItem(item.Id, shape, position, rotation, item));
            Recalculate();
            OnTrayChanged?.Invoke(tray.Slots);
            return true;
        }

        if (check.Type != PlaceCheckType.REPLACE || check.Overlapped.Data == null) return false;

        tray.Remove(slotIndex);
        PlacedItem displaced = grid.Replace(new PlacedItem(item.Id, shape, position, rotation, item));
        SendDisplacedToTray(displaced);
        return true;
    }

    //격자 아이템을 대기 슬롯으로 되돌린다(개체는 그대로 유지). 대기 슬롯이 가득 차 있으면 실패
    public bool MoveToTray(int instanceId)
    {
        if (grid == null || !tray.HasRoom) return false;

        PlacedItem removed = grid.Remove(instanceId);
        if (removed == null) return false;

        if (removed.Item == null)
        {
            grid.Place(removed);
            return false;
        }

        SendDisplacedToTray(removed);
        return true;
    }

    //격자나 대기 슬롯에 이 개체가 있는지
    public bool Contains(ItemInstance item)
    {
        return item != null && (FindPlaced(item) != null || FindTraySlot(item) >= 0);
    }

    //개체를 격자·대기 어디에 있든 뺀다(강화 재료 소모·판매용)
    public bool Remove(ItemInstance item)
    {
        if (grid == null || item == null) return false;

        PlacedItem placed = FindPlaced(item);
        if (placed != null)
        {
            grid.Remove(placed.InstanceId);
            Recalculate();
            return true;
        }

        int slotIndex = FindTraySlot(item);
        if (slotIndex < 0) return false;

        tray.Remove(slotIndex);
        OnTrayChanged?.Invoke(tray.Slots);
        return true;
    }

    //개체 상태(강화 단계 등)를 바꾼 쪽이 격자·대기 표시 모두에 반영을 요청한다
    public void NotifyItemChanged()
    {
        if (grid == null) return;

        Recalculate();
        OnTrayChanged?.Invoke(tray.Slots);
    }

    //현재 격자로 빙고·시너지를 다시 계산해 스냅샷을 갱신하고 알린다. 아이템 개체 상태(레벨 등)를 바꾼 쪽도 이걸로 반영을 요청한다
    public void Recalculate()
    {
        if (grid == null) return;

        DataSystem data = DataSystem.Instance;
        Current = LayoutCalculator.Calculate(grid.Clone(), data.BingoRule, data.RarityTable);
        OnLayoutChanged?.Invoke(Current);
    }

    //Privates
    private PlacedItem FindPlaced(ItemInstance item)
    {
        if (grid == null) return null;

        foreach (PlacedItem placed in grid.Items)
        {
            if (placed.Item == item) return placed;
        }
        return null;
    }

    private int FindTraySlot(ItemInstance item)
    {
        if (tray == null) return -1;

        for (int i = 0; i < tray.Slots.Count; i++)
        {
            if (tray.Slots[i] == item) return i;
        }
        return -1;
    }

    //격자에서 빠진 아이템을 대기 슬롯 첫 빈 칸에 넣고, 레이아웃·획득·대기 이벤트를 한 번씩 발행한다(호출 전에 빈 슬롯이 있음을 보장해야 한다)
    private void SendDisplacedToTray(PlacedItem displaced)
    {
        tray.TryAdd(displaced.Item, out int slotIndex);
        Recalculate();
        OnItemAcquired?.Invoke(AcquireResult.Displaced(displaced.Item, slotIndex));
        OnTrayChanged?.Invoke(tray.Slots);
    }
}
