using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//유물 조각 시스템·표시 검증. 조각이 더해질 때마다 이벤트가 나고 0 이하는 무시하며, 조각 표시가 켜질 때와 바뀔 때 숫자를 맞추는지 확인한다.
public class FragmentSystemTests
{
    private readonly List<GameObject> created = new();
    private FragmentSystem fragments;

    [SetUp]
    public void SetUp()
    {
        GameObject fragmentObject = new("FragmentSystemTest");
        created.Add(fragmentObject);
        fragments = fragmentObject.AddComponent<FragmentSystem>();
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

    private FragmentUI MakeUI()
    {
        GameObject textObject = new("FragmentText", typeof(RectTransform), typeof(Text));
        created.Add(textObject);
        GameObject uiObject = new("FragmentUITest", typeof(RectTransform));
        created.Add(uiObject);
        FragmentUI ui = uiObject.AddComponent<FragmentUI>();
        SerializedObject so = new(ui);
        so.FindProperty("fragments").objectReferenceValue = fragments;
        so.FindProperty("fragmentText").objectReferenceValue = textObject.GetComponent<Text>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    [Test]
    public void 처음_조각은_0이다()
    {
        Assert.AreEqual(0, fragments.Fragments);
    }

    [Test]
    public void 더하면_쌓이고_바뀐_총량으로_이벤트가_난다()
    {
        List<int> events = new();
        fragments.OnFragmentsChanged += events.Add;

        fragments.Add(10);
        fragments.Add(30);

        Assert.AreEqual(40, fragments.Fragments);
        CollectionAssert.AreEqual(new[] { 10, 40 }, events);
    }

    [Test]
    public void 영_이하는_무시한다()
    {
        int events = 0;
        fragments.OnFragmentsChanged += _ => events++;

        fragments.Add(0);
        fragments.Add(-5);

        Assert.AreEqual(0, fragments.Fragments);
        Assert.AreEqual(0, events);
    }

    [Test]
    public void 조각_표시는_켜질_때_현재_조각을_보여주고_바뀌면_따라간다()
    {
        fragments.Add(10);
        FragmentUI ui = MakeUI();

        TestLifecycle.Enable(ui);
        Assert.AreEqual("10", ui.Message);

        fragments.Add(100);
        Assert.AreEqual("110", ui.Message);

        TestLifecycle.Disable(ui);
        fragments.Add(1);
        Assert.AreEqual("110", ui.Message);
    }
}
