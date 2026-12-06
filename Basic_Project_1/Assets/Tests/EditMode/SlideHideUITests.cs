using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//SlideHideUI 검증. 즉시 숨김/표시(Snap)가 알파·레이캐스트·위치에 반영되는지, 숨기기 시작하면 입력이 바로 꺼지는지, reveal 참조가 없어도 예외 없이 보이는 상태를 유지하는지 확인한다.
public class SlideHideUITests
{
    private static readonly Vector2 ShownPosition = new(10f, -20f);
    private const float Offset = 90f;

    private GameObject root;
    private RectTransform bar;
    private CanvasGroup group;
    private SlideHideUI ui;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("SlideHideUITest", typeof(RectTransform), typeof(CanvasGroup), typeof(SlideHideUI));
        bar = root.GetComponent<RectTransform>();
        bar.anchoredPosition = ShownPosition;
        group = root.GetComponent<CanvasGroup>();
        ui = root.GetComponent<SlideHideUI>();

        SerializedObject so = new(ui);
        so.FindProperty("target").objectReferenceValue = bar;
        so.FindProperty("canvasGroup").objectReferenceValue = group;
        so.FindProperty("hiddenOffsetY").floatValue = Offset;
        so.ApplyModifiedPropertiesWithoutUndo();
        typeof(SlideHideUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root.transform.root.gameObject);
    }

    [Test]
    public void 숨김으로_스냅하면_알파_0이고_레이캐스트가_꺼지고_위로_올라간다()
    {
        ui.Snap(false);

        Assert.AreEqual(0f, group.alpha);
        Assert.IsFalse(group.blocksRaycasts);
        Assert.IsFalse(group.interactable);
        Assert.AreEqual(ShownPosition + new Vector2(0f, Offset), bar.anchoredPosition);
        Assert.IsFalse(ui.IsRevealedGoal);
        Assert.AreEqual(0f, ui.Progress);
    }

    [Test]
    public void 표시로_스냅하면_알파_1이고_원래_위치로_돌아온다()
    {
        ui.Snap(false);

        ui.Snap(true);

        Assert.AreEqual(1f, group.alpha);
        Assert.IsTrue(group.blocksRaycasts);
        Assert.IsTrue(group.interactable);
        Assert.AreEqual(ShownPosition, bar.anchoredPosition);
        Assert.IsTrue(ui.IsRevealedGoal);
        Assert.AreEqual(1f, ui.Progress);
    }

    [Test]
    public void 숨기기_시작하면_레이캐스트와_상호작용이_즉시_꺼지고_다시_보이면_즉시_켜진다()
    {
        ui.SetRevealed(false);

        Assert.IsFalse(group.blocksRaycasts);
        Assert.IsFalse(group.interactable);
        Assert.IsFalse(ui.IsRevealedGoal);

        ui.SetRevealed(true);

        Assert.IsTrue(group.blocksRaycasts);
        Assert.IsTrue(group.interactable);
        Assert.IsTrue(ui.IsRevealedGoal);
    }

    private RectTransform AttachClosedSlot(Vector3 slotLocalPosition)
    {
        GameObject parent = new("SlideHideUITestParent", typeof(RectTransform));
        bar.SetParent(parent.transform, false);
        bar.anchoredPosition = ShownPosition;
        RectTransform slot = new GameObject("ClosedSlot", typeof(RectTransform)).GetComponent<RectTransform>();
        slot.SetParent(parent.transform, false);
        slot.localPosition = slotLocalPosition;

        SerializedObject so = new(ui);
        so.FindProperty("closedSlot").objectReferenceValue = slot;
        so.ApplyModifiedPropertiesWithoutUndo();
        typeof(SlideHideUI).GetField("shownCached", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, false);
        typeof(SlideHideUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, null);
        return slot;
    }

    [Test]
    public void 인벤토리가_닫히면_표시_스냅_시_바가_closedSlot_자리에_놓인다()
    {
        AttachClosedSlot(new Vector3(10f, 100f, 0f));

        ui.SetInventoryOpen(false);
        ui.Snap(true);

        Assert.IsFalse(ui.IsInventoryOpenBase);
        Assert.AreEqual(new Vector2(10f, 100f), bar.anchoredPosition);
    }

    [Test]
    public void 인벤토리가_다시_열리면_원래_자리로_돌아온다()
    {
        AttachClosedSlot(new Vector3(10f, 100f, 0f));
        ui.SetInventoryOpen(false);
        ui.Snap(true);

        ui.SetInventoryOpen(true);

        Assert.IsTrue(ui.IsInventoryOpenBase);
        Assert.AreEqual(ShownPosition, bar.anchoredPosition);
    }

    [Test]
    public void closedSlot이_없으면_인벤토리가_닫혀도_원래_자리를_유지한다()
    {
        ui.SetInventoryOpen(false);
        ui.Snap(true);

        Assert.AreEqual(ShownPosition, bar.anchoredPosition);
    }

    [Test]
    public void reveal_참조가_없어도_OnEnable과_OnDisable이_예외_없이_보이는_상태를_유지한다()
    {
        Assert.DoesNotThrow(() =>
        {
            TestLifecycle.Enable(ui);
            TestLifecycle.Disable(ui);
        });

        Assert.IsTrue(ui.IsRevealedGoal);
        Assert.AreEqual(ShownPosition, bar.anchoredPosition);
    }
}
