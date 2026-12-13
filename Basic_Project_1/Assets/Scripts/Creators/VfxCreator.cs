using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

//전투 이펙트 생성기. 이펙트(VfxView) 프리팹을 Unity ObjectPool에서 꺼내 컷(VfxCue)대로 지정 위치에 재생하고, 이펙트가 끝나면 비활성으로 풀 루트에 보관했다가 재사용한다. 풀 루트는 켜져 있고 크기가 1인 오브젝트여야 한다.
public class VfxCreator : Singleton<VfxCreator>
{
    public IReadOnlyList<VfxView> ActiveViews => activeViews;

    [Header("프리팹")]
    [SerializeField] private VfxView prefab;

    [Header("부모")]
    [SerializeField] private Transform poolRoot;

    private readonly List<VfxView> activeViews = new();
    private ObjectPool<VfxView> pool;

    //Publics
    //컷이나 클립이 비어 있으면 아무것도 하지 않는다
    public void Play(VfxCue cue, Vector3 position)
    {
        if (cue == null || cue.Clip == null) return;

        pool ??= CreatePool();
        VfxView view = pool.Get();
        activeViews.Add(view);
        view.Play(cue, position, Release);
    }

    //Privates
    private void Release(VfxView view)
    {
        if (view == null || pool == null) return;

        activeViews.Remove(view);
        pool.Release(view);
    }

    //풀은 처음 요청할 때 만든다(EditMode 테스트에서는 Awake가 돌지 않음)
    private ObjectPool<VfxView> CreatePool()
    {
        return new ObjectPool<VfxView>(
            () => Instantiate(prefab, poolRoot),
            view => view.gameObject.SetActive(true),
            view =>
            {
                view.ResetForReuse();
                view.gameObject.SetActive(false);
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
