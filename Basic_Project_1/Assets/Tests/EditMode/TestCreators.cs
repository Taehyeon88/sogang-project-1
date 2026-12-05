using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//테스트용 생성기 헬퍼. 실제 View 프리팹 에셋을 넣은 UnitCreator·DropCreator·DamageTextCreator·ProjectileCreator를 만든다(프리팹 연결 누락도 테스트가 잡도록). 루트는 생성기의 자식이라 생성기 오브젝트만 지우면 함께 정리된다.
public static class TestCreators
{
    public static UnitCreator Unit(List<GameObject> created)
    {
        GameObject creatorObject = new("UnitCreatorForTest");
        created.Add(creatorObject);
        UnitCreator creator = creatorObject.AddComponent<UnitCreator>();

        SerializedObject so = new(creator);
        so.FindProperty("unitPrefab").objectReferenceValue = TestViews.Prefab<UnitView>();
        so.FindProperty("enemyPrefab").objectReferenceValue = TestViews.Prefab<EnemyView>();
        so.FindProperty("unitRoot").objectReferenceValue = Child(creatorObject.transform, "Units");
        so.FindProperty("enemyRoot").objectReferenceValue = Child(creatorObject.transform, "Enemies");
        so.FindProperty("poolRoot").objectReferenceValue = Child(creatorObject.transform, "Pool");
        so.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    public static DropCreator Drop(List<GameObject> created)
    {
        GameObject creatorObject = new("DropCreatorForTest");
        created.Add(creatorObject);
        DropCreator creator = creatorObject.AddComponent<DropCreator>();

        SerializedObject so = new(creator);
        so.FindProperty("dropPrefab").objectReferenceValue = TestViews.Prefab<DropView>();
        so.FindProperty("dropRoot").objectReferenceValue = Child(creatorObject.transform, "Drops");
        so.FindProperty("poolRoot").objectReferenceValue = Child(creatorObject.transform, "Pool");
        so.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    public static DamageTextCreator DamageText(List<GameObject> created)
    {
        GameObject creatorObject = new("DamageTextCreatorForTest");
        created.Add(creatorObject);
        DamageTextCreator creator = creatorObject.AddComponent<DamageTextCreator>();

        SerializedObject so = new(creator);
        so.FindProperty("damageTextPrefab").objectReferenceValue = TestViews.Prefab<DamageTextView>();
        so.FindProperty("textRoot").objectReferenceValue = Child(creatorObject.transform, "DamageTexts");
        so.FindProperty("poolRoot").objectReferenceValue = Child(creatorObject.transform, "Pool");
        so.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    public static ProjectileCreator Projectile(List<GameObject> created)
    {
        GameObject creatorObject = new("ProjectileCreatorForTest");
        created.Add(creatorObject);
        ProjectileCreator creator = creatorObject.AddComponent<ProjectileCreator>();

        SerializedObject so = new(creator);
        so.FindProperty("projectilePrefab").objectReferenceValue = TestViews.Prefab<ProjectileView>();
        so.FindProperty("projectileRoot").objectReferenceValue = Child(creatorObject.transform, "Projectiles");
        so.FindProperty("poolRoot").objectReferenceValue = Child(creatorObject.transform, "Pool");
        so.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    //투사체 생성기를 연결한 ProjectileSystem(비행 시간은 DataSystem의 GameBalanceSO에서 읽는다)
    public static ProjectileSystem ProjectileSystem(List<GameObject> created, out ProjectileCreator creator)
    {
        creator = Projectile(created);
        GameObject systemObject = new("ProjectileSystemForTest");
        created.Add(systemObject);
        ProjectileSystem system = systemObject.AddComponent<ProjectileSystem>();

        SerializedObject so = new(system);
        so.FindProperty("projectileCreator").objectReferenceValue = creator;
        so.ApplyModifiedPropertiesWithoutUndo();
        return system;
    }

    //생성기가 쓰는 루트를 찾는다(검증용)
    public static Transform Root(MonoBehaviour creator, string name)
    {
        return creator.transform.Find(name);
    }

    private static Transform Child(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }
}
