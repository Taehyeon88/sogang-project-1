using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F07 BattleSystem 검증. 웨이브 시작 시 유닛·적 생성, 전멸·결과 집계, 이벤트, 다음 웨이브, 배치 변경 반영, 유닛 없음 처리를 확인한다.
public class BattleSystemTests
{
    private const float delta = 0.001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private SquadSystem squad;
    private BattleSystem battle;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    //사거리가 길어 이동 없이 바로 공격하는 궁수형 무기(체력 20 · 방어력 8인 허수아비 3개 → 한 마리당 피해 5)
    private WeaponItemSO Bow()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        return TestSoFactory.Weapon(square2, archer, displayName: "활");
    }

    //활 A(인원 3: 유물 표식 2개) 하나와 인원 0인 활 B 하나
    private void Setup(params (ItemDataSO item, Vector2Int position, int rotation)[] placements)
    {
        GameObject inventoryObject = new("InventoryForBattle");
        created.Add(inventoryObject);
        inventory = inventoryObject.AddComponent<InventorySystem>();
        SerializedObject inventorySo = new(inventory);
        inventorySo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        inventorySo.FindProperty("startingLayout").objectReferenceValue = TestSoFactory.StartingLayout(new Vector2Int[0], placements);
        inventorySo.ApplyModifiedPropertiesWithoutUndo();
        inventory.Initialize();

        GameObject squadObject = new("SquadForBattle");
        created.Add(squadObject);
        squad = squadObject.AddComponent<SquadSystem>();
        UnitCreator creator = TestCreators.Unit(created);
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = creator;
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        inventory.OnLayoutChanged += squad.Apply; //EditMode에서는 OnEnable이 호출되지 않으므로 직접 구독
        squad.Apply(inventory.Current);

        EnemyDataSO scarecrow = TestSoFactory.EnemyData(maxHP: 20f, defense: 8f);
        WaveDataSO wave = TestSoFactory.WaveData(1.2f, scarecrow, scarecrow, scarecrow);

        GameObject battleObject = new("BattleSystemTest");
        created.Add(battleObject);
        battle = battleObject.AddComponent<BattleSystem>();
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("squad").objectReferenceValue = squad;
        battleSo.FindProperty("balance").objectReferenceValue = ScriptableObject.CreateInstance<GameBalanceSO>();
        battleSo.FindProperty("wave").objectReferenceValue = wave;
        battleSo.FindProperty("unitCreator").objectReferenceValue = creator;
        battleSo.FindProperty("damageTextCreator").objectReferenceValue = TestCreators.DamageText(created);
        battleSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RelicItemSO PlusTwoRelic()
    {
        return TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
    }

    private bool TickUntil(System.Func<bool> condition, float dt = 0.1f, int maxTicks = 2000)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            if (condition()) return true;
            battle.Tick(dt);
        }
        return condition();
    }

    //웨이브 시작
    [Test]
    public void 웨이브를_시작하면_인원만큼_유닛과_웨이브_데이터만큼_적이_생긴다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0), (Bow(), new Vector2Int(0, 0), 0));

        battle.StartWave();

        Assert.AreEqual(1, battle.WaveIndex);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(4, battle.Units.Count);
        Assert.AreEqual(3, battle.Enemies.Count);
    }

    [Test]
    public void 인원이_0인_무기는_유닛을_만들지_않는다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        Setup((Bow(), new Vector2Int(3, 3), 0), (minus, new Vector2Int(2, 3), 0));

        battle.StartWave();

        Assert.AreEqual(0, battle.Units.Count);
    }

    //진행 중 통계 (F13)
    [Test]
    public void 웨이브_시작_때_경과_시간과_누적_피해량은_0이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));

        battle.StartWave();

        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(0f, battle.WaveDamage, delta);
    }

    [Test]
    public void 전투가_진행되면_경과_시간과_누적_피해량이_늘어난다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();

        battle.Tick(0.5f);
        float elapsedAfterFirst = battle.WaveElapsed;
        battle.Tick(0.5f);

        Assert.AreEqual(0.5f, elapsedAfterFirst, delta);
        Assert.AreEqual(1f, battle.WaveElapsed, delta);
        Assert.Greater(battle.WaveDamage, 0f);
    }

    [Test]
    public void 다음_웨이브가_시작되면_진행_중_통계가_다시_0이_된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        TickUntil(() => battle.State == WaveStateType.NEXT);
        Assert.Greater(battle.WaveDamage, 0f);

        battle.StartWave();

        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(0f, battle.WaveDamage, delta);
    }

    //전투·집계
    [Test]
    public void 반복_틱으로_적이_전멸하면_결과가_발행되고_총_피해량은_적_체력_합이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        WaveResult? received = null;
        battle.OnWaveCleared += result => received = result;

        bool cleared = TickUntil(() => received.HasValue);

        Assert.IsTrue(cleared);
        Assert.AreEqual(1, received.Value.WaveIndex);
        Assert.AreEqual(60f, received.Value.TotalDamage, delta);
        Assert.Greater(received.Value.ClearTime, 0f);
        Assert.AreEqual(3, received.Value.UnitCount);
        Assert.AreEqual(WaveStateType.NEXT, battle.State);
    }

    [Test]
    public void 적이_쓰러질_때마다_OnEnemyKilled가_발행된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        int killed = 0;
        battle.OnEnemyKilled += _ => killed++;

        TickUntil(() => battle.State == WaveStateType.NEXT);

        Assert.AreEqual(3, killed);
    }

    [Test]
    public void OnUnitDamaged_누계는_총_피해량과_같다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        float sum = 0f;
        WaveResult? received = null;
        battle.OnUnitDamaged += damage => sum += damage;
        battle.OnWaveCleared += result => received = result;

        TickUntil(() => received.HasValue);

        Assert.AreEqual(received.Value.TotalDamage, sum, delta);
    }

    [Test]
    public void 유닛이_많을수록_처치_시간이_짧아진다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0));
        battle.StartWave();
        WaveResult? solo = null;
        battle.OnWaveCleared += result => solo = result;
        TickUntil(() => solo.HasValue);

        TearDown();
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        WaveResult? group = null;
        battle.OnWaveCleared += result => group = result;
        TickUntil(() => group.HasValue);

        Assert.IsTrue(solo.HasValue && group.HasValue);
        Assert.Less(group.Value.ClearTime, solo.Value.ClearTime);
    }

    //다음 웨이브
    [Test]
    public void 클리어_후_대기시간이_지나면_다음_웨이브가_시작된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        TickUntil(() => battle.State == WaveStateType.NEXT);

        bool restarted = TickUntil(() => battle.State == WaveStateType.ENGAGE, maxTicks: 50);

        Assert.IsTrue(restarted);
        Assert.AreEqual(2, battle.WaveIndex);
        Assert.AreEqual(3, battle.Enemies.Count);
        foreach (EnemyView enemy in battle.Enemies) Assert.IsTrue(enemy.Actor.IsAlive);
    }

    [Test]
    public void 다음_웨이브의_적은_이전_웨이브의_적_오브젝트를_재사용한다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        List<EnemyView> first = new(battle.Enemies);
        TickUntil(() => battle.State == WaveStateType.NEXT);

        battle.StartWave();

        foreach (EnemyView enemy in battle.Enemies)
        {
            CollectionAssert.Contains(first, enemy);
            Assert.IsTrue(enemy.gameObject.activeSelf);
            Assert.IsTrue(enemy.IsVisible);
        }
    }

    [Test]
    public void 배치가_바뀌면_웨이브_도중에도_유닛_수가_즉시_바뀐다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave();
        Assert.AreEqual(3, battle.Units.Count);
        battle.Tick(0.1f);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(6, 6), 0));

        Assert.AreEqual(1, battle.Units.Count);
        Assert.AreEqual(1, battle.WaveIndex);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
    }

    [Test]
    public void 유닛이_없던_웨이브도_유닛이_생기면_진행되어_클리어된다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        Setup((Bow(), new Vector2Int(3, 3), 0), (minus, new Vector2Int(2, 3), 0));
        battle.StartWave();
        WaveResult? received = null;
        battle.OnWaveCleared += result => received = result;
        for (int i = 0; i < 20; i++) battle.Tick(0.1f);
        Assert.IsFalse(received.HasValue);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(6, 6), 0));
        bool cleared = TickUntil(() => received.HasValue);

        Assert.IsTrue(cleared);
        Assert.AreEqual(1, received.Value.UnitCount);
    }

    //예외
    [Test]
    public void 유닛이_없으면_웨이브가_끝나지_않는다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        Setup((Bow(), new Vector2Int(3, 3), 0), (minus, new Vector2Int(2, 3), 0));
        battle.StartWave();
        bool cleared = false;
        battle.OnWaveCleared += _ => cleared = true;

        for (int i = 0; i < 100; i++) battle.Tick(0.1f);

        Assert.IsFalse(cleared);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
    }
}
