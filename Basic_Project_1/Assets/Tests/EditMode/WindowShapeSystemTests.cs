using System.Reflection;
using NUnit.Framework;
using UnityEngine;

//WindowShapeSystem 검증. 인벤토리 열림/닫힘에 따라 영역을 자르고 풀며, 사각형이 그대로면 다시 만들지 않는지 확인한다(에디터에서 NativeWindow는 아무 일도 하지 않는다).
public class WindowShapeSystemTests
{
    private GameObject go;
    private GameObject areaGo;
    private WindowShapeSystem system;
    private WindowSystem window;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("WindowShapeSystemTest");
        window = go.AddComponent<WindowSystem>();
        system = go.AddComponent<WindowShapeSystem>();

        areaGo = new GameObject("Area", typeof(RectTransform));
        RectTransform area = areaGo.GetComponent<RectTransform>();
        area.anchorMin = area.anchorMax = Vector2.zero;
        area.pivot = Vector2.zero;
        area.anchoredPosition = new Vector2(20f, 20f);
        area.sizeDelta = new Vector2(40f, 40f);

        SetField(system, "window", window);
        SetField(system, "uiAreas", new[] { area });
        TestLifecycle.Enable(system);
    }

    [TearDown]
    public void TearDown()
    {
        TestLifecycle.Disable(system);
        if (areaGo != null) Object.DestroyImmediate(areaGo);
        if (go != null) Object.DestroyImmediate(go);
    }

    [Test]
    public void 닫힘이면_남길_UI_사각형으로_자른다()
    {
        system.Refresh(true);

        Assert.IsTrue(system.IsClipped);
        Assert.AreEqual(1, system.CurrentRects.Count);
    }

    [Test]
    public void 열림이면_자르기를_푼다()
    {
        system.Refresh(true);
        window.OpenInventory();

        Assert.IsFalse(system.IsClipped);
        Assert.IsNull(system.CurrentRects);
    }

    [Test]
    public void 열었다_다시_닫으면_다시_자른다()
    {
        window.OpenInventory();
        window.CloseInventory();

        Assert.IsTrue(system.IsClipped);
    }

    [Test]
    public void 사각형이_그대로면_다시_만들지_않는다()
    {
        system.Refresh(true);
        System.Collections.Generic.IReadOnlyList<RectInt> first = system.CurrentRects;

        system.Refresh(false);

        Assert.AreSame(first, system.CurrentRects);
    }

    [Test]
    public void 꺼진_UI는_사각형에서_빠지고_남은_게_없으면_전체를_쓴다()
    {
        areaGo.SetActive(false);

        system.Refresh(true);

        Assert.IsFalse(system.IsClipped);
    }

    private static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
