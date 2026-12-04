using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//DropCreator 검증. 꺼내면 활성·드랍 루트 하위, 반납하면 비활성·풀 루트 하위, 반납 후 재사용 시 회수 상태가 지워지고 아이콘을 새로 만들지 않음을 확인한다.
public class DropCreatorTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private DropCreator creator;

    [SetUp]
    public void SetUp()
    {
        creator = TestCreators.Drop(created);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private static WeaponItemSO Item(string displayName)
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: displayName);
    }

    [Test]
    public void 꺼내면_활성_상태로_드랍_루트_아래에_있다()
    {
        DropView view = creator.GetDrop();

        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Drops"), view.transform.parent);
    }

    [Test]
    public void 반납하면_비활성_상태로_풀_루트_아래에_보관된다()
    {
        DropView view = creator.GetDrop();

        creator.ReleaseDrop(view);

        Assert.IsFalse(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Pool"), view.transform.parent);
    }

    [Test]
    public void 재사용된_드랍은_회수_상태가_지워지고_새_값으로_초기화된다()
    {
        DropView view = creator.GetDrop();
        view.Initialize(Item("활"), null, Color.green, Vector3.zero);
        int childCount = view.transform.childCount;
        view.StartCollect(new Vector3(-4f, 0f, 0f), 0.5f);
        view.Tick(1f);
        creator.ReleaseDrop(view);

        DropView reused = creator.GetDrop();
        reused.Initialize(Item("검"), null, Color.red, new Vector3(2f, 1f, 0f));

        Assert.AreSame(view, reused);
        Assert.IsFalse(reused.IsCollecting);
        Assert.IsFalse(reused.IsCollected);
        Assert.AreEqual(Color.red, reused.IconColor);
        Assert.AreEqual(new Vector3(2f, 1f, 0f), reused.transform.position);
        Assert.AreEqual(childCount, reused.transform.childCount);
    }
}
