using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F10a ToastUI 검증. 토스트 추가, 최대 개수 초과 시 오래된 것 제거, 시간 경과로 사라짐, 사라진 토스트의 풀 반납·재사용을 확인한다.
public class ToastUITests
{
    private readonly List<GameObject> created = new();
    private ToastUI toast;
    private Transform poolRoot;

    [SetUp]
    public void SetUp()
    {
        GameObject go = new("ToastUITest", typeof(RectTransform));
        created.Add(go);
        toast = go.AddComponent<ToastUI>();
        TestPrefabs.ConnectToast(toast, TestPrefabs.ToastCreator(created, out poolRoot));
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

    [Test]
    public void 최대_개수를_넘어도_토스트_오브젝트는_최대_개수만큼만_만든다()
    {
        for (int i = 0; i < 10; i++) toast.Show($"메시지{i}");

        Assert.AreEqual(4, toast.transform.childCount);
        Assert.AreEqual(0, poolRoot.childCount);
    }

    [Test]
    public void 수명이_끝난_토스트는_풀에_반납되고_다음_표시에_재사용된다()
    {
        toast.Show("처음");
        Transform first = toast.transform.GetChild(0);

        toast.Tick(3f);

        Assert.AreEqual(0, toast.transform.childCount);
        Assert.AreEqual(first, poolRoot.GetChild(0));
        Assert.IsFalse(first.gameObject.activeSelf);

        toast.Show("다음");

        Assert.AreEqual(first, toast.transform.GetChild(0));
        Assert.IsTrue(first.gameObject.activeSelf);
        Assert.AreEqual("다음", toast.GetMessage(0));
    }

    [Test]
    public void 인벤토리_열림_여부에_따라_시작_위치가_바뀐다()
    {
        SerializedObject so = new(toast);
        so.FindProperty("topMargin").floatValue = 100f;
        so.FindProperty("closedTopMargin").floatValue = 40f;
        so.ApplyModifiedPropertiesWithoutUndo();

        toast.Show("위치");
        RectTransform rect = (RectTransform)toast.transform.GetChild(0);
        Assert.AreEqual(-40f, rect.anchoredPosition.y);

        toast.SetInventoryOpen(true);
        Assert.AreEqual(-100f, rect.anchoredPosition.y);

        toast.SetInventoryOpen(false);
        Assert.AreEqual(-40f, rect.anchoredPosition.y);
    }
}
