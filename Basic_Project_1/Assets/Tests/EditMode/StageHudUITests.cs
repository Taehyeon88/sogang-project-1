using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F16 StageHudUI 검증. 스테이지·웨이브·남은 시간 문구, 이전·다음 버튼 활성과 버튼 입력이 StageSystem에 전달되는지, 판 실패 후 바로 첫 웨이브 표시로 돌아가는지 확인한다. 스테이지 고정·항상 위 토글 버튼이 요청을 전달하고 라벨 색이 켜짐/꺼짐을 따르는지도 확인한다.
public class StageHudUITests
{
    private readonly List<GameObject> created = new();
    private TestStage rig;
    private StageHudUI hud;
    private Button previousButton;
    private Button nextButton;
    private Button lockButton;
    private Button topmostButton;
    private TopmostSystem topmost;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        TestDataSystem.Clear();
    }

    private static WaveSpec Easy()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 20f, 8f);
    }

    private static WaveSpec Tough()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 100000f, 8f);
    }

    private static StageSO Stage(int number, params WaveSpec[] waves)
    {
        return TestSoFactory.Stage(number, 10, 5, null, null, waves);
    }

    private T Make<T>(string name) where T : Component
    {
        GameObject go = new(name, typeof(RectTransform), typeof(T));
        created.Add(go);
        return go.GetComponent<T>();
    }

    private void Setup(params StageSO[] stages)
    {
        Setup(true, stages);
    }

    private void Setup(bool withTopmost, params StageSO[] stages)
    {
        rig = TestStage.Make(created, stages);
        previousButton = Make<Button>("Previous");
        nextButton = Make<Button>("Next");
        lockButton = Make<Button>("Lock");
        topmostButton = Make<Button>("Topmost");
        topmost = withTopmost ? Make<TopmostSystem>("TopmostSystem") : null;

        GameObject uiObject = new("StageHudUITest", typeof(RectTransform));
        created.Add(uiObject);
        hud = uiObject.AddComponent<StageHudUI>();
        SerializedObject so = new(hud);
        so.FindProperty("stage").objectReferenceValue = rig.Stage;
        so.FindProperty("stageText").objectReferenceValue = Make<Text>("StageText");
        so.FindProperty("waveText").objectReferenceValue = Make<Text>("WaveText");
        so.FindProperty("timerText").objectReferenceValue = Make<Text>("TimerText");
        so.FindProperty("previousButton").objectReferenceValue = previousButton;
        so.FindProperty("nextButton").objectReferenceValue = nextButton;
        so.FindProperty("topmost").objectReferenceValue = topmost;
        so.FindProperty("lockButton").objectReferenceValue = lockButton;
        so.FindProperty("lockLabel").objectReferenceValue = Make<Text>("LockLabel");
        so.FindProperty("topmostButton").objectReferenceValue = topmostButton;
        so.FindProperty("topmostLabel").objectReferenceValue = Make<Text>("TopmostLabel");
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(hud);
    }

    [Test]
    public void 스테이지와_웨이브와_남은_시간을_보여준다()
    {
        Setup(Stage(1, Easy(), Easy(), Easy()));

        rig.Stage.StartStage(0);
        rig.Battle.Tick(0.5f);
        hud.Refresh();

        Assert.AreEqual("스테이지 1", hud.StageMessage);
        Assert.AreEqual("웨이브 1/3", hud.WaveMessage);
        Assert.AreEqual($"{Mathf.CeilToInt(rig.Stage.RemainingTime)}초", hud.TimerMessage);
    }

    [Test]
    public void 다음_웨이브로_넘어가면_웨이브_문구가_바뀐다()
    {
        Setup(Stage(1, Easy(), Easy(), Easy()));
        rig.Stage.StartStage(0);

        rig.RunUntil(() => rig.Stage.WaveNumber == 2);

        Assert.AreEqual("웨이브 2/3", hud.WaveMessage);
    }

    [Test]
    public void 처음에는_이전_다음_버튼이_모두_꺼져_있고_판을_클리어하면_다음_스테이지로_넘어가_이전이_켜진다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        rig.Stage.StartStage(0);
        Assert.IsFalse(previousButton.interactable);
        Assert.IsFalse(nextButton.interactable);

        rig.RunUntil(() => rig.Stage.HighestClearedIndex == 0);

        Assert.AreEqual("스테이지 2", hud.StageMessage);
        Assert.IsTrue(previousButton.interactable);
        Assert.IsFalse(nextButton.interactable);
    }

    [Test]
    public void 다음_버튼을_누르면_다음_스테이지로_간다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        rig.Stage.StartStage(0);
        rig.RunUntil(() => rig.Stage.HighestClearedIndex == 0);
        rig.Stage.GoPrevious();
        Assert.IsTrue(nextButton.interactable);

        nextButton.onClick.Invoke();

        Assert.AreEqual(1, rig.Stage.StageIndex);
        Assert.AreEqual("스테이지 2", hud.StageMessage);
        Assert.IsTrue(previousButton.interactable);
    }

    [Test]
    public void 판에_실패하면_실패_패널_없이_첫_웨이브와_남은_시간을_다시_보여준다()
    {
        Setup(Stage(1, Easy(), Tough()));
        int failures = 0;
        rig.Battle.OnWaveFailed += _ => failures++;
        rig.Stage.StartStage(0);
        rig.RunUntil(() => rig.Stage.WaveNumber == 2);

        rig.RunUntil(() => failures == 1, dt: 0.5f);

        Assert.AreEqual("웨이브 1/2", hud.WaveMessage);
        Assert.AreEqual($"{Mathf.CeilToInt(rig.Battle.TimeLimit)}초", hud.TimerMessage);
    }

    [Test]
    public void 비활성화하면_버튼_입력과_진행_이벤트를_더_받지_않는다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        rig.Stage.StartStage(1);
        TestLifecycle.Disable(hud);

        previousButton.onClick.Invoke();
        rig.Stage.GoPrevious();

        Assert.AreEqual(0, rig.Stage.StageIndex);
        Assert.AreEqual("스테이지 2", hud.StageMessage);
    }

    [Test]
    public void 고정_버튼을_누르면_스테이지_고정이_토글되고_라벨_색이_켜짐_꺼짐을_따른다()
    {
        Setup(Stage(1, Easy()));
        Color off = hud.LockLabelColor;

        lockButton.onClick.Invoke();

        Assert.IsTrue(rig.Stage.IsStageLocked);
        Assert.AreNotEqual(off, hud.LockLabelColor);
        Color on = hud.LockLabelColor;

        lockButton.onClick.Invoke();

        Assert.IsFalse(rig.Stage.IsStageLocked);
        Assert.AreEqual(off, hud.LockLabelColor);
        Assert.AreNotEqual(on, hud.LockLabelColor);
    }

    [Test]
    public void 항상_위_버튼을_누르면_토글되고_라벨_색이_따라간다()
    {
        Setup(Stage(1, Easy()));
        bool before = topmost.IsTopmost;
        Color beforeColor = hud.TopmostLabelColor;

        topmostButton.onClick.Invoke();

        Assert.AreEqual(!before, topmost.IsTopmost);
        Assert.AreNotEqual(beforeColor, hud.TopmostLabelColor);

        topmostButton.onClick.Invoke();

        Assert.AreEqual(before, topmost.IsTopmost);
        Assert.AreEqual(beforeColor, hud.TopmostLabelColor);
    }

    [Test]
    public void 항상_위_참조가_없어도_예외_없이_동작한다()
    {
        Assert.DoesNotThrow(() =>
        {
            Setup(false, Stage(1, Easy()));
            topmostButton.onClick.Invoke();
            hud.Refresh();
            TestLifecycle.Disable(hud);
        });
    }
}
