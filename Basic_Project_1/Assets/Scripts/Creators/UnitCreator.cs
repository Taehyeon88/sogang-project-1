using UnityEngine;
using UnityEngine.Pool;

//유닛 생성기. 영웅(UnitView)·몬스터(EnemyView) 프리팹을 Unity ObjectPool에서 꺼내 활성 루트에 두고, 반납되면 흔적을 지워 비활성으로 풀 루트에 보관했다가 재사용한다. 꺼낸 View의 초기화(Initialize)는 요청한 쪽이 한다.
public class UnitCreator : Singleton<UnitCreator>
{
    [Header("프리팹")]
    [SerializeField] private UnitView unitPrefab;
    [SerializeField] private EnemyView enemyPrefab;

    [Header("부모")]
    [SerializeField] private Transform unitRoot;
    [SerializeField] private Transform enemyRoot;
    [SerializeField] private Transform poolRoot;

    private ObjectPool<UnitView> unitPool;
    private ObjectPool<EnemyView> enemyPool;

    //Publics
    public UnitView GetUnit()
    {
        unitPool ??= CreatePool(unitPrefab, unitRoot);
        return unitPool.Get();
    }

    public void ReleaseUnit(UnitView view)
    {
        if (view == null || unitPool == null) return;
        unitPool.Release(view);
    }

    public EnemyView GetEnemy()
    {
        enemyPool ??= CreatePool(enemyPrefab, enemyRoot);
        return enemyPool.Get();
    }

    public void ReleaseEnemy(EnemyView view)
    {
        if (view == null || enemyPool == null) return;
        enemyPool.Release(view);
    }

    //Privates
    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<T> CreatePool<T>(T prefab, Transform activeRoot) where T : CombatantView
    {
        return new ObjectPool<T>(
            () => Instantiate(prefab, poolRoot),
            view =>
            {
                view.transform.SetParent(activeRoot, false);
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
