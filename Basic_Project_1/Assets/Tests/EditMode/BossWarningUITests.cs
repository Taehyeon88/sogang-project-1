using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F24 BossWarningUI 검증. 경고가 오면 패널이 켜지고 BossWarningLead초 동안 알파가 두 번 깜빡인 뒤 꺼지는지, 전투(ENGAGE)가 시작되면 바로 꺼지는지, 대기 중이 아닐 땐 Tick이 아무 일도 안 하는지 확인한다.
public class BossWarningUITests
{
    private const float delta = 0.02f;

    private readonly List<GameObject> created = new();
    private TestStage rig;
    private BossWarningUI ui;
    private GameObject panel;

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

    private static WaveSpec Boss()
    {
        return new WaveSpec(TestSoFactory.EnemyData("보스", EnemyTierType.BOSS), 1, 20f, 8f);
    }

    private T Make<T>(string name, Transform parent = null) where T : Component
    {
        GameObject go = new(name, typeof(RectTransform), typeof(T));
        created.Add(go);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.GetComponent<T>();
    }

    private void Setup(params WaveSpec[] waves)
    {
        rig = TestStage.Make(created, TestSoFactory.Stage(1, 10, 5, null, null, waves));
        panel = new GameObject("Panel", typeof(RectTransform));
        created.Add(panel);

        GameObject uiObject = new("BossWarningUITest", typeof(RectTransform));
        created.Add(uiObject);
        ui = uiObject.AddComponent<BossWarningUI>();
        SerializedObject so = new(ui);
        so.FindProperty("stage").objectReferenceValue = rig.Stage;
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("edgeGlow").objectReferenceValue = Make<Image>("Edge", panel.transform);
        so.FindProperty("label").objectReferenceValue = Make<Text>("Label", panel.transform);
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(ui);
    }

    //클리어 뒤 간격(WaveDelay 5초)이 남은 NEXT까지 진행한다
    private void ReachGap()
    {
        SerializedObject so = new(DataSystem.Instance.Balance);
        so.FindProperty("<WaveDelay>k__BackingField").floatValue = 5f;
        so.FindProperty("<DropShowDuration>k__BackingField").floatValue = 3f;
        so.ApplyModifiedPropertiesWithoutUndo();
        rig.Stage.StartStage(0);
        Assert.IsTrue(rig.RunUntil(() => rig.Stage.State == WaveStateType.NEXT));
    }

    private static float Lead => DataSystem.Instance.Balance.BossWarningLead;

    [Test]
    public void 켜질_때는_패널이_숨겨져_있다()
    {
        Setup(Easy(), Boss());

        Assert.IsFalse(panel.activeSelf);
        Assert.IsFalse(ui.IsShowing);
    }

    [Test]
    public void 경고가_오면_패널이_켜지고_알파는_시간에_따라_두_번_깜빡인다()
    {
        Setup(Easy(), Boss());
        ReachGap();
        rig.Stage.Tick(3.5f);

        Assert.IsTrue(panel.activeSelf);
        Assert.IsTrue(ui.IsShowing);

        ui.Tick(Lead * 0.25f);
        Assert.AreEqual(1f, ui.EdgeAlpha, delta);
        Assert.AreEqual(1f, ui.LabelAlpha, delta);
        ui.Tick(Lead * 0.25f);
        Assert.AreEqual(0f, ui.EdgeAlpha, delta);
        ui.Tick(Lead * 0.25f);
        Assert.AreEqual(1f, ui.EdgeAlpha, delta);
        Assert.AreEqual(1f, ui.LabelAlpha, delta);
    }

    [Test]
    public void 연출_시간이_끝나면_패널이_숨겨진다()
    {
        Setup(Easy(), Boss());
        ReachGap();
        rig.Stage.Tick(3.5f);

        ui.Tick(Lead + 0.01f);

        Assert.IsFalse(panel.activeSelf);
        Assert.IsFalse(ui.IsShowing);
    }

    [Test]
    public void 전투가_시작되면_연출_도중에도_바로_숨겨진다()
    {
        Setup(Easy(), Boss());
        ReachGap();
        rig.Stage.Tick(3.5f);
        Assert.IsTrue(panel.activeSelf);

        rig.Stage.StartStage(0);

        Assert.IsFalse(panel.activeSelf);
        Assert.IsFalse(ui.IsShowing);
    }

    [Test]
    public void 경고가_없으면_Tick은_알파를_바꾸지_않는다()
    {
        Setup(Easy(), Boss());

        ui.Tick(1f);

        Assert.IsFalse(panel.activeSelf);
        Assert.AreEqual(1f, ui.EdgeAlpha, delta);
    }

    [Test]
    public void 구독은_OnDisable에서_해제된다()
    {
        Setup(Easy(), Boss());
        ReachGap();
        TestLifecycle.Disable(ui);

        rig.Stage.Tick(3.5f);

        Assert.IsFalse(panel.activeSelf);
    }
}
