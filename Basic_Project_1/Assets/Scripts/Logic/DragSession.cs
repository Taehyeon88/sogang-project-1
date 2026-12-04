using System;
using System.Collections.Generic;
using UnityEngine;

//드래그 한 번의 상태. 격자 위 아이템 또는 대기 슬롯 아이템을 잡은 셀 기준으로 후보 위치·회전을 계산하고, 드래그 아이템을 뺀 격자 복제본에서 배치·교체 판정과 인원 변화량을 미리 구한다.
public class DragSession
{
    //대기 슬롯 출신 아이템의 가상 InstanceId(실제 InstanceId는 1부터 시작하므로 겹치지 않는다)
    public const int NewItemInstanceId = 0;

    public PlacedItem Original { get; }
    public DragSourceType Source { get; }
    public int SlotIndex { get; }
    public int Rotation { get; private set; }

    private readonly Vector2Int grabbedBaseCell;
    private readonly GridModel gridWithoutItem;
    private readonly SynergyResult before;

    //격자 위 아이템을 잡은 드래그
    public DragSession(LayoutSnapshot snapshot, int instanceId, Vector2Int grabbedCell)
    {
        PlacedItem item = FindItem(snapshot.Grid, instanceId);
        if (item == null) throw new ArgumentException($"격자에 없는 아이템: {instanceId}");

        Source = DragSourceType.GRID;
        SlotIndex = -1;
        grabbedBaseCell = FindBaseCell(item, grabbedCell);
        Original = item;
        Rotation = item.Rotation;
        before = snapshot.Synergy;

        gridWithoutItem = snapshot.Grid.Clone();
        gridWithoutItem.Remove(instanceId);
    }

