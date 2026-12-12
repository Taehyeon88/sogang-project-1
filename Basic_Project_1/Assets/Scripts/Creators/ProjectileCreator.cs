using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

//투사체 생성기. 투사체(ProjectileView) 프리팹을 Unity ObjectPool에서 꺼내 활성 루트에 두고, 반납되면 비행 상태를 지워 비활성으로 풀 루트에 보관했다가 재사용한다. 공격 방식이 다른 프리팹(회전 도끼 등)을 요청하면 프리팹마다 풀을 따로 둔다. 꺼낸 View를 날리는 것은 요청한 쪽(ProjectileSystem)이 한다.
public class ProjectileCreator : Singleton<ProjectileCreator>
{
    [Header("프리팹")]
    [SerializeField, Tooltip("공격 방식이 투사체 프리팹을 정하지 않았을 때 쓰는 기본 투사체(화살)")] private ProjectileView projectilePrefab;

    [Header("부모")]
    [SerializeField] private Transform projectileRoot;
    [SerializeField] private Transform poolRoot;

    private readonly Dictionary<ProjectileView, ObjectPool<ProjectileView>> pools = new();
    private readonly Dictionary<ProjectileView, ObjectPool<ProjectileView>> poolByView = new();

    //Publics
    //prefab이 null이면 기본 투사체
    public ProjectileView GetProjectile(ProjectileView prefab = null)
    {
        if (prefab == null) prefab = projectilePrefab;
        if (!pools.TryGetValue(prefab, out ObjectPool<ProjectileView> pool))
        {
            pool = CreatePool(prefab);
            pools[prefab] = pool;
        }

        ProjectileView view = pool.Get();
        poolByView[view] = pool;
        return view;
    }

    public void ReleaseProjectile(ProjectileView view)
    {
        if (view == null || !poolByView.Remove(view, out ObjectPool<ProjectileView> pool)) return;
        pool.Release(view);
    }

    //Privates
    //풀은 그 프리팹을 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<ProjectileView> CreatePool(ProjectileView prefab)
    {
        return new ObjectPool<ProjectileView>(
            () => Instantiate(prefab, poolRoot),
            view =>
            {
                view.transform.SetParent(projectileRoot, false);
                view.gameObject.SetActive(true);
            },
            view =>
            {
                view.ResetForReuse();
                view.gameObject.SetActive(false);
                view.transform.SetParent(poolRoot, false);
            },
            view => DestroyObject(view.gameObject));
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
