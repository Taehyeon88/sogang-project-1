using NUnit.Framework;
using UnityEngine;

//F10a TrayModel 검증. 첫 빈 칸에 추가, 가득 참, 개수·용량, 빈 칸 표현을 확인한다.
public class TrayModelTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static ItemInstance Item()
    {
        return new ItemInstance(1, TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass()));
    }

    [Test]
    public void 첫_빈_칸에_추가하고_슬롯_번호를_돌려준다()
    {
        TrayModel tray = new(3);
        ItemInstance first = Item();
        ItemInstance second = Item();

        Assert.IsTrue(tray.TryAdd(first, out int firstSlot));
        Assert.IsTrue(tray.TryAdd(second, out int secondSlot));

        Assert.AreEqual(0, firstSlot);
        Assert.AreEqual(1, secondSlot);
        Assert.AreSame(first, tray.Slots[0]);
        Assert.AreSame(second, tray.Slots[1]);
    }

    [Test]
    public void 가득_차면_추가가_실패한다()
    {
        TrayModel tray = new(2);
        tray.TryAdd(Item(), out _);
        tray.TryAdd(Item(), out _);

        bool added = tray.TryAdd(Item(), out int slot);

        Assert.IsFalse(added);
        Assert.AreEqual(-1, slot);
        Assert.IsTrue(tray.IsFull);
        Assert.AreEqual(2, tray.Count);
    }

    [Test]
    public void 개수와_용량이_맞고_빈_칸은_null이다()
    {
        TrayModel tray = new(7);

        Assert.AreEqual(7, tray.Capacity);
        Assert.AreEqual(7, tray.Slots.Count);
        Assert.AreEqual(0, tray.Count);
        Assert.IsFalse(tray.IsFull);
        Assert.IsNull(tray.Slots[0]);

        tray.TryAdd(Item(), out _);
        Assert.AreEqual(1, tray.Count);
    }

    [Test]
    public void null_아이템은_추가되지_않는다()
    {
        TrayModel tray = new(2);

        Assert.IsFalse(tray.TryAdd(null, out _));
        Assert.AreEqual(0, tray.Count);
    }

    [Test]
    public void 용량이_0_이하면_예외다()
    {
        Assert.Throws<System.ArgumentException>(() => new TrayModel(0));
    }

    [Test]
    public void Remove는_아이템을_돌려주고_칸을_비운다()
    {
        TrayModel tray = new(3);
        ItemInstance item = Item();
        tray.TryAdd(Item(), out _);
        tray.TryAdd(item, out int slot);

        ItemInstance removed = tray.Remove(slot);

        Assert.AreSame(item, removed);
        Assert.IsNull(tray.Slots[slot]);
        Assert.AreEqual(1, tray.Count);
    }

    [Test]
    public void 비운_칸은_다음_추가에서_다시_쓰인다()
    {
        TrayModel tray = new(3);
        tray.TryAdd(Item(), out _);
        tray.TryAdd(Item(), out _);
        tray.Remove(0);

        tray.TryAdd(Item(), out int slot);

        Assert.AreEqual(0, slot);
    }

    [Test]
    public void 빈_칸이나_범위_밖을_Remove하면_null이고_개수는_그대로다()
    {
        TrayModel tray = new(3);
        tray.TryAdd(Item(), out _);

        Assert.IsNull(tray.Remove(1));
        Assert.IsNull(tray.Remove(-1));
        Assert.IsNull(tray.Remove(3));
        Assert.AreEqual(1, tray.Count);
    }

    [Test]
    public void HasRoom은_가득_차면_false다()
    {
        TrayModel tray = new(1);
        Assert.IsTrue(tray.HasRoom);

        tray.TryAdd(Item(), out _);
        Assert.IsFalse(tray.HasRoom);
    }
}
