using UnityEngine;
using UnityEngine.Pool;

//피해 숫자 생성기. 피해 숫자(DamageTextView) 프리팹을 Unity ObjectPool에서 꺼내 지정 위치에 띄우고, 연출이 끝나면 비활성으로 풀 루트에 보관했다가 재사용한다.
public class DamageTextCreator : Singleton<DamageTextCreator>
{
    [Header("프리팹")]
    [SerializeField] private DamageTextView damageTextPrefab;

    [Header("부모")]
    [SerializeField] private Transform textRoot;
    [SerializeField] private Transform poolRoot;

    private ObjectPool<DamageTextView> textPool;

    //Publics
    //crit: 치명타면 굵은 글씨 + 외곽선
    public DamageTextView Show(Vector3 position, int amount, Color color, bool crit = false)
    {
        textPool ??= CreatePool();
        DamageTextView view = textPool.Get();
        view.transform.position = position;
        view.Play(amount, color, Release, crit);
        return view;
    }

    //Privates
    private void Release(DamageTextView view)
    {
        if (view == null || textPool == null) return;
        textPool.Release(view);
    }

    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<DamageTextView> CreatePool()
    {
        return new ObjectPool<DamageTextView>(
            () => Instantiate(damageTextPrefab, poolRoot),
            view =>
            {
                view.transform.SetParent(textRoot, false);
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
