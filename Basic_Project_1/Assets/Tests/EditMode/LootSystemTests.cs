using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F11 LootSystem·BattleSystem COLLECT 검증. 처치 시 드랍 아이콘, 웨이브 보장 드랍, 회수 연출 후 Acquire·상태 전이, 천장·직전 아이템 유지, 새 웨이브 정리, 구독 해제를 확인한다.
public class LootSystemTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private SquadSystem squad;
    private BattleSystem battle;
    private LootSystem loot;
    private int finishedCount;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    //항상 무기(일반)만 나오는 드랍 테이블
    private static DropTableSO Table(float chance)
    {
        WeaponItemSO drop = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "드랍무기");
        return TestSoFactory.DropTable(chance, 1, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f, 0f }, drop);
    }

    //사거리가 길어 바로 공격하는 활(인원 3: 유물 표식 2개)로 체력 20 · 방어력 8 적을 3마리 상대한다
    private void Setup(DropTableSO table, bool attachLoot = true)
    {
        finishedCount = 0;
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();

        GameObject inventoryObject = new("InventoryForLoot");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = balance;
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0],
            (bow, new Vector2Int(3, 3), 0), (relic, new Vector2Int(2, 3), 0));
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject squadObject = new("SquadForLoot");
        created.Add(squadObject);
        squad = squadObject.AddComponent<SquadSystem>();
        UnitCreator unitCreator = TestCreators.Unit(created);
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = unitCreator;
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        inventory.OnLayoutChanged += squad.Apply; //EditMode에서는 OnEnable이 호출되지 않으므로 직접 구독
        squad.Apply(inventory.Current);

        EnemyDataSO enemy = TestSoFactory.EnemyData(maxHP: 20f, defense: 8f, dropTable: table);
        WaveDataSO wave = TestSoFactory.WaveData(1.2f, enemy, enemy, enemy);

        GameObject battleObject = new("BattleForLoot");
        created.Add(battleObject);
        battle = battleObject.AddComponent<BattleSystem>();
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("squad").objectReferenceValue = squad;
        battleSo.FindProperty("balance").objectReferenceValue = balance;
        battleSo.FindProperty("wave").objectReferenceValue = wave;
        battleSo.FindProperty("unitCreator").objectReferenceValue = unitCreator;
        battleSo.FindProperty("damageTextCreator").objectReferenceValue = TestCreators.DamageText(created);
        battleSo.ApplyModifiedPropertiesWithoutUndo();

        if (!attachLoot) return;

        GameObject lootObject = new("LootForTest");
        created.Add(lootObject);
        loot = lootObject.AddComponent<LootSystem>();
        SerializedObject lootSo = new(loot);
        lootSo.FindProperty("battle").objectReferenceValue = battle;
        lootSo.FindProperty("inventory").objectReferenceValue = inventory;
        lootSo.FindProperty("squad").objectReferenceValue = squad;
        lootSo.FindProperty("balance").objectReferenceValue = balance;
        lootSo.FindProperty("dropCreator").objectReferenceValue = TestCreators.Drop(created);
        lootSo.ApplyModifiedPropertiesWithoutUndo();
        loot.SetRandom(() => 0f);

        battleSo.FindProperty("loot").objectReferenceValue = loot;
        battleSo.ApplyModifiedPropertiesWithoutUndo();

        TestLifecycle.Enable(loot);
        TestLifecycle.Enable(battle);
        loot.OnCollectFinished += () => finishedCount++;
    }

    //전투만 진행한다(회수 연출은 진행하지 않음)
    private bool BattleUntil(System.Func<bool> condition, float dt = 0.1f, int maxTicks = 2000)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            if (condition()) return true;
            battle.Tick(dt);
        }
        return condition();
    }

    [Test]
    public void 적이_쓰러지면_드랍_아이콘이_생기고_보관된다()
    {
        Setup(Table(1f));
        battle.StartWave();

        bool dropped = BattleUntil(() => loot.PendingCount >= 1);

        Assert.IsTrue(dropped);
        Assert.AreEqual(loot.PendingCount, loot.DropViews.Count);
        Assert.IsNotNull(loot.DropViews[0].Item);
    }

    [Test]
    public void 웨이브를_클리어하면_COLLECT에서_기다리다가_회수가_끝나면_획득하고_NEXT로_간다()
    {
        Setup(Table(1f));
        battle.StartWave();
        int before = inventory.Current.Grid.Items.Count;

        Assert.IsTrue(BattleUntil(() => battle.State == WaveStateType.COLLECT));
        Assert.IsTrue(loot.IsCollecting);
        Assert.AreEqual(3, loot.PendingCount);

        battle.Tick(5f);
        Assert.AreEqual(WaveStateType.COLLECT, battle.State);
        Assert.AreEqual(before, inventory.Current.Grid.Items.Count);

        loot.Tick(0.3f);
        Assert.IsTrue(loot.IsCollecting);
        loot.Tick(0.3f);

        Assert.IsFalse(loot.IsCollecting);
        Assert.AreEqual(1, finishedCount);
        Assert.AreEqual(WaveStateType.NEXT, battle.State);
        Assert.AreEqual(before + 3, inventory.Current.Grid.Items.Count);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.DropViews.Count);

        battle.Tick(1.1f);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(2, battle.WaveIndex);
    }

    [Test]
    public void 드랍이_하나도_없는_웨이브는_마지막_적이_하나를_확정_드랍한다()
    {
        Setup(Table(0f));
        loot.SetRandom(() => 0.99f);
        battle.StartWave();

        Assert.IsTrue(BattleUntil(() => battle.State == WaveStateType.COLLECT));

        Assert.AreEqual(1, loot.PendingCount);
    }

    [Test]
    public void 마지막_적도_굴림이_2개인_테이블이면_2개를_드랍한다()
    {
        WeaponItemSO drop = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "보스드랍");
        DropTableSO bossTable = TestSoFactory.DropTable(1f, 2, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f, 0f }, drop);
        Setup(bossTable);
        battle.StartWave();

        Assert.IsTrue(BattleUntil(() => battle.State == WaveStateType.COLLECT));

        //적 3마리 × 굴림 2개
        Assert.AreEqual(6, loot.PendingCount);
    }

    [Test]
    public void 이미_드랍이_있으면_웨이브_보장_드랍은_추가되지_않는다()
    {
        Setup(Table(1f));
        battle.StartWave();

        Assert.IsTrue(BattleUntil(() => battle.State == WaveStateType.COLLECT));

        Assert.AreEqual(3, loot.PendingCount);
    }

    [Test]
    public void 천장_카운터와_직전_아이템은_웨이브를_넘어_유지된다()
    {
        Setup(Table(1f));
        battle.StartWave();
        BattleUntil(() => battle.State == WaveStateType.COLLECT);
        loot.Tick(1f);

        Assert.AreEqual(3, loot.PityCounter);
        Assert.IsNotNull(loot.PreviousItem);

        battle.Tick(1.1f);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(3, loot.PityCounter);
        Assert.IsNotNull(loot.PreviousItem);
    }

    [Test]
    public void 새_웨이브가_시작되면_회수하지_못한_드랍이_정리된다()
    {
        Setup(Table(1f));
        battle.StartWave();
        BattleUntil(() => battle.State == WaveStateType.COLLECT);
        Assert.AreEqual(3, loot.PendingCount);

        battle.StartWave();

        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(0, loot.DropViews.Count);
        Assert.IsFalse(loot.IsCollecting);
    }

    [Test]
    public void 정리된_드랍_아이콘은_다음_웨이브에서_재사용되고_회수_상태가_지워져_있다()
    {
        Setup(Table(1f));
        battle.StartWave();
        BattleUntil(() => battle.State == WaveStateType.COLLECT);
        List<DropView> first = new(loot.DropViews);
        Assert.IsTrue(first[0].IsCollecting);

        battle.StartWave();
        BattleUntil(() => loot.PendingCount >= 1);

        CollectionAssert.Contains(first, loot.DropViews[0]);
        Assert.IsTrue(loot.DropViews[0].gameObject.activeSelf);
        Assert.IsFalse(loot.DropViews[0].IsCollecting);
    }

    [Test]
    public void 비활성화하면_적이_쓰러져도_드랍이_생기지_않는다()
    {
        Setup(Table(1f));
        TestLifecycle.Disable(loot);
        battle.StartWave();

        BattleUntil(() => battle.State == WaveStateType.COLLECT);

        Assert.AreEqual(0, loot.PendingCount);
        Assert.IsFalse(loot.IsCollecting);
    }

    [Test]
    public void 드랍_테이블이_없는_적은_드랍하지_않고_웨이브는_바로_회수를_마친다()
    {
        Setup(null);
        battle.StartWave();

        BattleUntil(() => battle.State == WaveStateType.NEXT);

        Assert.AreEqual(WaveStateType.NEXT, battle.State);
        Assert.AreEqual(0, loot.PendingCount);
        Assert.AreEqual(1, finishedCount);
    }

    [Test]
    public void 회수_시스템이_없으면_클리어_후_바로_NEXT로_간다()
    {
        Setup(Table(1f), false);
        battle.StartWave();

        BattleUntil(() => battle.State != WaveStateType.ENGAGE);

        Assert.AreEqual(WaveStateType.NEXT, battle.State);
    }

    [Test]
    public void 회수가_끝나기_전에는_다음_웨이브가_시작되지_않는다()
    {
        Setup(Table(1f));
        battle.StartWave();
        BattleUntil(() => battle.State == WaveStateType.COLLECT);

        battle.Tick(100f);

        Assert.AreEqual(WaveStateType.COLLECT, battle.State);
        Assert.AreEqual(1, battle.WaveIndex);
    }
}
