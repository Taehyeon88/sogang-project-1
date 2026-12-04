using NUnit.Framework;
using UnityEngine;

//F10a AcquisitionQueue 검증. 등급 높은 순(에픽 > 희귀 > 일반), 같은 등급은 들어온 순, 빈 큐, 개수를 확인한다.
public class AcquisitionQueueTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static ItemSpec Item(RarityType rarity)
    {
        return new ItemSpec(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass()), null, rarity);
    }

    [Test]
    public void 등급_높은_순으로_꺼낸다()
    {
        AcquisitionQueue queue = new();
        ItemSpec common = Item(RarityType.COMMON);
        ItemSpec epic = Item(RarityType.EPIC);
        ItemSpec rare = Item(RarityType.RARE);
        queue.Enqueue(common);
        queue.Enqueue(epic);
        queue.Enqueue(rare);

        queue.TryDequeue(out ItemSpec first);
        queue.TryDequeue(out ItemSpec second);
        queue.TryDequeue(out ItemSpec third);

        Assert.AreSame(epic.Data, first.Data);
        Assert.AreSame(rare.Data, second.Data);
        Assert.AreSame(common.Data, third.Data);
    }

    [Test]
    public void 같은_등급은_들어온_순이다()
    {
        AcquisitionQueue queue = new();
        ItemSpec a = Item(RarityType.RARE);
        ItemSpec b = Item(RarityType.RARE);
        ItemSpec c = Item(RarityType.RARE);
        queue.Enqueue(a);
        queue.Enqueue(b);
        queue.Enqueue(c);

        queue.TryDequeue(out ItemSpec first);
        queue.TryDequeue(out ItemSpec second);
        queue.TryDequeue(out ItemSpec third);

        Assert.AreSame(a.Data, first.Data);
        Assert.AreSame(b.Data, second.Data);
        Assert.AreSame(c.Data, third.Data);
    }

    [Test]
    public void 비어_있으면_false다()
    {
        AcquisitionQueue queue = new();

        Assert.IsFalse(queue.TryDequeue(out ItemSpec item));
        Assert.IsNull(item.Data);
    }

    [Test]
    public void Count는_넣고_꺼낼_때_바뀐다()
    {
        AcquisitionQueue queue = new();
        queue.Enqueue(Item(RarityType.COMMON));
        queue.Enqueue(Item(RarityType.RARE));
        queue.Enqueue(default);

        Assert.AreEqual(2, queue.Count);

        queue.TryDequeue(out _);
        Assert.AreEqual(1, queue.Count);
    }
}
