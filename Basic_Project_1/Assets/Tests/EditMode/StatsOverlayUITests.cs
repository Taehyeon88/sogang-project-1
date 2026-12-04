using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F13 StatsOverlayUI 검증. 머리말·대기 문구, 진행 중 줄, 최신이 위인 기록 줄, 토글에 따른 표시·숨김, 구독 해제를 확인한다.
public class StatsOverlayUITests
{
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private BattleSystem battle;
    private StatsSystem stats;
    private StatsOverlayUI ui;
    private GameObject panel;

    [SetUp]
    public void SetUp()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();

        GameObject inventoryObject = new("InventoryForOverlay");
        created.Add(inventoryObject);
        InventorySystem inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = balance;
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject squadObject = new("SquadForOverlay");
        created.Add(squadObject);
        SquadSystem squad = squadObject.AddComponent<SquadSystem>();
        UnitCreator creator = TestCreators.Unit(created);
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = creator;
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        squad.Apply(inventory.Current);

        EnemyDataSO enemy = TestSoFactory.EnemyData(maxHP: 20f, defense: 8f);
        WaveDataSO wave = TestSoFactory.WaveData(1.2f, enemy, enemy, enemy);

        GameObject battleObject = new("BattleForOverlay");
        created.Add(battleObject);
        battle = battleObject.AddComponent<BattleSystem>();
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("squad").objectReferenceValue = squad;
        battleSo.FindProperty("balance").objectReferenceValue = balance;
        battleSo.FindProperty("wave").objectReferenceValue = wave;
        battleSo.FindProperty("unitCreator").objectReferenceValue = creator;
        battleSo.FindProperty("damageTextCreator").objectReferenceValue = TestCreators.DamageText(created);
        battleSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject statsObject = new("StatsForOverlay");
        created.Add(statsObject);
        stats = statsObject.AddComponent<StatsSystem>();
        SerializedObject statsSo = new(stats);
        statsSo.FindProperty("battle").objectReferenceValue = battle;
        statsSo.FindProperty("inventory").objectReferenceValue = inventory;
        statsSo.FindProperty("balance").objectReferenceValue = balance;
        statsSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(stats);

        panel = new GameObject("OverlayPanel");
        created.Add(panel);
        GameObject textObject = new("OverlayBody", typeof(RectTransform), typeof(Text));
        created.Add(textObject);

        GameObject uiObject = new("StatsOverlayUITest", typeof(RectTransform));
        created.Add(uiObject);
        ui = uiObject.AddComponent<StatsOverlayUI>();
        SerializedObject uiSo = new(ui);
        uiSo.FindProperty("stats").objectReferenceValue = stats;
        uiSo.FindProperty("battle").objectReferenceValue = battle;
        uiSo.FindProperty("panel").objectReferenceValue = panel;
        uiSo.FindProperty("bodyText").objectReferenceValue = textObject.GetComponent<Text>();
        uiSo.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(ui);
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

    private void RunUntilRecords(int target)
    {
        for (int i = 0; i < 50000 && stats.Records.Count < target; i++) battle.Tick(0.1f);
    }

    [Test]
    public void 웨이브가_시작되기_전에는_머리말과_대기_문구가_나온다()
    {
        Assert.AreEqual(WaveStatsFormatter.Header + "\n" + WaveStatsFormatter.FormatWaiting(), ui.BodyText);
    }

    [Test]
    public void 웨이브_진행_중에는_경과_시간과_누적_피해량이_나온다()
    {
        battle.StartWave();
        for (int i = 0; i < 5; i++) battle.Tick(0.1f);

        ui.Refresh();

        StringAssert.Contains("진행 중 #1", ui.BodyText);
        StringAssert.Contains("초 · 피해", ui.BodyText);
    }

    [Test]
    public void 웨이브가_끝나면_기록_줄이_생기고_웨이브_사이에는_대기_문구가_나온다()
    {
        battle.StartWave();

        RunUntilRecords(1);
        string[] lines = ui.BodyText.Split('\n');

        Assert.AreEqual(3, lines.Length);
        Assert.AreEqual(WaveStatsFormatter.FormatWaiting(), lines[1]);
        StringAssert.StartsWith("#1 ", lines[2]);
    }

    [Test]
    public void 기록은_최신이_위에_나온다()
    {
        battle.StartWave();

        RunUntilRecords(2);
        string[] lines = ui.BodyText.Split('\n');

        StringAssert.StartsWith("#2 ", lines[2]);
        StringAssert.StartsWith("#1 ", lines[3]);
    }

    [Test]
    public void 토글하면_내용이_숨겨지고_다시_토글하면_보인다()
    {
        Assert.IsTrue(ui.IsContentVisible);

        stats.ToggleOverlay();
        Assert.IsFalse(ui.IsContentVisible);

        stats.ToggleOverlay();
        Assert.IsTrue(ui.IsContentVisible);
    }

    [Test]
    public void 비활성화하면_구독이_해제되어_토글과_기록에_반응하지_않는다()
    {
        TestLifecycle.Disable(ui);

        stats.ToggleOverlay();
        battle.StartWave();
        RunUntilRecords(1);

        Assert.IsTrue(ui.IsContentVisible);
        Assert.AreEqual(WaveStatsFormatter.Header + "\n" + WaveStatsFormatter.FormatWaiting(), ui.BodyText);
    }
}
