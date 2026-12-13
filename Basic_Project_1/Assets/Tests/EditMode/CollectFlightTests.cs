using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//CollectFlight 검증. 획득 결과(등급 높은 순으로 처리돼 순서가 바뀜)를 같은 아이템의 드랍 위치·색과 짝짓고, 못 찾으면 마지막 드랍을 쓰는지 확인한다.
public class CollectFlightTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static AcquireResult Placed(int id, ItemDataSO data, RarityType rarity)
    {
        return AcquireResult.Placed(new ItemInstance(id, data, null, rarity), id, Vector2Int.zero, 0);
    }

    [Test]
    public void 결과_순서가_드랍_순서와_달라도_같은_아이템의_드랍_위치와_색을_붙인다()
    {
        WeaponItemSO common = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        WeaponItemSO rare = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        List<ItemSpec> specs = new() { new ItemSpec(common, null, RarityType.COMMON), new ItemSpec(rare, null, RarityType.RARE) };
        List<Vector3> positions = new() { new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f) };
        List<Color> colors = new() { Color.white, Color.blue };
        List<AcquireResult> results = new() { Placed(1, rare, RarityType.RARE), Placed(2, common, RarityType.COMMON) };

        List<CollectFlight> flights = CollectFlight.Build(specs, positions, colors, results);

        Assert.AreEqual(2, flights.Count);
        Assert.AreEqual(positions[1], flights[0].WorldStart);
        Assert.AreEqual(Color.blue, flights[0].RarityColor);
        Assert.AreEqual(positions[0], flights[1].WorldStart);
        Assert.AreEqual(Color.white, flights[1].RarityColor);
    }

    [Test]
    public void 같은_아이템이_여러_개면_드랍을_앞에서부터_하나씩_쓴다()
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        List<ItemSpec> specs = new() { new ItemSpec(item), new ItemSpec(item) };
        List<Vector3> positions = new() { new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f) };
        List<Color> colors = new() { Color.red, Color.green };
        List<AcquireResult> results = new() { Placed(1, item, RarityType.COMMON), Placed(2, item, RarityType.COMMON) };

        List<CollectFlight> flights = CollectFlight.Build(specs, positions, colors, results);

        Assert.AreEqual(positions[0], flights[0].WorldStart);
        Assert.AreEqual(positions[1], flights[1].WorldStart);
    }

    [Test]
    public void 짝이_없는_결과는_마지막_드랍의_위치와_색을_쓴다()
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        WeaponItemSO other = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        List<ItemSpec> specs = new() { new ItemSpec(item) };
        List<Vector3> positions = new() { new Vector3(3f, 0f, 0f) };
        List<Color> colors = new() { Color.red };
        List<AcquireResult> results = new() { Placed(1, item, RarityType.COMMON), Placed(2, other, RarityType.COMMON) };

        List<CollectFlight> flights = CollectFlight.Build(specs, positions, colors, results);

        Assert.AreEqual(2, flights.Count);
        Assert.AreEqual(positions[0], flights[1].WorldStart);
        Assert.AreEqual(Color.red, flights[1].RarityColor);
    }

    [Test]
    public void 드랍이_없거나_결과가_없으면_빈_목록이다()
    {
        Assert.AreEqual(0, CollectFlight.Build(new List<ItemSpec>(), new List<Vector3>(), new List<Color>(), new List<AcquireResult>()).Count);
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        Assert.AreEqual(0, CollectFlight.Build(new List<ItemSpec> { new ItemSpec(item) }, new List<Vector3> { Vector3.zero }, new List<Color> { Color.white }, null).Count);
    }

    [Test]
    public void 유물은_드랍_등급과_상관없이_같은_아이템으로_짝지어진다()
    {
        RelicItemSO relic = TestSoFactory.Relic(cell1);
        List<ItemSpec> specs = new() { new ItemSpec(relic, null, RarityType.EPIC) };
        List<Vector3> positions = new() { new Vector3(1f, 0f, 0f), new Vector3(9f, 0f, 0f) };
        List<Color> colors = new() { Color.red, Color.green };
        List<AcquireResult> results = new() { AcquireResult.Tray(new ItemInstance(1, relic, null, RarityType.EPIC), 0) };

        List<CollectFlight> flights = CollectFlight.Build(specs, positions, colors, results);

        Assert.AreEqual(positions[0], flights[0].WorldStart);
    }
}
