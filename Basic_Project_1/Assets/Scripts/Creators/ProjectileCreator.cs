using UnityEngine;
using UnityEngine.Pool;

//투사체 생성기. 투사체(ProjectileView) 프리팹을 Unity ObjectPool에서 꺼내 활성 루트에 두고, 반납되면 비행 상태를 지워 비활성으로 풀 루트에 보관했다가 재사용한다. 꺼낸 View를 날리는 것은 요청한 쪽(ProjectileSystem)이 한다.
public class ProjectileCreator : Singleton<ProjectileCreator>
{
    [Header("프리팹")]
    [SerializeField] private ProjectileView projectilePrefab;

    [Header("부모")]
    [SerializeField] private Transform projectileRoot;
    [SerializeField] private Transform poolRoot;

    private ObjectPool<ProjectileView> projectilePool;

    //Publics
    public ProjectileView GetProjectile()
    {
        projectilePool ??= CreatePool();
        return projectilePool.Get();
    }

    public void ReleaseProjectile(ProjectileView view)
    {
        if (view == null || projectilePool == null) return;
        projectilePool.Release(view);
    }

    //Privates
    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<ProjectileView> CreatePool()
    {
        return new ObjectPool<ProjectileView>(
            () => Instantiate(projectilePrefab, poolRoot),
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
