using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F09 BattleWindowUI·InventoryWindowUI 검증. 일시정지 문구, 버튼이 WindowSystem에 요청을 전달하는지, 구독·리스너의 대칭 등록·해제를 확인한다.
public class WindowUITests
{
    private readonly List<GameObject> created = new();
    private WindowSystem window;
    private float originalTimeScale;

    [SetUp]
    public void SetUp()
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 1f;

        GameObject windowObject = new("WindowForUiTest");
        created.Add(windowObject);
        window = windowObject.AddComponent<WindowSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = originalTimeScale;
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private Button MakeButton(string name)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Image), typeof(Button));
        created.Add(go);
        return go.GetComponent<Button>();
    }

    private BattleWindowUI MakeBattleUI(out Text pausedText, out Button button)
    {
        GameObject textObject = new("Paused", typeof(RectTransform), typeof(Text));
        created.Add(textObject);
        pausedText = textObject.GetComponent<Text>();
        button = MakeButton("InventoryButton");

        GameObject uiObject = new("BattleWindowForTest");
        created.Add(uiObject);
        BattleWindowUI ui = uiObject.AddComponent<BattleWindowUI>();
        SerializedObject so = new(ui);
        so.FindProperty("windowSystem").objectReferenceValue = window;
        so.FindProperty("inventoryButton").objectReferenceValue = button;
        so.FindProperty("pausedText").objectReferenceValue = pausedText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    //전투 창
    [Test]
    public void 켜지면_현재_상태에_맞춰_일시정지_문구를_맞춘다()
    {
        BattleWindowUI ui = MakeBattleUI(out Text pausedText, out _);
        pausedText.gameObject.SetActive(true);

        TestLifecycle.Enable(ui);

        Assert.IsFalse(ui.IsPausedTextVisible);
    }

    [Test]
    public void 창이_열리면_일시정지됨이_표시되고_닫히면_숨겨진다()
    {
        BattleWindowUI ui = MakeBattleUI(out _, out _);
        TestLifecycle.Enable(ui);

        window.OpenInventory();
        Assert.IsTrue(ui.IsPausedTextVisible);

        window.CloseInventory();
        Assert.IsFalse(ui.IsPausedTextVisible);
    }

    [Test]
    public void 인벤토리_버튼_클릭이_창을_토글한다()
    {
        BattleWindowUI ui = MakeBattleUI(out _, out Button button);
        TestLifecycle.Enable(ui);

        button.onClick.Invoke();
        Assert.IsTrue(window.IsInventoryOpen);

        button.onClick.Invoke();
        Assert.IsFalse(window.IsInventoryOpen);
    }

    [Test]
    public void 비활성화하면_버튼과_이벤트_구독이_해제된다()
    {
        BattleWindowUI ui = MakeBattleUI(out _, out Button button);
        TestLifecycle.Enable(ui);
        TestLifecycle.Disable(ui);

        button.onClick.Invoke();
        Assert.IsFalse(window.IsInventoryOpen);

        window.OpenInventory();
        Assert.IsFalse(ui.IsPausedTextVisible);
    }

    //인벤토리 창
    [Test]
    public void SetVisible은_활성_상태를_바꾼다()
    {
        GameObject go = new("InventoryWindowForTest");
        created.Add(go);
        InventoryWindowUI ui = go.AddComponent<InventoryWindowUI>();

        ui.SetVisible(false);
        Assert.IsFalse(ui.IsVisible);

        ui.SetVisible(true);
        Assert.IsTrue(ui.IsVisible);
    }

    [Test]
    public void 부대_버튼_클릭이_부대_패널을_토글한다()
    {
        Button squadButton = MakeButton("SquadButton");
        GameObject go = new("InventoryWindowButtonTest");
        created.Add(go);
        InventoryWindowUI ui = go.AddComponent<InventoryWindowUI>();
        SerializedObject so = new(ui);
        so.FindProperty("windowSystem").objectReferenceValue = window;
        so.FindProperty("squadButton").objectReferenceValue = squadButton;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(ui);

        window.OpenInventory();
        squadButton.onClick.Invoke();
        Assert.IsFalse(window.SquadOpen);

        squadButton.onClick.Invoke();
        Assert.IsTrue(window.SquadOpen);
    }
}
