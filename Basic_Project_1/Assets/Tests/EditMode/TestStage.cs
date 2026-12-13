using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트용 스테이지 구성 헬퍼. 사거리가 긴 활 1자루가 놓인 인벤토리·부대·전투·드랍·성장·골드·스테이지 시스템을 연결해 만든다(드랍은 항상 0을 굴림). EditMode라 StageSystem의 OnEnable은 직접 호출한다.
public class TestStage
{
    public InventorySystem Inventory { get; private set; }
    public BattleSystem Battle { get; private set; }
    public LootSystem Loot { get; private set; }
    public GoldSystem Gold { get; private set; }
    public StageSystem Stage { get; private set; }
    public SquadSystem Squad { get; private set; }

    private static readonly Vector2Int[] square2 = { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(1, 1) };

    //Publics
    public static TestStage Make(List<GameObject> created, params StageSO[] stages)
    {
        return Make(created, 0f, stages);
    }

    //궁수의 치명타 확률(%)을 정해 만든다(0 = 치명타 없음, 100 = 항상 치명타)
    public static TestStage Make(List<GameObject> created, float critChance, params StageSO[] stages)
    {
        TestStage rig = new();
        UnitClassSO archer = TestSoFactory.UnitClass(attackRange: 50f, className: "궁수");
        if (critChance > 0f) TestSoFactory.WithCrit(archer, critChance, 100f);
        WeaponItemSO bow = TestSoFactory.Weapon(square2, archer, displayName: "활");

        rig.Inventory = Add<InventorySystem>(created, "InventoryForStage");
        TestDataSystem.Make(created, startingLayout: TestSoFactory.StartingLayout((bow, new Vector2Int(3, 3), 0)));
        TestDataSystem.Start(rig.Inventory);

        SquadSystem squad = Add<SquadSystem>(created, "SquadForStage");
        UnitCreator unitCreator = TestCreators.Unit(created);
        Set(squad, ("inventory", rig.Inventory), ("unitCreator", unitCreator));
        rig.Squad = squad;
        rig.Inventory.OnLayoutChanged += squad.Apply;
        squad.Apply(rig.Inventory.Current);

        rig.Battle = Add<BattleSystem>(created, "BattleForStage");
        Set(rig.Battle, ("squad", squad), ("unitCreator", unitCreator), ("damageTextCreator", TestCreators.DamageText(created)));

        rig.Loot = Add<LootSystem>(created, "LootForStage");
        Set(rig.Loot, ("inventory", rig.Inventory), ("squad", squad), ("dropCreator", TestCreators.Drop(created)));
        rig.Loot.SetRandom(() => 0f);

        GrowthSystem growth = Add<GrowthSystem>(created, "GrowthForStage");
        Set(growth, ("inventory", rig.Inventory));

        rig.Gold = Add<GoldSystem>(created, "GoldForStage");

        rig.Stage = Add<StageSystem>(created, "StageSystemTest");
        Set(rig.Stage, ("battle", rig.Battle), ("loot", rig.Loot), ("growth", growth), ("gold", rig.Gold));
        SerializedObject stageSo = new(rig.Stage);
        SerializedProperty list = stageSo.FindProperty("stages");
        list.arraySize = stages.Length;
        for (int i = 0; i < stages.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
        stageSo.ApplyModifiedPropertiesWithoutUndo();

        TestLifecycle.Enable(rig.Stage);
        return rig;
    }

    //전투·회수·대기를 함께 진행한다
    public bool RunUntil(System.Func<bool> condition, float dt = 0.1f, int maxTicks = 5000)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            if (condition()) return true;
            Battle.Tick(dt);
            Loot.Tick(dt);
            Stage.Tick(dt);
        }
        return condition();
    }

    //Privates
    private static T Add<T>(List<GameObject> created, string name) where T : Component
    {
        GameObject go = new(name);
        created.Add(go);
        return go.AddComponent<T>();
    }

    private static void Set(Object target, params (string field, Object value)[] refs)
    {
        SerializedObject so = new(target);
        foreach ((string field, Object value) in refs) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
