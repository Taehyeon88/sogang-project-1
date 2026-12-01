using NUnit.Framework;
using UnityEngine;

//F12 HoverTarget 검증. 팩토리별 종류·값, 같은 대상 판정(화면 사각형 무시), 강조 ID를 확인한다.
public class HoverTargetTests
{
    private static readonly Rect rectA = new Rect(0f, 0f, 10f, 10f);
    private static readonly Rect rectB = new Rect(50f, 50f, 10f, 10f);

    [Test]
    public void None은_대상_없음이다()
    {
        HoverTarget none = HoverTarget.None;

        Assert.IsTrue(none.IsNone);
        Assert.AreEqual(HoverTargetType.NONE, none.Type);
        Assert.AreEqual(-1, none.HighlightId);
    }

    [Test]
    public void 팩토리는_종류와_값을_담는다()
    {
        HoverTarget grid = HoverTarget.GridItem(3, rectA);
        HoverTarget tray = HoverTarget.TrayItem(2, rectA);
        HoverTarget unit = HoverTarget.Unit(5, rectA);
        HoverTarget row = HoverTarget.SquadRow(7, rectA);

        Assert.AreEqual(HoverTargetType.GRID_ITEM, grid.Type);
        Assert.AreEqual(3, grid.InstanceId);
        Assert.AreEqual(HoverTargetType.TRAY_ITEM, tray.Type);
        Assert.AreEqual(2, tray.SlotIndex);
        Assert.AreEqual(HoverTargetType.UNIT, unit.Type);
        Assert.AreEqual(5, unit.InstanceId);
        Assert.AreEqual(HoverTargetType.SQUAD_ROW, row.Type);
        Assert.AreEqual(7, row.InstanceId);
    }

    [Test]
    public void 같은_종류_ID_슬롯이면_화면_사각형이_달라도_같은_대상이다()
    {
        Assert.IsTrue(HoverTarget.GridItem(3, rectA).IsSameTarget(HoverTarget.GridItem(3, rectB)));
        Assert.IsFalse(HoverTarget.GridItem(3, rectA).IsSameTarget(HoverTarget.GridItem(4, rectA)));
        Assert.IsFalse(HoverTarget.GridItem(3, rectA).IsSameTarget(HoverTarget.Unit(3, rectA)));
        Assert.IsFalse(HoverTarget.TrayItem(1, rectA).IsSameTarget(HoverTarget.TrayItem(2, rectA)));
        Assert.IsTrue(HoverTarget.None.IsSameTarget(HoverTarget.None));
    }

    [Test]
    public void 강조_ID는_대기_슬롯과_없음에서는_음수_1이다()
    {
        Assert.AreEqual(4, HoverTarget.GridItem(4, rectA).HighlightId);
        Assert.AreEqual(4, HoverTarget.Unit(4, rectA).HighlightId);
        Assert.AreEqual(4, HoverTarget.SquadRow(4, rectA).HighlightId);
        Assert.AreEqual(-1, HoverTarget.TrayItem(4, rectA).HighlightId);
    }
}
