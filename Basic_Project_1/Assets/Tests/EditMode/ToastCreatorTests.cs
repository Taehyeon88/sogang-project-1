using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//ToastCreator 검증. 토스트를 요청한 부모 아래에 켜서 꺼내 주고, 반납하면 문구를 지운 채 꺼서 풀 루트에 보관했다가 다시 꺼낼 때 재사용하는지 확인한다.
public class ToastCreatorTests
{
    private readonly List<GameObject> created = new();
    private ToastCreator creator;
    private Transform poolRoot;
    private Transform parent;

    [SetUp]
    public void SetUp()
    {
        creator = TestPrefabs.ToastCreator(created, out poolRoot);
        GameObject parentObject = new("ToastParentForTest", typeof(RectTransform));
        created.Add(parentObject);
        parent = parentObject.transform;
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

    [Test]
    public void 꺼낸_토스트는_요청한_부모_아래에_켜져_있다()
    {
        ToastMessageUI toast = creator.GetToast(parent);

        Assert.AreEqual(parent, toast.transform.parent);
        Assert.IsTrue(toast.gameObject.activeSelf);
    }

    [Test]
    public void 반납한_토스트는_꺼진_채_풀_루트로_가고_문구가_지워진다()
    {
        ToastMessageUI toast = creator.GetToast(parent);
        toast.Show("안녕", 2f);

        creator.ReleaseToast(toast);

        Assert.AreEqual(poolRoot, toast.transform.parent);
        Assert.IsFalse(toast.gameObject.activeSelf);
        Assert.AreEqual(string.Empty, toast.Message);
        Assert.AreEqual(0f, toast.Remaining);
    }

    [Test]
    public void 반납한_토스트를_다시_꺼내면_같은_오브젝트를_재사용한다()
    {
        ToastMessageUI first = creator.GetToast(parent);
        creator.ReleaseToast(first);

        ToastMessageUI second = creator.GetToast(parent);

        Assert.AreSame(first, second);
        Assert.AreEqual(0, poolRoot.childCount);
    }
}