    //대기 슬롯의 아이템을 잡은 드래그. 모양의 첫 기본 셀을 잡은 셀로 삼고, 격자에서는 아무것도 빼지 않는다
    public DragSession(LayoutSnapshot snapshot, ItemInstance item, int slotIndex)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));

        ItemShape shape = new(item.Data.ShapeCells);
        Source = DragSourceType.TRAY;
        SlotIndex = slotIndex;
        grabbedBaseCell = shape.BaseCells[0];
        Original = new PlacedItem(NewItemInstanceId, shape, Vector2Int.zero, 0, item);
        Rotation = 0;
        before = snapshot.Synergy;

        gridWithoutItem = snapshot.Grid.Clone();
    }

    private DragSession(PlacedItem original, DragSourceType source, int slotIndex, int rotation, Vector2Int grabbedBaseCell,
        GridModel gridWithoutItem, SynergyResult before)
    {
        Original = original;
        Source = source;
        SlotIndex = slotIndex;
        Rotation = rotation;
        this.grabbedBaseCell = grabbedBaseCell;
        this.gridWithoutItem = gridWithoutItem;
        this.before = before;
    }

    //Publics
    //드래그 중 격자가 바뀌었을 때(회수·성장 등), 잡은 셀·회전은 유지하고 새 스냅샷 기준으로 판정하는 세션을 만든다. 격자 출신 아이템이 새 격자에 없으면 null
    public DragSession Rebase(LayoutSnapshot snapshot)
    {
        GridModel grid = snapshot.Grid.Clone();
        if (Source == DragSourceType.TRAY)
        {
            return new DragSession(Original, Source, SlotIndex, Rotation, grabbedBaseCell, grid, snapshot.Synergy);
        }

        PlacedItem item = FindItem(snapshot.Grid, Original.InstanceId);
        if (item == null) return null;

        grid.Remove(item.InstanceId);
        return new DragSession(item, Source, SlotIndex, Rotation, grabbedBaseCell, grid, snapshot.Synergy);
    }

    //회전 불가 유물은 돌지 않는다
    public void Rotate()
    {
        if (Original.Data is RelicItemSO relic && relic.RotationLocked) return;
        Rotation = ItemShape.NormalizeRotation(Rotation + 1);
    }

    //커서 셀 아래에 잡은 셀이 오도록 한 아이템 기준점 위치
    public Vector2Int GetPosition(Vector2Int cursorCell)
    {
        return cursorCell - Original.Shape.TransformCell(grabbedBaseCell, Rotation);
    }

    //격자 대상 미리보기. 아이템 1개와 겹치면 교체이며, 밀려날 아이템이 들어갈 대기 슬롯이 있을 때(대기 슬롯 출신 드래그는 항상)만 허용한다.
    //시너지는 실제 격자와 같은 LayoutCalculator(빙고 버프·희귀도 포함)로 계산한다
    public PlacementPreview Preview(Vector2Int cursorCell, BingoRuleSO bingoRule, int maxUnitsPerWeapon, RarityTableSO rarityTable,
        bool trayHasRoom = false)
    {
        Vector2Int position = GetPosition(cursorCell);
        PlacedItem candidate = new(Original.InstanceId, Original.Shape, position, Rotation, Original.Item);
        PlaceCheckResult check = gridWithoutItem.Check(Original.Shape, position, Rotation, Original.Data);
        List<MarkerPreview> markers = BuildMarkers(candidate);
        bool fromTray = Source == DragSourceType.TRAY;

        if (check.Type == PlaceCheckType.REPLACE)
        {
            PlacedItem displaced = check.Overlapped;
            bool allowed = trayHasRoom || fromTray;
            if (!allowed)
            {
                return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
                    null, new List<HeadcountChange>(), markers, displaced, false, fromTray);
            }

            GridModel replaced = gridWithoutItem.Clone();
            replaced.Replace(candidate);
            SynergyResult replacedSynergy = LayoutCalculator.Calculate(replaced, bingoRule, maxUnitsPerWeapon, rarityTable).Synergy;
            List<HeadcountChange> changes = BuildChanges(replacedSynergy);
            AddDisplacedChange(changes, displaced);

            return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
                replacedSynergy.Get(Original.InstanceId), changes, markers, displaced, true, fromTray);
        }

        if (check.Type != PlaceCheckType.VALID)
        {
            return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
                null, new List<HeadcountChange>(), markers, null, false, fromTray);
        }

        GridModel after = gridWithoutItem.Clone();
        after.Place(candidate);
        SynergyResult afterSynergy = LayoutCalculator.Calculate(after, bingoRule, maxUnitsPerWeapon, rarityTable).Synergy;

        return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
            afterSynergy.Get(Original.InstanceId), BuildChanges(afterSynergy), markers, null, false, fromTray);
    }

    //Privates
    private static PlacedItem FindItem(GridModel grid, int instanceId)
    {
        foreach (PlacedItem item in grid.Items)
        {
            if (item.InstanceId == instanceId) return item;
        }
        return null;
    }

    //잡은 셀을 회전 0 기준(기본 모양) 좌표로 되돌린다
    private static Vector2Int FindBaseCell(PlacedItem item, Vector2Int grabbedCell)
    {
        Vector2Int local = grabbedCell - item.Position;
        foreach (Vector2Int baseCell in item.Shape.BaseCells)
        {
            if (item.Shape.TransformCell(baseCell, item.Rotation) == local) return baseCell;
        }
        throw new ArgumentException($"잡은 셀이 아이템 밖: {grabbedCell}");
    }

    private List<HeadcountChange> BuildChanges(SynergyResult afterSynergy)
    {
        List<HeadcountChange> changes = new();
        foreach (WeaponSynergy weapon in afterSynergy.Weapons)
        {
            WeaponSynergy previous = before.Get(weapon.Weapon.InstanceId);
            int beforeCount = previous != null ? previous.Headcount : 0;
            if (beforeCount != weapon.Headcount)
            {
                changes.Add(new HeadcountChange(weapon.Weapon, beforeCount, weapon.Headcount));
            }
        }
        return changes;
    }

    //밀려나 대기 슬롯으로 가는 무기는 인원이 0이 된다
    private void AddDisplacedChange(List<HeadcountChange> changes, PlacedItem displaced)
    {
        WeaponSynergy previous = before.Get(displaced.InstanceId);
        if (previous == null || previous.Headcount == 0) return;

        changes.Add(new HeadcountChange(displaced, previous.Headcount, 0));
    }

    private List<MarkerPreview> BuildMarkers(PlacedItem candidate)
    {
        List<MarkerPreview> markers = new();
        if (!(candidate.Data is RelicItemSO relic)) return markers;

        bool active = RelicRules.IsActive(gridWithoutItem, candidate);
        foreach (RelicMarker marker in relic.Markers)
        {
            Vector2Int cell = candidate.Position + candidate.Shape.TransformCell(marker.Offset, candidate.Rotation);
            PlacedItem target = gridWithoutItem.GetItemAt(cell);
            markers.Add(new MarkerPreview(cell, marker.Value, active && target != null && target.Data is WeaponItemSO));
        }
        return markers;
    }
}
