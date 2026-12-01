using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//치트 CheatItemFilter 검증. 없는 것만 반환, 목록 순서 유지, 중복·null 제외, 모두 보유·owned 비어 있음을 확인한다.
public class CheatItemFilterTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static WeaponItemSO Item(string name)
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name);
    }

    [Test]
    public void 하나도_가지고_있지_않으면_전부_반환한다()
    {
        List<ItemDataSO> wanted = new() { Item("a"), Item("b"), Item("c") };

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(wanted, new List<ItemDataSO>());

        CollectionAssert.AreEqual(wanted, result);
    }

    [Test]
    public void 가진_아이템만_제외한다()
    {
        WeaponItemSO a = Item("a");
        WeaponItemSO b = Item("b");
        WeaponItemSO c = Item("c");

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(new ItemDataSO[] { a, b, c }, new ItemDataSO[] { b });

        CollectionAssert.AreEqual(new ItemDataSO[] { a, c }, result);
    }

    [Test]
    public void 지급_목록의_순서를_유지한다()
    {
        WeaponItemSO a = Item("a");
        WeaponItemSO b = Item("b");
        WeaponItemSO c = Item("c");

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(new ItemDataSO[] { c, a, b }, new ItemDataSO[] { a });

        CollectionAssert.AreEqual(new ItemDataSO[] { c, b }, result);
    }

    [Test]
    public void 같은_에셋이_중복된_지급_목록은_한_번만_반환한다()
    {
        WeaponItemSO a = Item("a");

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(new ItemDataSO[] { a, a, a }, new ItemDataSO[0]);

        Assert.AreEqual(1, result.Count);
    }

    [Test]
    public void null_항목은_무시한다()
    {
        WeaponItemSO a = Item("a");

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(new ItemDataSO[] { null, a, null }, new ItemDataSO[] { null });

        CollectionAssert.AreEqual(new ItemDataSO[] { a }, result);
    }

    [Test]
    public void 모두_가지고_있으면_빈_목록이다()
    {
        WeaponItemSO a = Item("a");
        WeaponItemSO b = Item("b");

        List<ItemDataSO> result = CheatItemFilter.FilterMissing(new ItemDataSO[] { a, b }, new ItemDataSO[] { b, a });

        Assert.AreEqual(0, result.Count);
    }

    [Test]
    public void owned나_wanted가_null이어도_오류_없이_동작한다()
    {
        WeaponItemSO a = Item("a");

        Assert.AreEqual(1, CheatItemFilter.FilterMissing(new ItemDataSO[] { a }, null).Count);
        Assert.AreEqual(0, CheatItemFilter.FilterMissing(null, new ItemDataSO[] { a }).Count);
    }
}
