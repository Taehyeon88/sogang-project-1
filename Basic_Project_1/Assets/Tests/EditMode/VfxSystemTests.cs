using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//F24 VfxSystem 검증. 유닛 소환·적 처치·스테이지 클리어·실패 이벤트마다 라이브러리의 알맞은 컷이 알맞은 위치에 재생되는지, 비운 컷은 조용히 넘어가는지, 비활성화하면 구독이 풀리는지 확인한다.
public class VfxSystemTests
{
    private const float delta = 0.001f;

    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };
    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    private readonly List<Object> assets = new();
    private readonly List<GameObject> created = new();
    private VfxCue summon;
    private VfxCue death;
    private VfxCue clear;
    private VfxCue fail;
    private VfxCue hit;
    private VfxCue critHit;
    private VfxCreator creator;
    private VfxSystem vfx;
    private Transform center;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        foreach (Object asset in assets)
        {
            if (asset != null) Object.DestroyImmediate(asset);
        }
        assets.Clear();
        TestDataSystem.Clear();
    }

    private VfxCue NewCue(Vector3 offset = default)
    {
        return TestVfx.Cue(TestVfx.Clip(assets, 2, 10f, false), offset: offset);
    }

    private VfxCreator MakeCreator()
    {
        VfxView prefab = TestVfx.View(created);
        prefab.gameObject.SetActive(false);
        GameObject creatorObject = new("VfxCreatorForSystem");
        created.Add(creatorObject);
        VfxCreator result = creatorObject.AddComponent<VfxCreator>();
        GameObject poolRoot = new("Pool");
        poolRoot.transform.SetParent(creatorObject.transform, false);
        SerializedObject so = new(result);
        so.FindProperty("prefab").objectReferenceValue = prefab;
        so.FindProperty("poolRoot").objectReferenceValue = poolRoot.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        return result;
    }

    //세 컷은 offset 없이, 실패 컷은 머리 위 오프셋(0, 1, 0)으로 만든다
    private void MakeVfx(BattleSystem battle, SquadSystem squad, StageSystem stage, bool withCenter = true, VfxLibrarySO library = null)
    {
        summon = NewCue();
        death = NewCue();
        clear = NewCue();
        fail = NewCue(new Vector3(0f, 1f, 0f));
        hit = NewCue();
        critHit = NewCue();
        creator = MakeCreator();

        GameObject centerObject = new("BattleCenter");
        created.Add(centerObject);
        centerObject.transform.position = new Vector3(3f, 4f, 0f);
        center = centerObject.transform;

        GameObject vfxObject = new("VfxSystemForTest");
        created.Add(vfxObject);
        vfx = vfxObject.AddComponent<VfxSystem>();
        SerializedObject so = new(vfx);
        so.FindProperty("library").objectReferenceValue = library != null ? library : TestVfx.Library(assets, summon, death, clear, fail, hit, critHit);
        so.FindProperty("creator").objectReferenceValue = creator;
        so.FindProperty("battle").objectReferenceValue = battle;
        so.FindProperty("squad").objectReferenceValue = squad;
        so.FindProperty("stage").objectReferenceValue = stage;
        so.FindProperty("battleCenter").objectReferenceValue = withCenter ? center : null;
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(vfx);
    }

    private VfxView Find(VfxCue cue)
    {
        foreach (VfxView view in creator.ActiveViews)
        {
            if (ReferenceEquals(view.Cue, cue)) return view;
        }
        return null;
    }

    private static WaveSpec Easy()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 20f, 8f);
    }

    private static WaveSpec Tough()
    {
        return new WaveSpec(TestSoFactory.EnemyData(), 1, 100000f, 8f);
    }

    private TestStage MakeStage(params WaveSpec[] waves)
    {
        return MakeStage(0f, waves);
    }

    private TestStage MakeStage(float critChance, params WaveSpec[] waves)
    {
        StageSO stageData = TestSoFactory.Stage(1, 10, 5, TestSoFactory.DropTable(0f, 1, new float[] { 1f, 0f, 0f }, new float[] { 1f, 0f, 0f },
            TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "드랍무기")), null, waves);
        return TestStage.Make(created, critChance, stageData);
    }

    //유닛 소환
    [Test]
    public void 새_유닛이_생기면_그_위치에_소환_이펙트를_재생한다()
    {
        GameObject inventoryObject = new("InventoryForVfx");
        created.Add(inventoryObject);
        InventorySystem inventory = inventoryObject.AddComponent<InventorySystem>();
        WeaponItemSO bow = TestSoFactory.Weapon(square2, TestSoFactory.UnitClass(className: "궁수"));
        RelicItemSO relic = TestSoFactory.Relic(cell1, (new Vector2Int(1, 0), 1), (new Vector2Int(1, 1), 1));
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout((bow, new Vector2Int(3, 3), 0), (relic, new Vector2Int(6, 6), 0)));
        TestDataSystem.Start(inventory);

        GameObject squadObject = new("SquadForVfx");
        created.Add(squadObject);
        SquadSystem squad = squadObject.AddComponent<SquadSystem>();
        SerializedObject squadSo = new(squad);
        squadSo.FindProperty("inventory").objectReferenceValue = inventory;
        squadSo.FindProperty("unitCreator").objectReferenceValue = TestCreators.Unit(created);
        squadSo.ApplyModifiedPropertiesWithoutUndo();
        inventory.OnLayoutChanged += squad.Apply;
        squad.Apply(inventory.Current);
        MakeVfx(null, squad, null);
        List<Vector3> positions = new();
        squad.OnUnitSpawned += unit => positions.Add(unit.transform.position);

        Assert.IsTrue(inventory.TryMove(2, new Vector2Int(2, 3), 0));

        Assert.AreEqual(2, positions.Count);
        Assert.AreEqual(2, creator.ActiveViews.Count);
        foreach (VfxView view in creator.ActiveViews)
        {
            Assert.AreSame(summon, view.Cue);
            Assert.IsTrue(positions.Exists(p => (p - view.transform.position).sqrMagnitude < delta));
        }
    }

    //적 피격
    [Test]
    public void 적이_맞으면_그_몸통_가운데에_피격_이펙트를_재생한다()
    {
        TestStage rig = MakeStage(Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        Vector3? hitAt = null;
        rig.Battle.OnEnemyHit += (enemy, isCrit) => hitAt ??= enemy.BodyCenter;
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(hit) != null));

        VfxView view = Find(hit);
        Assert.IsTrue(hitAt.HasValue);
        Assert.AreEqual(hitAt.Value.x, view.transform.position.x, delta);
        Assert.AreEqual(hitAt.Value.y, view.transform.position.y, delta);
        Assert.IsNull(Find(critHit));
    }

    [Test]
    public void 치명타로_맞으면_치명타_피격_이펙트를_재생한다()
    {
        TestStage rig = MakeStage(100f, Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(critHit) != null));

        Assert.IsNull(Find(hit));
    }

    //적 처치·스테이지 클리어
    [Test]
    public void 적이_쓰러지면_그_위치에_처치_이펙트를_재생한다()
    {
        TestStage rig = MakeStage(Easy(), Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        Vector3 killedAt = Vector3.zero;
        rig.Battle.OnEnemyKilled += enemy => killedAt = enemy.transform.position;
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(death) != null));

        VfxView view = Find(death);
        Assert.AreEqual(killedAt.x, view.transform.position.x, delta);
        Assert.AreEqual(killedAt.y, view.transform.position.y, delta);
        Assert.IsNull(Find(clear));
    }

    [Test]
    public void 마지막_웨이브를_클리어하면_전투_중심에_클리어_이펙트를_재생한다()
    {
        TestStage rig = MakeStage(Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(clear) != null));

        VfxView view = Find(clear);
        Assert.AreEqual(3f, view.transform.position.x, delta);
        Assert.AreEqual(4f, view.transform.position.y, delta);
        int clearCount = 0;
        foreach (VfxView v in creator.ActiveViews)
        {
            if (ReferenceEquals(v.Cue, clear)) clearCount++;
        }
        Assert.AreEqual(1, clearCount);
    }

    [Test]
    public void 전투_중심이_없으면_클리어_이펙트를_재생하지_않는다()
    {
        TestStage rig = MakeStage(Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage, withCenter: false);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => rig.Stage.State != WaveStateType.ENGAGE));

        Assert.IsNull(Find(clear));
    }

    //스테이지 실패
    [Test]
    public void 판에_실패하면_선두_유닛_위치에_오프셋을_더해_실패_이펙트를_재생한다()
    {
        TestStage rig = MakeStage(Tough());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(fail) != null, dt: 0.5f));

        Vector3 lead = rig.Squad.Units[0].transform.position;
        VfxView view = Find(fail);
        Assert.AreEqual(lead.x, view.transform.position.x, delta);
        Assert.AreEqual(lead.y + 1f, view.transform.position.y, delta);
    }

    [Test]
    public void 선두_유닛이_없으면_실패_이펙트는_전투_중심에_재생한다()
    {
        TestStage rig = MakeStage(Tough());
        MakeVfx(rig.Battle, null, rig.Stage);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => Find(fail) != null, dt: 0.5f));

        VfxView view = Find(fail);
        Assert.AreEqual(3f, view.transform.position.x, delta);
        Assert.AreEqual(5f, view.transform.position.y, delta);
    }

    //예외
    [Test]
    public void 라이브러리의_컷을_비워_두면_조용히_넘어간다()
    {
        TestStage rig = MakeStage(Easy());
        VfxLibrarySO empty = TestVfx.Library(assets, null, null, null, null);
        MakeVfx(rig.Battle, rig.Squad, rig.Stage, library: empty);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => rig.Stage.State != WaveStateType.ENGAGE));

        Assert.AreEqual(0, creator.ActiveViews.Count);
    }

    [Test]
    public void 비활성화하면_더_이상_이펙트를_재생하지_않는다()
    {
        TestStage rig = MakeStage(Easy());
        MakeVfx(rig.Battle, rig.Squad, rig.Stage);
        TestLifecycle.Disable(vfx);
        rig.Stage.StartStage(0);

        Assert.IsTrue(rig.RunUntil(() => rig.Stage.State != WaveStateType.ENGAGE));

        Assert.AreEqual(0, creator.ActiveViews.Count);
    }
}
