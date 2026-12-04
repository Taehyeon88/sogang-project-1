using UnityEngine;
using UnityEngine.Pool;

//드랍 생성기. 드랍 아이콘(DropView) 프리팹을 Unity ObjectPool에서 꺼내 활성 루트에 두고, 반납되면 회수 상태를 지워 비활성으로 풀 루트에 보관했다가 재사용한다. 꺼낸 View의 초기화(Initialize)는 요청한 쪽이 한다.
public class DropCreator : Singleton<DropCreator>
{
    [Header("프리팹")]
    [SerializeField] private DropView dropPrefab;

    [Header("부모")]
    [SerializeField] private Transform dropRoot;
    [SerializeField] private Transform poolRoot;

    private ObjectPool<DropView> dropPool;

    //Publics
    public DropView GetDrop()
    {
        dropPool ??= CreatePool();
        return dropPool.Get();
    }

    public void ReleaseDrop(DropView view)
    {
        if (view == null || dropPool == null) return;
        dropPool.Release(view);
    }

    //Privates
    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<DropView> CreatePool()
    {
        return new ObjectPool<DropView>(
            () => Instantiate(dropPrefab, poolRoot),
            view =>
            {
                view.transform.SetParent(dropRoot, false);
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
