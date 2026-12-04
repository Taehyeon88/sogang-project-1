using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F06 DragSession 검증. 잡은 셀 기준 위치·회전, 드래그 아이템 제외 판정, 불가 사유, 인원 변화량, 유물 표식 미리보기를 확인한다.
public class DragSessionTests
{
    private const int maxUnits = 4;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };
    private static readonly Vector2Int[] bar3 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) };
    private static readonly Vector2Int[] lShape = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(1, 0) };

    private static GridModel NewGrid()
    {
        return new GridModel(8, 8);
    }

    private static PlacedItem Put(GridModel grid, int id, ItemDataSO data, int x, int y, int rotation = 0)
    {
        PlacedItem item = new(id, new ItemShape(data.ShapeCells), new Vector2Int(x, y), rotation, data);
        Assert.IsTrue(grid.Place(item), $"배치 실패: id {id}");
        return item;
    }

    private static LayoutSnapshot Snapshot(GridModel grid)
    {
        return new LayoutSnapshot(grid.Clone(), SynergyResolver.Resolve(grid, maxUnits),
            new BingoResult(new List<BingoLine>(), new List<StatBuff>()));
    }

    private static WeaponItemSO Weapon(Vector2Int[] shape)
    {
        return TestSoFactory.Weapon(shape, TestSoFactory.UnitClass());
    }

    private static bool Contains(IReadOnlyList<Vector2Int> cells, Vector2Int target)
    {
        foreach (Vector2Int cell in cells)
        {
            if (cell == target) return true;
        }
        return false;
    }

    //위치·회전
    [Test]
    public void 잡은_셀이_커서_아래에_오도록_위치를_계산한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 3, 2);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 3));

        PlacementPreview preview = session.Preview(new Vector2Int(5, 5), null, maxUnits, null);

        Assert.AreEqual(new Vector2Int(5, 4), preview.Candidate.Position);
        Assert.IsTrue(Contains(preview.CandidateCells, new Vector2Int(5, 5)));
    }

    [Test]
    public void 회전해도_잡은_셀이_커서_아래에_유지된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(lShape), 3, 2);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(4, 2));
        Vector2Int cursor = new(4, 4);

        for (int turns = 0; turns < 4; turns++)
        {
            PlacementPreview preview = session.Preview(cursor, null, maxUnits, null);
            Assert.IsTrue(Contains(preview.CandidateCells, cursor), $"회전 {preview.Candidate.Rotation}");
            session.Rotate();
        }
    }

    [Test]
    public void 회전은_아이템의_현재_회전에서_시작한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 2, 2, 1);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(2, 2));

        Assert.AreEqual(1, session.Rotation);
        session.Rotate();
        Assert.AreEqual(2, session.Rotation);
    }

    [Test]
    public void 후보는_원본과_같은_InstanceId와_Data를_가진다()
    {
        GridModel grid = NewGrid();
        WeaponItemSO data = Weapon(bar3);
        Put(grid, 7, data, 3, 2);
        DragSession session = new(Snapshot(grid), 7, new Vector2Int(3, 2));

        PlacementPreview preview = session.Preview(new Vector2Int(5, 5), null, maxUnits, null);

        Assert.AreEqual(7, preview.Candidate.InstanceId);
        Assert.AreSame(data, preview.Candidate.Data);
    }

    //판정
    [Test]
    public void 자기_자리와_겹쳐도_유효하다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 3, 2);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 3));

        PlacementPreview preview = session.Preview(new Vector2Int(3, 4), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.VALID, preview.Type);
        Assert.IsTrue(preview.CanDrop);
    }

    [Test]
    public void 격자_밖은_OUT_OF_BOUNDS이고_변화량이_비어_있다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 3, 2);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 4));

        PlacementPreview preview = session.Preview(new Vector2Int(0, 0), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.OUT_OF_BOUNDS, preview.Type);
        Assert.IsFalse(preview.CanDrop);
        Assert.IsNull(preview.CandidateSynergy);
        Assert.AreEqual(0, preview.HeadcountChanges.Count);
    }

    [Test]
    public void 잠긴_칸은_LOCKED이다()
    {
        GridModel grid = NewGrid();
        grid.SetLocked(new Vector2Int(6, 6));
        Put(grid, 1, Weapon(cell1), 0, 0);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(0, 0));

        Assert.AreEqual(PlaceCheckType.LOCKED, session.Preview(new Vector2Int(6, 6), null, maxUnits, null).Type);
    }

    [Test]
    public void 아이템_하나와_겹치면_REPLACE로_불가이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(cell1), 0, 0);
        Put(grid, 2, Weapon(cell1), 5, 5);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(0, 0));

        PlacementPreview preview = session.Preview(new Vector2Int(5, 5), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.REPLACE, preview.Type);
        Assert.IsFalse(preview.CanDrop);
    }

    [Test]
    public void 아이템_둘과_겹치면_OVERLAP이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 0, 0);
        Put(grid, 2, Weapon(cell1), 5, 5);
        Put(grid, 3, Weapon(cell1), 5, 6);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(0, 0));

        Assert.AreEqual(PlaceCheckType.OVERLAP, session.Preview(new Vector2Int(5, 5), null, maxUnits, null).Type);
    }

    //인원 변화량
    [Test]
    public void 유물을_무기_근처로_옮기면_인원_변화량이_나온다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        Put(grid, 2, relic, 6, 6);
        DragSession session = new(Snapshot(grid), 2, new Vector2Int(6, 6));

        PlacementPreview preview = session.Preview(new Vector2Int(2, 3), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.VALID, preview.Type);
        Assert.AreEqual(1, preview.HeadcountChanges.Count);
        Assert.AreEqual(1, preview.HeadcountChanges[0].Weapon.InstanceId);
        Assert.AreEqual(1, preview.HeadcountChanges[0].Before);
        Assert.AreEqual(3, preview.HeadcountChanges[0].After);
        Assert.AreEqual(2, preview.HeadcountChanges[0].Delta);
        Assert.AreEqual(2, preview.Markers.Count);
        Assert.IsTrue(preview.Markers[0].HitsWeapon);
        Assert.IsTrue(preview.Markers[1].HitsWeapon);
        Assert.IsNull(preview.CandidateSynergy);
    }

    [Test]
    public void 유물을_무기에서_멀리_옮기면_인원이_줄고_표식은_효과_없음이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        Put(grid, 2, relic, 2, 3);
        DragSession session = new(Snapshot(grid), 2, new Vector2Int(2, 3));

        PlacementPreview preview = session.Preview(new Vector2Int(6, 6), null, maxUnits, null);

        Assert.AreEqual(1, preview.HeadcountChanges.Count);
        Assert.AreEqual(3, preview.HeadcountChanges[0].Before);
        Assert.AreEqual(1, preview.HeadcountChanges[0].After);
        Assert.AreEqual(-2, preview.HeadcountChanges[0].Delta);
        Assert.IsFalse(preview.Markers[0].HitsWeapon);
        Assert.IsFalse(preview.Markers[1].HitsWeapon);
    }

    [Test]
    public void 무기를_유물_근처로_옮기면_후보_시너지와_변화량이_나온다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 6, 6);
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        Put(grid, 2, relic, 2, 3);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(6, 6));

        PlacementPreview preview = session.Preview(new Vector2Int(3, 3), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.VALID, preview.Type);
        Assert.IsNotNull(preview.CandidateSynergy);
        Assert.AreEqual(3, preview.CandidateSynergy.Headcount);
        Assert.AreEqual(1, preview.HeadcountChanges.Count);
        Assert.AreEqual(1, preview.HeadcountChanges[0].Before);
        Assert.AreEqual(3, preview.HeadcountChanges[0].After);
    }

    [Test]
    public void 인원이_그대로면_변화량에_포함되지_않는다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 3));

        PlacementPreview preview = session.Preview(new Vector2Int(5, 5), null, maxUnits, null);

        Assert.AreEqual(0, preview.HeadcountChanges.Count);
        Assert.AreEqual(1, preview.CandidateSynergy.Headcount);
    }

    //생성 오류
    [Test]
    public void 없는_아이템이나_아이템_밖_셀로_만들면_예외다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(bar3), 3, 2);
        LayoutSnapshot snapshot = Snapshot(grid);

        Assert.Throws<ArgumentException>(() => new DragSession(snapshot, 99, new Vector2Int(3, 2)));
        Assert.Throws<ArgumentException>(() => new DragSession(snapshot, 1, new Vector2Int(0, 0)));
    }

    //대기 슬롯 출신 (F10b)
    [Test]
    public void 대기_출신_세션은_가상_ID와_출처를_갖고_첫_기본_셀을_커서_아래에_둔다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        DragSession session = new(Snapshot(grid), new ItemInstance(99, Weapon(bar3)), 4);

        PlacementPreview preview = session.Preview(new Vector2Int(5, 5), null, maxUnits, null);

        Assert.AreEqual(DragSourceType.TRAY, session.Source);
        Assert.AreEqual(4, session.SlotIndex);
        Assert.AreEqual(DragSession.NewItemInstanceId, session.Original.InstanceId);
        Assert.AreEqual(new Vector2Int(5, 5), preview.Candidate.Position);
        Assert.IsTrue(preview.FromTray);
        Assert.IsTrue(preview.CanDrop);
    }

    [Test]
    public void 대기_출신은_격자에서_아무것도_빼지_않아_자기_자리가_따로_없다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        DragSession session = new(Snapshot(grid), new ItemInstance(99, Weapon(cell1)), 0);

        PlacementPreview preview = session.Preview(new Vector2Int(3, 3), null, maxUnits, null);

        Assert.AreEqual(PlaceCheckType.REPLACE, preview.Type);
        Assert.AreEqual(1, preview.Displaced.InstanceId);
    }

    [Test]
    public void 대기_출신_무기의_인원_변화량은_0에서_늘어난_값이다()
    {
        GridModel grid = NewGrid();
        DragSession session = new(Snapshot(grid), new ItemInstance(99, Weapon(square2)), 0);

        PlacementPreview preview = session.Preview(new Vector2Int(2, 2), null, maxUnits, null);

        Assert.AreEqual(1, preview.HeadcountChanges.Count);
        Assert.AreEqual(0, preview.HeadcountChanges[0].Before);
        Assert.AreEqual(1, preview.HeadcountChanges[0].After);
        Assert.AreEqual(DragSession.NewItemInstanceId, preview.HeadcountChanges[0].Weapon.InstanceId);
    }

    [Test]
    public void 교체는_대기에_자리가_있을_때만_허용되고_밀려난_무기는_0명으로_표시된다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(square2), 3, 3);
        Put(grid, 2, Weapon(square2), 0, 0);
        DragSession session = new(Snapshot(grid), 2, new Vector2Int(0, 0));

        PlacementPreview blocked = session.Preview(new Vector2Int(3, 3), null, maxUnits, null, false);
        PlacementPreview allowed = session.Preview(new Vector2Int(3, 3), null, maxUnits, null, true);

        Assert.IsTrue(blocked.IsReplace);
        Assert.IsFalse(blocked.CanDrop);
        Assert.AreEqual(1, blocked.Displaced.InstanceId);

        Assert.IsTrue(allowed.CanDrop);
        Assert.IsTrue(allowed.ReplaceAllowed);
        Assert.IsNotNull(allowed.CandidateSynergy);
        bool displacedToZero = false;
        foreach (HeadcountChange change in allowed.HeadcountChanges)
        {
            if (change.Weapon.InstanceId == 1 && change.After == 0) displacedToZero = true;
        }
        Assert.IsTrue(displacedToZero);
    }

    //드래그 중 격자 변경(Rebase)
    [Test]
    public void Rebase는_회전과_잡은_셀을_유지하고_새_격자로_판정한다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(cell1), 3, 3);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 3));
        session.Rotate();
        Assert.AreEqual(PlaceCheckType.VALID, session.Preview(new Vector2Int(6, 6), null, maxUnits, null).Type);

        Put(grid, 2, Weapon(cell1), 6, 6);
        DragSession rebased = session.Rebase(Snapshot(grid));

        Assert.AreEqual(1, rebased.Rotation);
        Assert.AreEqual(DragSourceType.GRID, rebased.Source);
        PlacementPreview preview = rebased.Preview(new Vector2Int(6, 6), null, maxUnits, null, true);
        Assert.AreEqual(PlaceCheckType.REPLACE, preview.Type);
        Assert.AreEqual(new Vector2Int(6, 6), preview.Candidate.Position);
        Assert.AreEqual(PlaceCheckType.VALID, rebased.Preview(new Vector2Int(3, 3), null, maxUnits, null).Type);
    }

    [Test]
    public void Rebase는_잡은_아이템이_새_격자에_없으면_null이다()
    {
        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(cell1), 3, 3);
        DragSession session = new(Snapshot(grid), 1, new Vector2Int(3, 3));

        Assert.IsNull(session.Rebase(Snapshot(NewGrid())));
    }

    [Test]
    public void 대기_출신_Rebase는_슬롯과_아이템을_유지한다()
    {
        ItemInstance item = new(99, Weapon(cell1));
        DragSession session = new(Snapshot(NewGrid()), item, 2);

        GridModel grid = NewGrid();
        Put(grid, 1, Weapon(cell1), 0, 0);
        DragSession rebased = session.Rebase(Snapshot(grid));

        Assert.AreEqual(DragSourceType.TRAY, rebased.Source);
        Assert.AreEqual(2, rebased.SlotIndex);
        Assert.AreSame(item, rebased.Original.Item);
        Assert.AreEqual(PlaceCheckType.REPLACE, rebased.Preview(new Vector2Int(0, 0), null, maxUnits, null).Type);
    }
}
