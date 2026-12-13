using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F16 StageSystem 검증. 스테이지 시작, 웨이브 클리어 보상(골드·경험치·드랍 회수 대기), 다음 웨이브·판 클리어 후 같은 스테이지 반복, 다음 스테이지 잠금, 제한 시간 실패 시 FAILED 상태로 FailRestartDelay 대기 뒤 같은 스테이지 재시작, 판 클리어·실패 이벤트, 진행 이벤트를 확인한다.
public class StageSystemTests
{
    private const float delta = 0.001f;
    private const float waveDelay = 1f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private BattleSystem battle;
    private LootSystem loot;
    private GoldSystem gold;
    private StageSystem stage;
    private int progressEvents;
    private TestStage runner;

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

    //체력 20 · 방어력 8 허수아비 count마리(사거리 긴 활 1자루로 금방 부순다)
    private static WaveSpec Easy(int count = 1)
    {
        return new WaveSpec(TestSoFactory.EnemyData(), count, 20f, 8f);
    }

    //제한 시간 안에 절대 못 부수는 웨이브
    private static WaveSpec Tough()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 100000f, 8f);
    }

    private static DropTableSO Table(float chance)
    {
        WeaponItemSO drop = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "드랍무기");
        return TestSoFactory.DropTable(chance, 1, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f }, drop);
    }

    private static StageSO Stage(int number, params WaveSpec[] waves)
    {
        return TestSoFactory.Stage(number, number * 10, 5, Table(0f), null, waves);
    }

    private void Setup(params StageSO[] stages)
    {
        progressEvents = 0;
        TestStage rig = TestStage.Make(created, stages);
        inventory = rig.Inventory;
        battle = rig.Battle;
        loot = rig.Loot;
        gold = rig.Gold;
        stage = rig.Stage;
        runner = rig;
        stage.OnProgressChanged += () => progressEvents++;
    }

    private bool RunUntil(System.Func<bool> condition, float dt = 0.1f)
    {
        return runner.RunUntil(condition, dt);
    }

    //시작
    [Test]
    public void 스테이지를_시작하면_첫_웨이브가_전투에_들어간다()
    {
        Setup(Stage(1, Easy(3), Easy(1)));

        stage.StartStage(0);

        Assert.AreEqual(0, stage.StageIndex);
        Assert.AreEqual(1, stage.CurrentStage.Number);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(2, stage.WaveCount);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(3, battle.Enemies.Count);
        Assert.AreEqual(1, progressEvents);
    }

    [Test]
    public void 전투_중_남은_시간은_제한_시간에서_경과_시간을_뺀_값이다()
    {
        Setup(Stage(1, Easy(), Easy()));
        stage.StartStage(0);

        battle.Tick(0.5f);

        Assert.AreEqual(battle.TimeLimit - battle.WaveElapsed, stage.RemainingTime, delta);
    }

    //WaveDelay·표시·회수 시간을 정한다(Setup 뒤에 호출). 클리어부터 다음 웨이브까지의 간격 = waveDelay
    private static void SetTimes(float waveDelay, float showDuration, float collectDuration)
    {
        SerializedObject so = new(DataSystem.Instance.Balance);
        so.FindProperty("<WaveDelay>k__BackingField").floatValue = waveDelay;
        so.FindProperty("<DropShowDuration>k__BackingField").floatValue = showDuration;
        so.FindProperty("<CollectDuration>k__BackingField").floatValue = collectDuration;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    //웨이브 클리어
    [Test]
    public void 웨이브를_클리어하면_골드를_받고_대기_후_다음_웨이브가_시작된다()
    {
        Setup(Stage(1, Easy(), Easy(2)));
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.NEXT));
        Assert.AreEqual(10, gold.Gold);
        Assert.AreEqual(1, stage.WaveNumber);

        stage.Tick(waveDelay + 0.01f);

        Assert.AreEqual(2, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(2, battle.Enemies.Count);
    }

    [Test]
    public void 웨이브를_클리어하면_부대원이_있는_무기가_스테이지_경험치를_받는다()
    {
        Setup(Stage(1, Easy(), Easy()));
        GenerationSO generation = TestSoFactory.Generation(1, 1, 10, 100f, 0f, 0f, 10, 13);
        inventory.Acquire(new List<ItemSpec> { new(TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(attackRange: 50f)), generation) });
        ItemInstance grown = null;
        foreach (PlacedItem item in inventory.Current.Grid.Items)
        {
            if (item.Item.Generation == generation) grown = item.Item;
        }
        stage.StartStage(0);

        RunUntil(() => stage.State == WaveStateType.NEXT);

        Assert.IsNotNull(grown);
        Assert.AreEqual(5, grown.Exp);
    }

    [Test]
    public void 드랍을_회수하는_동안은_다음_웨이브로_넘어가지_않는다()
    {
        StageSO dropping = TestSoFactory.Stage(1, 10, 5, Table(1f), null, Easy(), Easy());
        Setup(dropping);
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.COLLECT));
        stage.Tick(100f);
        Assert.AreEqual(WaveStateType.COLLECT, stage.State);
        Assert.AreEqual(1, loot.PendingCount);

        loot.Tick(DataSystem.Instance.Balance.DropShowDuration + 0.01f);
        Assert.AreEqual(WaveStateType.COLLECT, stage.State);
        loot.Tick(DataSystem.Instance.Balance.CollectDuration + 0.01f);

        Assert.AreEqual(WaveStateType.NEXT, stage.State);
    }

    [Test]
    public void 드랍이_없어도_다음_웨이브는_클리어로부터_WaveDelay가_지나야_시작된다()
    {
        Setup(Stage(1, Easy(), Easy()));
        SetTimes(5f, 3f, 0.5f);
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.NEXT));
        stage.Tick(4.5f);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.NEXT, stage.State);

        stage.Tick(0.6f);

        Assert.AreEqual(2, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    [Test]
    public void 드랍이_있으면_표시와_회수_시간을_포함해_클리어로부터_WaveDelay가_지나야_다음_웨이브가_시작된다()
    {
        StageSO dropping = TestSoFactory.Stage(1, 10, 5, Table(1f), null, Easy(), Easy());
        Setup(dropping);
        SetTimes(5f, 3f, 0.5f);
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.COLLECT));

        loot.Tick(3f);
        loot.Tick(0.5f);
        Assert.AreEqual(WaveStateType.NEXT, stage.State);
        stage.Tick(4f);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.NEXT, stage.State);

        stage.Tick(1f);

        Assert.AreEqual(2, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    [Test]
    public void 표시와_회수가_WaveDelay보다_길면_회수가_끝나는_즉시_다음_웨이브가_시작된다()
    {
        StageSO dropping = TestSoFactory.Stage(1, 10, 5, Table(1f), null, Easy(), Easy());
        Setup(dropping);
        SetTimes(1f, 3f, 0.5f);
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.COLLECT));

        stage.Tick(10f);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.COLLECT, stage.State);
        loot.Tick(3.01f);
        loot.Tick(0.51f);
        Assert.AreEqual(WaveStateType.NEXT, stage.State);
        Assert.AreEqual(1, stage.WaveNumber);

        stage.Tick(0f);

        Assert.AreEqual(2, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    [Test]
    public void 마지막_웨이브까지_클리어하면_판_클리어로_다음_스테이지가_자동으로_시작된다()
    {
        Setup(Stage(1, Easy(), Easy()), Stage(2, Easy(2), Easy()));
        stage.StartStage(0);
        Assert.IsFalse(stage.CanGoNext);

        RunUntil(() => stage.WaveNumber == 2);
        RunUntil(() => stage.State == WaveStateType.NEXT);
        Assert.AreEqual(0, stage.StageIndex);
        stage.Tick(waveDelay + 0.01f);

        Assert.AreEqual(1, stage.StageIndex);
        Assert.AreEqual(2, stage.CurrentStage.Number);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(2, battle.Enemies.Count);
        Assert.AreEqual(0, stage.HighestClearedIndex);
        Assert.AreEqual(20, gold.Gold);
    }

    [Test]
    public void 마지막_스테이지를_클리어하면_그_스테이지를_처음부터_다시_돈다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy(), Easy()));
        stage.StartStage(1);

        RunUntil(() => stage.WaveNumber == 2);
        RunUntil(() => stage.State == WaveStateType.NEXT);
        stage.Tick(waveDelay + 0.01f);

        Assert.AreEqual(1, stage.StageIndex);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(1, stage.HighestClearedIndex);
    }

    //스테이지 고정
    [Test]
    public void 스테이지_고정이_켜져_있으면_판을_클리어해도_같은_스테이지를_처음부터_다시_돌고_최고_기록은_갱신된다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        stage.StartStage(0);
        stage.SetStageLocked(true);

        RunUntil(() => stage.State == WaveStateType.NEXT);
        stage.Tick(waveDelay + 0.01f);

        Assert.AreEqual(0, stage.StageIndex);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(0, stage.HighestClearedIndex);
        Assert.IsTrue(stage.CanGoNext);
    }

    [Test]
    public void 스테이지_고정이_꺼져_있으면_기존처럼_다음_스테이지로_넘어간다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        stage.StartStage(0);
        Assert.IsFalse(stage.IsStageLocked);

        RunUntil(() => stage.State == WaveStateType.NEXT);
        stage.Tick(waveDelay + 0.01f);

        Assert.AreEqual(1, stage.StageIndex);
    }

    [Test]
    public void 스테이지_고정을_바꾸면_진행_이벤트가_한_번_울리고_같은_값이면_울리지_않는다()
    {
        Setup(Stage(1, Easy()));
        stage.StartStage(0);
        progressEvents = 0;

        stage.SetStageLocked(true);
        Assert.IsTrue(stage.IsStageLocked);
        Assert.AreEqual(1, progressEvents);

        stage.SetStageLocked(true);
        Assert.AreEqual(1, progressEvents);

        stage.ToggleStageLock();
        Assert.IsFalse(stage.IsStageLocked);
        Assert.AreEqual(2, progressEvents);
    }

    [Test]
    public void 스테이지_고정은_다음_이전_스테이지_이동_후에도_유지된다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        stage.StartStage(0);
        RunUntil(() => stage.HighestClearedIndex == 0);
        stage.SetStageLocked(true);

        stage.GoNext();
        Assert.AreEqual(1, stage.StageIndex);
        Assert.IsTrue(stage.IsStageLocked);

        stage.GoPrevious();
        Assert.AreEqual(0, stage.StageIndex);
        Assert.IsTrue(stage.IsStageLocked);
    }

    //스테이지 이동
    [Test]
    public void 클리어하지_않은_스테이지에서는_다음_스테이지로_갈_수_없다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        stage.StartStage(0);

        stage.GoNext();

        Assert.AreEqual(0, stage.StageIndex);
    }

    [Test]
    public void 판을_클리어한_스테이지로_돌아가면_다음_스테이지_버튼으로_갈_수_있다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy(2)));
        stage.StartStage(0);
        RunUntil(() => stage.HighestClearedIndex == 0);
        stage.GoPrevious();
        Assert.AreEqual(0, stage.StageIndex);
        Assert.IsTrue(stage.CanGoNext);

        stage.GoNext();

        Assert.AreEqual(1, stage.StageIndex);
        Assert.AreEqual(2, stage.CurrentStage.Number);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(2, battle.Enemies.Count);
        Assert.IsFalse(stage.CanGoNext);
    }

    [Test]
    public void 마지막_스테이지에서는_다음_스테이지로_갈_수_없다()
    {
        Setup(Stage(1, Easy()));
        stage.StartStage(0);
        RunUntil(() => stage.HighestClearedIndex == 0);

        Assert.IsFalse(stage.CanGoNext);
    }

    [Test]
    public void 이전_스테이지는_언제든_갈_수_있고_첫_스테이지에서는_무시된다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        stage.StartStage(1);
        Assert.IsTrue(stage.CanGoPrevious);

        stage.GoPrevious();
        Assert.AreEqual(0, stage.StageIndex);
        Assert.IsFalse(stage.CanGoPrevious);

        stage.GoPrevious();
        Assert.AreEqual(0, stage.StageIndex);
    }

    [Test]
    public void 스테이지를_옮기면_회수_중이던_드랍은_획득_없이_정리된다()
    {
        StageSO dropping = TestSoFactory.Stage(1, 10, 5, Table(1f), null, Easy(), Easy());
        Setup(dropping, Stage(2, Easy()));
        stage.StartStage(0);
        RunUntil(() => stage.State == WaveStateType.COLLECT);
        int before = inventory.Current.Grid.Items.Count;

        stage.StartStage(1);
        loot.Tick(1f);

        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(before, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    //실패
    private static void SetFailDelay(float seconds)
    {
        SerializedObject so = new(DataSystem.Instance.Balance);
        so.FindProperty("<FailRestartDelay>k__BackingField").floatValue = seconds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [Test]
    public void 제한_시간을_넘기면_대기_뒤_같은_스테이지_첫_웨이브부터_다시_시작하고_받은_골드는_남는다()
    {
        Setup(Stage(1, Easy(), Tough()));
        int failures = 0;
        battle.OnWaveFailed += _ => failures++;
        stage.StartStage(0);
        RunUntil(() => stage.WaveNumber == 2);
        Assert.AreEqual(10, gold.Gold);

        Assert.IsTrue(RunUntil(() => failures == 1, dt: 0.5f));
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.ENGAGE, dt: 0.5f));

        Assert.AreEqual(0, stage.StageIndex);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(1, battle.Enemies.Count);
        Assert.AreEqual(-1, stage.HighestClearedIndex);
        Assert.AreEqual(10, gold.Gold);
    }

    [Test]
    public void 뒤_스테이지에서_실패해도_이전으로_가지_않고_그_스테이지를_다시_돈다()
    {
        Setup(Stage(1, Easy()), Stage(2, Tough()));
        int failures = 0;
        battle.OnWaveFailed += _ => failures++;
        stage.StartStage(1);

        Assert.IsTrue(RunUntil(() => failures == 1, dt: 0.5f));
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.ENGAGE, dt: 0.5f));

        Assert.AreEqual(1, stage.StageIndex);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    [Test]
    public void 실패하면_FAILED_상태로_대기하고_FailRestartDelay가_지나기_전에는_다시_시작하지_않는다()
    {
        Setup(Stage(1, Easy(), Tough()));
        SetFailDelay(2f);
        stage.StartStage(0);
        RunUntil(() => stage.WaveNumber == 2);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.FAILED, dt: 0.1f));
        int before = progressEvents;

        stage.Tick(1.0f);

        Assert.AreEqual(WaveStateType.FAILED, stage.State);
        Assert.AreEqual(2, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.FAILED, battle.State);

        stage.Tick(1.0f);

        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(1, stage.WaveNumber);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.Greater(progressEvents, before);
    }

    [Test]
    public void 실패가_알려질_때_State는_이미_FAILED이고_진행_이벤트도_함께_온다()
    {
        Setup(Stage(1, Tough()));
        WaveStateType seen = WaveStateType.ENGAGE;
        int progressAtFail = -1;
        stage.OnStageFailed += () =>
        {
            seen = stage.State;
            progressAtFail = progressEvents;
        };
        int before = progressEvents;
        stage.StartStage(0);
        before = progressEvents;

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.FAILED, dt: 0.5f));

        Assert.AreEqual(WaveStateType.FAILED, seen);
        Assert.AreEqual(before + 1, progressAtFail);
    }

    [Test]
    public void OnStageFailed는_실패당_한_번만_알린다()
    {
        Setup(Stage(1, Tough()));
        SetFailDelay(2f);
        int failed = 0;
        stage.OnStageFailed += () => failed++;
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.FAILED, dt: 0.5f));
        stage.Tick(1f);
        stage.Tick(0.5f);

        Assert.AreEqual(1, failed);
    }

    [Test]
    public void 실패_대기_중에도_스테이지를_옮길_수_있다()
    {
        Setup(Stage(1, Easy()), Stage(2, Tough()));
        SetFailDelay(2f);
        stage.StartStage(1);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.FAILED, dt: 0.5f));

        stage.GoPrevious();

        Assert.AreEqual(0, stage.StageIndex);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
        stage.Tick(10f);
        Assert.AreEqual(0, stage.StageIndex);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    [Test]
    public void 실패_대기_중에는_웨이브_간격_타이머가_흐르지_않는다()
    {
        Setup(Stage(1, Easy(), Easy()), Stage(2, Tough()));
        SetFailDelay(2f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(1);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.FAILED, dt: 0.5f));

        stage.Tick(1f);

        Assert.AreEqual(0, warnings);
        Assert.AreEqual(1, stage.StageIndex);
        Assert.AreEqual(WaveStateType.FAILED, stage.State);
    }

    //판 클리어 알림
    [Test]
    public void OnStageCleared는_마지막_웨이브를_클리어할_때만_한_번_알린다()
    {
        Setup(Stage(1, Easy(), Easy(), Easy()));
        int cleared = 0;
        stage.OnStageCleared += () => cleared++;
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.WaveNumber == 2 && stage.State == WaveStateType.ENGAGE));
        Assert.AreEqual(0, cleared);
        Assert.IsTrue(RunUntil(() => stage.WaveNumber == 3 && stage.State == WaveStateType.ENGAGE));
        Assert.AreEqual(0, cleared);

        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.COLLECT || stage.State == WaveStateType.NEXT));

        Assert.AreEqual(1, cleared);
        Assert.AreEqual(3, stage.WaveNumber);
    }

    [Test]
    public void OnStageCleared는_클리어한_순간_알리고_다음_스테이지_시작_전이다()
    {
        Setup(Stage(1, Easy()), Stage(2, Easy()));
        int clearedStageIndex = -1;
        stage.OnStageCleared += () => clearedStageIndex = stage.StageIndex;
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => clearedStageIndex >= 0));

        Assert.AreEqual(0, clearedStageIndex);
        Assert.AreNotEqual(WaveStateType.ENGAGE, stage.State);
        Assert.AreEqual(0, stage.StageIndex);
    }

    //예외
    [Test]
    public void 없는_스테이지는_시작하지_않고_오류를_남긴다()
    {
        Setup(Stage(1, Easy()));

        UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("스테이지를 시작할 수 없음"));
        stage.StartStage(3);

        Assert.AreEqual(0, battle.WaveIndex);
    }

    [Test]
    public void 비활성화하면_웨이브가_클리어돼도_보상을_주지_않는다()
    {
        Setup(Stage(1, Easy(), Easy()));
        stage.StartStage(0);
        TestLifecycle.Disable(stage);

        for (int i = 0; i < 200; i++) battle.Tick(0.1f);

        Assert.AreEqual(0, gold.Gold);
        Assert.AreEqual(WaveStateType.ENGAGE, stage.State);
    }

    //보스 경고(F24)
    private static WaveSpec Boss()
    {
        return new WaveSpec(TestSoFactory.EnemyData("보스", EnemyTierType.BOSS), 1, 20f, 8f);
    }

    [Test]
    public void 다음_웨이브가_보스면_간격의_마지막_BossWarningLead초에_경고가_한_번만_울린다()
    {
        Setup(Stage(1, Easy(), Boss()));
        SetTimes(5f, 3f, 0.5f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.NEXT));

        stage.Tick(2.5f);
        Assert.AreEqual(0, warnings);
        stage.Tick(0.6f);
        Assert.AreEqual(1, warnings);
        stage.Tick(0.5f);
        Assert.AreEqual(1, warnings);
    }

    [Test]
    public void 경고는_회수_중_COLLECT에서도_간격이_기준에_닿으면_울린다()
    {
        StageSO dropping = TestSoFactory.Stage(1, 10, 5, Table(1f), null, Easy(), Boss());
        Setup(dropping);
        SetTimes(5f, 3f, 0.5f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.COLLECT));

        stage.Tick(3.5f);

        Assert.AreEqual(WaveStateType.COLLECT, stage.State);
        Assert.AreEqual(1, warnings);
    }

    [Test]
    public void 다음_웨이브가_보스가_아니면_경고가_울리지_않는다()
    {
        Setup(Stage(1, Boss(), Easy()));
        SetTimes(5f, 3f, 0.5f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.NEXT));

        stage.Tick(4.9f);

        Assert.AreEqual(0, warnings);
    }

    [Test]
    public void 스테이지의_마지막_웨이브_뒤에는_경고가_울리지_않는다()
    {
        Setup(Stage(1, Easy(), Easy()), Stage(2, Boss(), Easy()));
        SetTimes(5f, 3f, 0.5f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);
        Assert.IsTrue(RunUntil(() => stage.WaveNumber == 2));
        Assert.IsTrue(RunUntil(() => stage.State == WaveStateType.NEXT));

        stage.Tick(4.9f);

        Assert.AreEqual(0, warnings);
    }

    [Test]
    public void WaveDelay가_BossWarningLead_이하이면_클리어_즉시_경고가_울린다()
    {
        Setup(Stage(1, Easy(), Boss()));
        SetTimes(1.5f, 0f, 0f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.State != WaveStateType.ENGAGE));

        Assert.AreEqual(1, warnings);
    }

    [Test]
    public void 경고_플래그는_웨이브를_클리어할_때마다_초기화된다()
    {
        Setup(Stage(1, Easy(), Boss(), Easy(), Boss()));
        SetTimes(1.5f, 0f, 0f);
        int warnings = 0;
        stage.OnBossWarning += () => warnings++;
        stage.StartStage(0);

        Assert.IsTrue(RunUntil(() => stage.WaveNumber == 4));

        Assert.AreEqual(2, warnings);
    }
}
