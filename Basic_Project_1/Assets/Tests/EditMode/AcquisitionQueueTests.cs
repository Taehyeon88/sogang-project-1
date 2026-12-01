using NUnit.Framework;
using UnityEngine;

//F10a AcquisitionQueue 검증. 희귀도 높은 순, 같은 희귀도는 들어온 순, 빈 큐, 개수를 확인한다.
public class AcquisitionQueueTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static WeaponItemSO Item(RarityType rarity)
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), rarity: rarity);
    }

    [Test]
    public void 희귀도_높은_순으로_꺼낸다()
    {
        AcquisitionQueue queue = new();
        WeaponItemSO common = Item(RarityType.COMMON);
        WeaponItemSO legendary = Item(RarityType.LEGENDARY);
        WeaponItemSO rare = Item(RarityType.RARE);
        queue.Enqueue(common);
        queue.Enqueue(legendary);
        queue.Enqueue(rare);

        queue.TryDequeue(out ItemDataSO first);
        queue.TryDequeue(out ItemDataSO second);
        queue.TryDequeue(out ItemDataSO third);

        Assert.AreSame(legendary, first);
        Assert.AreSame(rare, second);
        Assert.AreSame(common, third);
    }

    [Test]
    public void 같은_희귀도는_들어온_순이다()
    {
        AcquisitionQueue queue = new();
        WeaponItemSO a = Item(RarityType.RARE);
        WeaponItemSO b = Item(RarityType.RARE);
        WeaponItemSO c = Item(RarityType.RARE);
        queue.Enqueue(a);
        queue.Enqueue(b);
        queue.Enqueue(c);

        queue.TryDequeue(out ItemDataSO first);
        queue.TryDequeue(out ItemDataSO second);
        queue.TryDequeue(out ItemDataSO third);

        Assert.AreSame(a, first);
        Assert.AreSame(b, second);
        Assert.AreSame(c, third);
    }

    [Test]
    public void 비어_있으면_false다()
    {
        AcquisitionQueue queue = new();

        Assert.IsFalse(queue.TryDequeue(out ItemDataSO item));
        Assert.IsNull(item);
    }

    [Test]
    public void Count는_넣고_꺼낼_때_바뀐다()
    {
        AcquisitionQueue queue = new();
        queue.Enqueue(Item(RarityType.COMMON));
        queue.Enqueue(Item(RarityType.RARE));
        queue.Enqueue(null);

        Assert.AreEqual(2, queue.Count);

        queue.TryDequeue(out _);
        Assert.AreEqual(1, queue.Count);
    }
}
