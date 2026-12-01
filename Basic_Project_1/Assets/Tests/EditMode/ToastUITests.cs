using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//F10a ToastUI 검증. 토스트 추가, 최대 개수 초과 시 오래된 것 제거, 시간 경과로 사라짐을 확인한다.
public class ToastUITests
{
    private readonly List<GameObject> created = new();
    private ToastUI toast;

    [SetUp]
    public void SetUp()
    {
        GameObject go = new("ToastUITest", typeof(RectTransform));
        created.Add(go);
        toast = go.AddComponent<ToastUI>();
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
    public void Show는_토스트를_추가한다()
    {
        toast.Show("안녕");

        Assert.AreEqual(1, toast.Count);
        Assert.AreEqual("안녕", toast.GetMessage(0));
    }

    [Test]
    public void 최대_개수를_넘으면_오래된_것이_먼저_사라진다()
    {
        for (int i = 0; i < 5; i++) toast.Show($"메시지{i}");

        Assert.AreEqual(4, toast.Count);
        Assert.AreEqual("메시지1", toast.GetMessage(0));
        Assert.AreEqual("메시지4", toast.GetMessage(3));
    }

    [Test]
    public void 시간이_지나면_사라진다()
    {
        toast.Show("잠깐");

        toast.Tick(1f);
        Assert.AreEqual(1, toast.Count);

        toast.Tick(2f);
        Assert.AreEqual(0, toast.Count);
    }

    [Test]
    public void 먼저_뜬_토스트가_먼저_사라진다()
    {
        toast.Show("먼저");
        toast.Tick(2f);
        toast.Show("나중");

        toast.Tick(1f);

        Assert.AreEqual(1, toast.Count);
        Assert.AreEqual("나중", toast.GetMessage(0));
    }
}
