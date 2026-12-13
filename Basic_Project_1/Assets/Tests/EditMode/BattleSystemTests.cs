using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F07·F16 BattleSystem 검증. 웨이브 시작 시 유닛·적 생성(웨이브 마리 수·체력·방어력), 전멸·결과 집계, 이벤트, 제한 시간 실패, 다음 웨이브 시작, 배치 변경 반영, 유닛 없음 처리를 확인한다.
public class BattleSystemTests
{
    private const float delta = 0.001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<GameObject> created = new();
    private InventorySystem inventory;
    private SquadSystem squad;
    private BattleSystem battle;
    private WaveSpec wave;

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
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout(placements));
        TestDataSystem.Start(inventory);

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

        wave = new WaveSpec(TestSoFactory.EnemyData(), 3, 20f, 8f);

        GameObject battleObject = new("BattleSystemTest");
        created.Add(battleObject);
        battle = battleObject.AddComponent<BattleSystem>();
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("squad").objectReferenceValue = squad;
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

        battle.StartWave(wave);

        Assert.AreEqual(1, battle.WaveIndex);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(4, battle.Units.Count);
        Assert.AreEqual(3, battle.Enemies.Count);
    }

    [Test]
    public void 적은_오른쪽으로_갈수록_위로_올라가는_대각선으로_서고_가운데가_바닥선이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        GameBalanceSO balance = DataSystem.Instance.Balance;

        battle.StartWave(wave);

        for (int i = 0; i < 3; i++)
        {
            CombatActor actor = battle.Enemies[i].Actor;
            Assert.AreEqual((i - 1) * balance.SpawnStepY, actor.Offset.y, delta, $"{i}번 적 높이");
            Assert.AreEqual(0f, actor.Offset.x, delta);
        }
        Assert.AreEqual(balance.SpawnSpacing, battle.Enemies[1].Actor.X - battle.Enemies[0].Actor.X, delta);
        Assert.Greater(balance.SpawnStepY, 0f, "기본값이 0이면 대각선이 아니다");
    }

    [Test]
    public void 인원이_0인_무기는_유닛을_만들지_않는다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        Setup((Bow(), new Vector2Int(3, 3), 0), (minus, new Vector2Int(2, 3), 0));

        battle.StartWave(wave);

        Assert.AreEqual(0, battle.Units.Count);
    }

    //진행 중 통계 (F13)
    [Test]
    public void 웨이브_시작_때_경과_시간과_누적_피해량은_0이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));

        battle.StartWave(wave);

        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(0f, battle.WaveDamage, delta);
    }

    [Test]
    public void 전투가_진행되면_경과_시간과_누적_피해량이_늘어난다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);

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
        battle.StartWave(wave);
        TickUntil(() => battle.State == WaveStateType.NEXT);
        Assert.Greater(battle.WaveDamage, 0f);

        battle.StartWave(wave);

        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(0f, battle.WaveDamage, delta);
    }

    //전투·집계
    [Test]
    public void 반복_틱으로_적이_전멸하면_결과가_발행되고_총_피해량은_적_체력_합이다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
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
        battle.StartWave(wave);
        int killed = 0;
        battle.OnEnemyKilled += _ => killed++;

        TickUntil(() => battle.State == WaveStateType.NEXT);

        Assert.AreEqual(3, killed);
    }

    [Test]
    public void 적이_맞을_때마다_OnEnemyHit가_공격_한_번에_한_번씩_발행된다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        int hits = 0;
        int crits = 0;
        int damaged = 0;
        battle.OnEnemyHit += (enemy, isCrit) =>
        {
            Assert.IsNotNull(enemy);
            hits++;
            if (isCrit) crits++;
        };
        battle.OnUnitDamaged += _ => damaged++;

        TickUntil(() => battle.State == WaveStateType.NEXT);

        Assert.Greater(hits, 0);
        Assert.AreEqual(damaged, hits);
        Assert.AreEqual(0, crits);
    }

    [Test]
    public void 치명타_확률이_100이면_OnEnemyHit의_치명타_값이_참이다()
    {
        UnitClassSO archer = TestSoFactory.WithCrit(TestSoFactory.UnitClass(attackRange: 50f, className: "궁수"), 100f, 100f);
        Setup((TestSoFactory.Weapon(square2, archer, displayName: "활"), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        int hits = 0;
        int crits = 0;
        battle.OnEnemyHit += (_, isCrit) =>
        {
            hits++;
            if (isCrit) crits++;
        };

        TickUntil(() => battle.State == WaveStateType.NEXT);

        Assert.Greater(hits, 0);
        Assert.AreEqual(hits, crits);
    }

    [Test]
    public void OnUnitDamaged_누계는_총_피해량과_같다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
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
        battle.StartWave(wave);
        WaveResult? solo = null;
        battle.OnWaveCleared += result => solo = result;
        TickUntil(() => solo.HasValue);

        TearDown();
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        WaveResult? group = null;
        battle.OnWaveCleared += result => group = result;
        TickUntil(() => group.HasValue);

        Assert.IsTrue(solo.HasValue && group.HasValue);
        Assert.Less(group.Value.ClearTime, solo.Value.ClearTime);
    }

    [Test]
    public void 웨이브의_마리_수와_체력_방어력으로_적이_생긴다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0));

        battle.StartWave(new WaveSpec(TestSoFactory.EnemyData(), 1, 500f, 20f));

        Assert.AreEqual(1, battle.Enemies.Count);
        Assert.AreEqual(500f, battle.Enemies[0].Actor.MaxHP, delta);
        Assert.AreEqual(500f, battle.Enemies[0].Actor.HP, delta);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.Defense, delta);
    }

    [Test]
    public void 마지막으로_쓰러진_적의_위치를_기억한다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        EnemyView last = null;
        battle.OnEnemyKilled += enemy => last = enemy;

        TickUntil(() => battle.State == WaveStateType.NEXT);

        Assert.IsNotNull(last);
        Assert.AreEqual(last.transform.position, battle.LastKillPosition);
    }

    //제한 시간
    [Test]
    public void 클리어해도_다음_웨이브는_스스로_시작하지_않는다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        TickUntil(() => battle.State == WaveStateType.NEXT);

        for (int i = 0; i < 100; i++) battle.Tick(0.1f);

        Assert.AreEqual(WaveStateType.NEXT, battle.State);
        Assert.AreEqual(1, battle.WaveIndex);
    }

    [Test]
    public void 제한_시간_안에_못_부수면_실패를_알리고_멈춘다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0));
        battle.StartWave(new WaveSpec(TestSoFactory.EnemyData(), 1, 100000f, 8f));
        WaveResult? failed = null;
        bool cleared = false;
        battle.OnWaveFailed += r => failed = r;
        battle.OnWaveCleared += _ => cleared = true;

        TickUntil(() => failed.HasValue, dt: 0.5f);
        float hp = battle.Enemies[0].Actor.HP;
        battle.Tick(1f);

        Assert.AreEqual(1, failed.Value.WaveIndex);
        Assert.Greater(failed.Value.TotalDamage, 0f);
        Assert.GreaterOrEqual(failed.Value.ClearTime, battle.TimeLimit);
        Assert.Greater(failed.Value.UnitCount, 0);
        Assert.IsFalse(cleared);
        Assert.AreEqual(WaveStateType.FAILED, battle.State);
        Assert.GreaterOrEqual(battle.WaveElapsed, battle.TimeLimit);
        Assert.AreEqual(hp, battle.Enemies[0].Actor.HP, delta);
    }

    [Test]
    public void 실패한_뒤_다시_시작하면_적이_새로_생기고_시간이_0부터_흐른다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0));
        WaveSpec tough = new(TestSoFactory.EnemyData(), 1, 100000f, 8f);
        battle.StartWave(tough);
        TickUntil(() => battle.State == WaveStateType.FAILED, dt: 0.5f);

        battle.StartWave(tough);

        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
        Assert.AreEqual(0f, battle.WaveElapsed, delta);
        Assert.AreEqual(100000f, battle.Enemies[0].Actor.HP, delta);
    }

    [Test]
    public void 유닛이_없는_동안은_제한_시간이_흐르지_않는다()
    {
        RelicItemSO minus = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), -1));
        Setup((Bow(), new Vector2Int(3, 3), 0), (minus, new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        bool failed = false;
        battle.OnWaveFailed += _ => failed = true;

        for (int i = 0; i < 100; i++) battle.Tick(1f);

        Assert.IsFalse(failed);
        Assert.AreEqual(0f, battle.WaveElapsed, delta);
    }

    //다음 웨이브

    [Test]
    public void 다음_웨이브의_적은_이전_웨이브의_적_오브젝트를_재사용한다()
    {
        Setup((Bow(), new Vector2Int(3, 3), 0), (PlusTwoRelic(), new Vector2Int(2, 3), 0));
        battle.StartWave(wave);
        List<EnemyView> first = new(battle.Enemies);
        TickUntil(() => battle.State == WaveStateType.NEXT);

        battle.StartWave(wave);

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
        battle.StartWave(wave);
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
        battle.StartWave(wave);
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
        battle.StartWave(wave);
        bool cleared = false;
        battle.OnWaveCleared += _ => cleared = true;

        for (int i = 0; i < 100; i++) battle.Tick(0.1f);

        Assert.IsFalse(cleared);
        Assert.AreEqual(WaveStateType.ENGAGE, battle.State);
    }

    //여러 대상 공격
    [Test]
    public void 대상_수가_3인_공격_방식은_한_번에_세_마리를_함께_때린다()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 2f, moveSpeed: 100f, className: "궁수");
        AttackModeSO sweep = TestSoFactory.AttackMode("부채꼴", AttackModeType.SWEEP, 1f, 3);
        Setup((TestSoFactory.Weapon(square2, archer, sweep, displayName: "검"), new Vector2Int(3, 3), 0));
        battle.StartWave(new WaveSpec(TestSoFactory.EnemyData(), 3, 100000f, 8f));
        int hits = 0;
        battle.OnUnitDamaged += damage => hits++;

        TickUntil(() => hits > 0);

        Assert.AreEqual(3, hits);
        float lost = 100000f - battle.Enemies[0].Actor.HP;
        Assert.Greater(lost, 0f);
        foreach (EnemyView enemy in battle.Enemies) Assert.AreEqual(lost, 100000f - enemy.Actor.HP, delta);
        Assert.AreEqual(lost * 3f, battle.WaveDamage, 0.01f);
    }

    [Test]
    public void 대상_수가_1이면_가장_가까운_한_마리만_맞는다()
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 2f, moveSpeed: 100f, className: "궁수");
        Setup((TestSoFactory.Weapon(square2, archer, displayName: "활"), new Vector2Int(3, 3), 0));
        battle.StartWave(new WaveSpec(TestSoFactory.EnemyData(), 3, 100000f, 8f));
        int hits = 0;
        battle.OnUnitDamaged += damage => hits++;

        TickUntil(() => hits > 0);

        Assert.AreEqual(1, hits);
        Assert.Less(battle.Enemies[0].Actor.HP, 100000f);
        Assert.AreEqual(100000f, battle.Enemies[1].Actor.HP, delta);
        Assert.AreEqual(100000f, battle.Enemies[2].Actor.HP, delta);
    }

    //투사체 공격: 대상마다 한 발, 닿을 때 피해
    private WeaponItemSO ProjectileBow(int maxTargets = 1, float hitTimeRatio = 0f)
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        AttackModeSO mode = TestSoFactory.AttackMode("화살", maxTargets: maxTargets, useProjectile: true, hitTimeRatio: hitTimeRatio);
        return TestSoFactory.Weapon(square2, archer, mode, mode, displayName: "활");
    }

    private ProjectileSystem AttachProjectiles()
    {
        ProjectileSystem projectiles = TestCreators.ProjectileSystem(created, out _);
        SerializedObject battleSo = new(battle);
        battleSo.FindProperty("projectileSystem").objectReferenceValue = projectiles;
        battleSo.ApplyModifiedPropertiesWithoutUndo();
        return projectiles;
    }

    [Test]
    public void 투사체_공격은_닿기_전에는_피해가_없고_닿으면_피해가_들어간다()
    {
        Setup((ProjectileBow(), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        Assert.IsTrue(squad.Units[0].UsesProjectile);
        battle.StartWave(wave);

        battle.Tick(0.1f);

        Assert.AreEqual(1, projectiles.ActiveCount);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);
        Assert.AreEqual(0f, battle.WaveDamage, delta);

        projectiles.Tick(0.2f);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);

        projectiles.Tick(0.2f);
        Assert.Less(battle.Enemies[0].Actor.HP, 20f);
        Assert.Greater(battle.WaveDamage, 0f);
        Assert.AreEqual(0, projectiles.ActiveCount);
    }

    //공속 1.2(기본), 스프라이트 공격 연출 0.3초 × 타격 시점 0.5 → 공격 시작 0.15초 뒤 타격
    private static WeaponItemSO DelayedBow(bool useProjectile)
    {
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        AttackModeSO mode = TestSoFactory.AttackMode("늦은 화살", useProjectile: useProjectile, hitTimeRatio: 0.5f);
        return TestSoFactory.Weapon(square2, archer, mode, mode, displayName: "활");
    }

    [Test]
    public void 타격_시점_비율이_있으면_공격_시작_틱에는_피해가_없고_지연_뒤에_피해가_들어간다()
    {
        Setup((DelayedBow(false), new Vector2Int(0, 0), 0));
        battle.StartWave(wave);

        battle.Tick(0.1f);
        Assert.AreEqual(1, squad.Units[0].AttackPlayCount);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);

        battle.Tick(0.1f);
        Assert.Less(battle.Enemies[0].Actor.HP, 20f);
    }

    [Test]
    public void 타격_시점_비율이_있는_투사체는_지연_뒤에_발사된다()
    {
        Setup((DelayedBow(true), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        battle.StartWave(wave);

        battle.Tick(0.1f);
        Assert.AreEqual(0, projectiles.ActiveCount);

        battle.Tick(0.1f);
        Assert.AreEqual(1, projectiles.ActiveCount);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);
    }

    [Test]
    public void 여러_번_때리는_공격은_타격마다_대상을_하나씩_나누고_마지막_타격이_나머지를_맡는다()
    {
        CombatActor a = new(10f, 0f, 0f, 0f, 0f, 0f, 1f, 1f);
        CombatActor b = new(10f, 0f, 0f, 0f, 0f, 0f, 1f, 2f);
        CombatActor c = new(10f, 0f, 0f, 0f, 0f, 0f, 1f, 3f);
        List<CombatActor> group = new() { a, b, c };
        List<CombatActor> results = new();

        BattleSystem.PickGroupTargets(group, 0, 2, results);
        CollectionAssert.AreEqual(new[] { a }, results);

        BattleSystem.PickGroupTargets(group, 1, 2, results);
        CollectionAssert.AreEqual(new[] { b, c }, results);

        //대상이 하나뿐이면 두 타격 모두 그 대상을 때린다
        BattleSystem.PickGroupTargets(new List<CombatActor> { a }, 0, 2, results);
        CollectionAssert.AreEqual(new[] { a }, results);
        BattleSystem.PickGroupTargets(new List<CombatActor> { a }, 1, 2, results);
        CollectionAssert.AreEqual(new[] { a }, results);

        //대상이 없으면 맡을 대상도 없다
        BattleSystem.PickGroupTargets(new List<CombatActor>(), 1, 2, results);
        Assert.AreEqual(0, results.Count);
    }

    [Test]
    public void 웨이브를_멈추면_예약된_타격은_사라진다()
    {
        Setup((DelayedBow(false), new Vector2Int(0, 0), 0));
        battle.StartWave(wave);
        battle.Tick(0.1f);

        battle.Stop();
        battle.StartWave(wave);
        battle.Tick(0.06f);

        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);
    }

    [Test]
    public void 투사체를_안_쓰는_공격은_투사체_시스템이_있어도_즉시_피해를_준다()
    {
        Setup((Bow(), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        battle.StartWave(wave);

        battle.Tick(0.1f);

        Assert.AreEqual(0, projectiles.ActiveCount);
        Assert.Less(battle.Enemies[0].Actor.HP, 20f);
    }

    [Test]
    public void 대상이_둘이면_투사체도_두_발_나가고_각각_피해를_준다()
    {
        Setup((ProjectileBow(2), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        battle.StartWave(wave);

        battle.Tick(0.1f);
        Assert.AreEqual(2, projectiles.ActiveCount);

        projectiles.Tick(1f);
        Assert.Less(battle.Enemies[0].Actor.HP, 20f);
        Assert.Less(battle.Enemies[1].Actor.HP, 20f);
        Assert.AreEqual(20f, battle.Enemies[2].Actor.HP, delta);
    }

    [Test]
    public void 투사체가_닿기_전에_대상이_쓰러지면_피해가_없다()
    {
        Setup((ProjectileBow(), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        battle.StartWave(wave);
        battle.Tick(0.1f);

        battle.Enemies[0].Actor.TakeDamage(999f);
        projectiles.Tick(1f);

        Assert.AreEqual(0f, battle.WaveDamage, delta);
        Assert.AreEqual(0, projectiles.ActiveCount);
    }

    [Test]
    public void 전투가_멈추거나_웨이브를_다시_시작하면_날아가던_투사체가_사라진다()
    {
        Setup((ProjectileBow(), new Vector2Int(0, 0), 0));
        ProjectileSystem projectiles = AttachProjectiles();
        battle.StartWave(wave);
        battle.Tick(0.1f);
        Assert.AreEqual(1, projectiles.ActiveCount);

        battle.Stop();
        Assert.AreEqual(0, projectiles.ActiveCount);

        battle.StartWave(wave);
        battle.Tick(0.1f);
        Assert.AreEqual(1, projectiles.ActiveCount);
        battle.StartWave(wave);
        Assert.AreEqual(0, projectiles.ActiveCount);
        Assert.AreEqual(20f, battle.Enemies[0].Actor.HP, delta);
    }
}
