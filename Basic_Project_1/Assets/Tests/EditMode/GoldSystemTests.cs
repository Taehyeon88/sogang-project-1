using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F16 GoldSystem·GoldUI 검증. 골드가 더해질 때마다 이벤트가 나고 0 이하는 무시하며, 골드 표시가 켜질 때와 바뀔 때 숫자를 맞추는지 확인한다.
public class GoldSystemTests
{
    private readonly List<GameObject> created = new();
    private GoldSystem gold;

    [SetUp]
    public void SetUp()
    {
        GameObject goldObject = new("GoldSystemTest");
        created.Add(goldObject);
        gold = goldObject.AddComponent<GoldSystem>();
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

    private GoldUI MakeUI()
    {
        GameObject textObject = new("GoldText", typeof(RectTransform), typeof(Text));
        created.Add(textObject);
        GameObject uiObject = new("GoldUITest", typeof(RectTransform));
        created.Add(uiObject);
        GoldUI ui = uiObject.AddComponent<GoldUI>();
        SerializedObject so = new(ui);
        so.FindProperty("gold").objectReferenceValue = gold;
        so.FindProperty("goldText").objectReferenceValue = textObject.GetComponent<Text>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    [Test]
    public void 처음_골드는_0이다()
    {
        Assert.AreEqual(0, gold.Gold);
    }

    [Test]
    public void 더하면_쌓이고_바뀐_총액으로_이벤트가_난다()
    {
        List<int> events = new();
        gold.OnGoldChanged += events.Add;

        gold.Add(15);
        gold.Add(25);

        Assert.AreEqual(40, gold.Gold);
        CollectionAssert.AreEqual(new[] { 15, 40 }, events);
    }

    [Test]
    public void 영_이하는_무시한다()
    {
        int events = 0;
        gold.OnGoldChanged += _ => events++;

        gold.Add(0);
        gold.Add(-5);

        Assert.AreEqual(0, gold.Gold);
        Assert.AreEqual(0, events);
    }

    [Test]
    public void 골드_표시는_켜질_때_현재_골드를_보여주고_바뀌면_따라간다()
    {
        gold.Add(15);
        GoldUI ui = MakeUI();

        TestLifecycle.Enable(ui);
        Assert.AreEqual("골드 15", ui.Message);

        gold.Add(45);
        Assert.AreEqual("골드 60", ui.Message);

        TestLifecycle.Disable(ui);
        gold.Add(1);
        Assert.AreEqual("골드 60", ui.Message);
    }
}
