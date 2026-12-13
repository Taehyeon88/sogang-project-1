using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

//회수 점 생성기. 드랍 회수 연출에서 날아가는 작은 점(Image) 프리팹을 Unity ObjectPool에서 꺼내 요청한 부모(CollectFlightUI) 아래에 붙여 주고, 반납되면 비활성으로 풀 루트에 보관했다가 재사용한다. 색·크기·위치는 요청한 쪽이 정한다.
public class CollectDotCreator : Singleton<CollectDotCreator>
{
    [Header("프리팹")]
    [SerializeField] private Image dotPrefab;

    [Header("부모")]
    [SerializeField] private Transform poolRoot;

    private ObjectPool<Image> dotPool;

    //Publics
    public Image GetDot(Transform parent)
    {
        dotPool ??= CreatePool();
        Image dot = dotPool.Get();
        dot.transform.SetParent(parent, false);
        return dot;
    }

    public void ReleaseDot(Image dot)
    {
        if (dot == null || dotPool == null) return;
        dotPool.Release(dot);
    }

    //Privates
    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<Image> CreatePool()
    {
        return new ObjectPool<Image>(
            () =>
            {
                Image dot = Instantiate(dotPrefab, poolRoot);
                dot.raycastTarget = false;
                return dot;
            },
            dot => dot.gameObject.SetActive(true),
            dot =>
            {
                dot.gameObject.SetActive(false);
                dot.transform.SetParent(poolRoot, false);
            },
            dot => DestroyObject(dot.gameObject));
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
