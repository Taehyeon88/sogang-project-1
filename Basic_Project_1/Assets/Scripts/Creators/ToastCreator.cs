using UnityEngine;
using UnityEngine.Pool;

//토스트 생성기. 토스트(ToastMessageUI) 프리팹을 Unity ObjectPool에서 꺼내 요청한 부모(ToastUI) 아래에 붙여 주고, 반납되면 비활성으로 풀 루트에 보관했다가 재사용한다.
public class ToastCreator : Singleton<ToastCreator>
{
    [Header("프리팹")]
    [SerializeField] private ToastMessageUI toastPrefab;

    [Header("부모")]
    [SerializeField] private Transform poolRoot;

    private ObjectPool<ToastMessageUI> toastPool;

    //Publics
    public ToastMessageUI GetToast(Transform parent)
    {
        toastPool ??= CreatePool();
        ToastMessageUI toast = toastPool.Get();
        toast.transform.SetParent(parent, false);
        return toast;
    }

    public void ReleaseToast(ToastMessageUI toast)
    {
        if (toast == null || toastPool == null) return;
        toastPool.Release(toast);
    }

    //Privates
    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<ToastMessageUI> CreatePool()
    {
        return new ObjectPool<ToastMessageUI>(
            () => Instantiate(toastPrefab, poolRoot),
            toast => toast.gameObject.SetActive(true),
            toast =>
            {
                toast.ResetForReuse();
                toast.gameObject.SetActive(false);
                toast.transform.SetParent(poolRoot, false);
            },
            toast => DestroyObject(toast.gameObject));
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
