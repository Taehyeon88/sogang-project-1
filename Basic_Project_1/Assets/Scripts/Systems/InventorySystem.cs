using System;
using System.Collections.Generic;
using UnityEngine;

//인벤토리 시스템. 격자와 대기 슬롯(아이템 개체)을 소유하고, 시작 배치·아이템 이동·획득(자동 배치 → 대기 → 버림)·무기 경험치 지급 후 빙고·시너지를 계산해 이벤트로 알린다. 개체 ID는 여기서만 발급하며 격자↔대기를 오가도 유지된다.
[DefaultExecutionOrder(-100)]
public class InventorySystem : Singleton<InventorySystem>
{
    public event Action<LayoutSnapshot> OnLayoutChanged;
    public event Action<AcquireResult> OnItemAcquired;
    public event Action<IReadOnlyList<ItemInstance>> OnTrayChanged;
    public event Action<ItemInstance> OnItemDiscarded;
    public LayoutSnapshot Current { get; private set; }
    public bool TrayHasRoom => tray != null && tray.HasRoom;
    public IReadOnlyList<ItemInstance> TrayItems => tray != null ? tray.Slots : null;
    public int TrayCount => tray != null ? tray.Count : 0;
    public int TrayWarningCount => balance.TrayWarningCount;
    public int MaxUnitsPerWeapon => balance.MaxUnitsPerWeapon;
    public RarityTableSO RarityTable => rarityTable;

    [SerializeField] private GameBalanceSO balance;
    [SerializeField] private BingoRuleSO bingoRule;
    [SerializeField] private StartingLayoutSO startingLayout;
    [SerializeField] private RarityTableSO rarityTable;

    private readonly AcquisitionQueue queue = new();
    private GridModel grid;
    private TrayModel tray;
    private int nextInstanceId = 1;

    private void Start()
    {
        if (cannotInitialize) return;
        Initialize();
    }

    //Publics
    public void Initialize()
    {
        grid = new GridModel(balance.GridWidth, balance.GridHeight);
        tray = new TrayModel(balance.TrayCapacity);
        nextInstanceId = 1;

        if (startingLayout != null)
        {
            ApplyLockedCells(startingLayout);
            ApplyPlacements(startingLayout);
        }

        Recalculate();
        OnTrayChanged?.Invoke(tray.Slots);
    }

    //아이템을 획득한다. 등급 높은 순으로 처리해 개체 ID를 붙이고 자동 배치(빈칸에만) → 실패 시 대기 슬롯 → 가득 차면 버림.
    //배치가 하나라도 있으면 레이아웃 변경 이벤트는 호출당 한 번만 발행한다
    public void Acquire(IReadOnlyList<ItemSpec> items)
    {
        if (grid == null || items == null) return;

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
            if (AutoPlacer.TryFind(grid, shape, out AutoPlacement placement))
            {
                PlacedItem placed = new(item.Id, shape, placement.Position, placement.Rotation, item);
                grid.Place(placed);
                layoutChanged = true;
                OnItemAcquired?.Invoke(AcquireResult.Placed(item, placed.InstanceId, placement.Position, placement.Rotation));
            }
            else if (tray.TryAdd(item, out int slotIndex))
            {
                trayChanged = true;
                OnItemAcquired?.Invoke(AcquireResult.Tray(item, slotIndex));
            }
            else
            {
                OnItemAcquired?.Invoke(AcquireResult.Discarded(item));
            }
        }

        if (layoutChanged) Recalculate();
        if (trayChanged) OnTrayChanged?.Invoke(tray.Slots);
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

    //휴지통에 버릴 때 확인 팝업이 필요한 등급인지(GameBalanceSO.DiscardConfirmRarity 이상)
    public bool RequiresDiscardConfirm(ItemInstance item)
    {
        return item != null && item.Rarity >= balance.DiscardConfirmRarity;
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

    public bool DiscardFromGrid(int instanceId)
    {
        if (grid == null) return false;

        PlacedItem removed = grid.Remove(instanceId);
        if (removed == null) return false;

        Recalculate();
        OnItemDiscarded?.Invoke(removed.Item);
        return true;
    }

    public bool DiscardFromTray(int slotIndex)
    {
        if (grid == null) return false;

        ItemInstance item = tray.Remove(slotIndex);
        if (item == null) return false;

        OnTrayChanged?.Invoke(tray.Slots);
        OnItemDiscarded?.Invoke(item);
        return true;
    }

    public void Recalculate()
    {
        BingoResult bingo = BingoEvaluator.Evaluate(grid, bingoRule);
        SynergyResult synergy = SynergyResolver.Resolve(grid, balance.MaxUnitsPerWeapon, bingo.Buffs, rarityTable);

        Current = new LayoutSnapshot(grid.Clone(), synergy, bingo);
        OnLayoutChanged?.Invoke(Current);
    }

    //부대원이 1명 이상인 격자 무기에 같은 양의 경험치를 준다(세대가 없는 무기·레벨 상한 무기 제외, 상한에서 남는 경험치는 버림). 바뀐 무기가 있으면 다시 계산한다
    public void GrantExp(int amount)
    {
        if (grid == null || Current == null || amount <= 0) return;

        bool changed = false;
        foreach (WeaponSynergy weapon in Current.Synergy.Weapons)
        {
            ItemInstance item = weapon.Weapon.Item;
            if (weapon.Headcount < 1 || item == null || item.Generation == null) continue;

            LevelProgress progress = ItemLeveling.AddExp(item.Generation, item.Level, item.Exp, amount);
            if (progress.Level == item.Level && progress.Exp == item.Exp) continue;

            item.SetProgress(progress.Level, progress.Exp);
            changed = true;
        }

        if (changed) Recalculate();
    }

    //Privates
    //격자에서 빠진 아이템을 대기 슬롯 첫 빈 칸에 넣고, 레이아웃·획득·대기 이벤트를 한 번씩 발행한다(호출 전에 빈 슬롯이 있음을 보장해야 한다)
    private void SendDisplacedToTray(PlacedItem displaced)
    {
        tray.TryAdd(displaced.Item, out int slotIndex);
        Recalculate();
        OnItemAcquired?.Invoke(AcquireResult.Tray(displaced.Item, slotIndex));
        OnTrayChanged?.Invoke(tray.Slots);
    }

    private void ApplyLockedCells(StartingLayoutSO layout)
    {
        foreach (Vector2Int cell in layout.LockedCells)
        {
            if (!grid.IsInside(cell))
            {
                Debug.LogError($"[InventorySystem] 잠긴 칸이 격자 밖: {cell}");
                continue;
            }
            grid.SetLocked(cell);
        }
    }

    private void ApplyPlacements(StartingLayoutSO layout)
    {
        foreach (StartingPlacement placement in layout.Placements)
        {
            if (placement.Item == null)
            {
                Debug.LogError("[InventorySystem] 시작 배치에 아이템이 비어 있음");
                continue;
            }

            ItemInstance instance = new ItemSpec(placement.Item, placement.Generation, placement.Rarity).ToInstance(nextInstanceId);
            PlacedItem item = new(nextInstanceId, new ItemShape(placement.Item.ShapeCells),
                placement.Position, placement.Rotation, instance);
            if (!grid.Place(item))
            {
                Debug.LogError($"[InventorySystem] 시작 배치 실패: {placement.Item.name} {placement.Position} 회전 {placement.Rotation}");
                continue;
            }
            nextInstanceId++;
        }
    }
}
