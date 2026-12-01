using System;
using System.Collections.Generic;
using UnityEngine;

//드래그 한 번의 상태. 잡은 셀을 기준으로 후보 위치·회전을 계산하고, 드래그 아이템을 뺀 격자 복제본에서 배치 판정·인원 변화량을 미리 구한다.
public class DragSession
{
    public PlacedItem Original { get; }
    public int Rotation { get; private set; }

    private readonly Vector2Int grabbedBaseCell;
    private readonly GridModel gridWithoutItem;
    private readonly SynergyResult before;

    public DragSession(LayoutSnapshot snapshot, int instanceId, Vector2Int grabbedCell)
    {
        PlacedItem item = FindItem(snapshot.Grid, instanceId);
        if (item == null) throw new ArgumentException($"격자에 없는 아이템: {instanceId}");

        grabbedBaseCell = FindBaseCell(item, grabbedCell);
        Original = item;
        Rotation = item.Rotation;
        before = snapshot.Synergy;

        gridWithoutItem = snapshot.Grid.Clone();
        gridWithoutItem.Remove(instanceId);
    }

    //Publics
    public void Rotate()
    {
        Rotation = ItemShape.NormalizeRotation(Rotation + 1);
    }

    //커서 셀 아래에 잡은 셀이 오도록 한 아이템 기준점 위치
    public Vector2Int GetPosition(Vector2Int cursorCell)
    {
        return cursorCell - Original.Shape.TransformCell(grabbedBaseCell, Rotation);
    }

    public PlacementPreview Preview(Vector2Int cursorCell, int maxUnitsPerWeapon)
    {
        Vector2Int position = GetPosition(cursorCell);
        PlacedItem candidate = new(Original.InstanceId, Original.Shape, position, Rotation, Original.Data);
        PlaceCheckResult check = gridWithoutItem.Check(Original.Shape, position, Rotation);
        List<MarkerPreview> markers = BuildMarkers(candidate);

        if (check.Type != PlaceCheckType.VALID)
        {
            return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
                null, new List<HeadcountChange>(), markers);
        }

        GridModel after = gridWithoutItem.Clone();
        after.Place(candidate);
        SynergyResult afterSynergy = SynergyResolver.Resolve(after, maxUnitsPerWeapon);

        return new PlacementPreview(check.Type, Original, candidate, candidate.GetOccupiedCells(),
            afterSynergy.Get(Original.InstanceId), BuildChanges(afterSynergy), markers);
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

    private List<MarkerPreview> BuildMarkers(PlacedItem candidate)
    {
        List<MarkerPreview> markers = new();
        if (!(candidate.Data is RelicItemSO relic)) return markers;

        foreach (RelicMarker marker in relic.Markers)
        {
            Vector2Int cell = candidate.Position + candidate.Shape.TransformCell(marker.Offset, candidate.Rotation);
            PlacedItem target = gridWithoutItem.GetItemAt(cell);
            markers.Add(new MarkerPreview(cell, marker.Value, target != null && target.Data is WeaponItemSO));
        }
        return markers;
    }
}
