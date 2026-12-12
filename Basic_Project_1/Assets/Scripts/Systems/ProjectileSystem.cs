using System;
using System.Collections.Generic;
using UnityEngine;

//투사체 시스템. 발사 요청을 받으면 ProjectileCreator에서 투사체(ProjectileView)를 꺼내 포물선으로 날리고, 도착하면 풀에 반납한 뒤 요청한 쪽의 도착 콜백을 부른다. 피해 계산은 하지 않는다(콜백을 넘긴 쪽이 한다).
public class ProjectileSystem : Singleton<ProjectileSystem>
{
    public int ActiveCount => flights.Count;

    [Header("참조")]
    [SerializeField] private ProjectileCreator projectileCreator;

    [Header("연출")]
    [SerializeField] private float arcHeight = 1f;

    private readonly List<(ProjectileView view, Action onArrived)> flights = new();
    private readonly List<Action> arrivedCallbacks = new();
    private int clearCount;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //from에서 to로 투사체 한 발을 쏜다. 닿으면 onArrived를 한 번 부른다(Clear로 사라지면 부르지 않는다). prefab이 null이면 기본 투사체(화살)
    public void Launch(Vector3 from, Vector3 to, Action onArrived, ProjectileView prefab = null)
    {
        if (projectileCreator == null || DataSystem.Instance == null)
        {
            Debug.LogError("[ProjectileSystem] 참조가 비어 있음(projectileCreator / DataSystem)");
            return;
        }

        ProjectileView view = projectileCreator.GetProjectile(prefab);
        view.Launch(from, to, arcHeight, DataSystem.Instance.Balance.ProjectileFlightTime);
        flights.Add((view, onArrived));
    }

    //시간을 흘린다. 도착한 투사체는 먼저 모두 반납한 뒤, 쏜 순서대로 콜백을 부른다(콜백 도중 Clear가 불리면 남은 콜백은 버린다)
    public void Tick(float deltaTime)
    {
        if (flights.Count == 0) return;

        arrivedCallbacks.Clear();
        for (int i = 0; i < flights.Count; i++)
        {
            (ProjectileView view, Action onArrived) = flights[i];
            view.Tick(deltaTime);
            if (!view.IsArrived) continue;

            projectileCreator.ReleaseProjectile(view);
            arrivedCallbacks.Add(onArrived);
            flights.RemoveAt(i);
            i--;
        }

        int startedAt = clearCount;
        foreach (Action callback in arrivedCallbacks)
        {
            if (clearCount != startedAt) break;
            callback?.Invoke();
        }
        arrivedCallbacks.Clear();
    }

    //날아가던 투사체를 모두 반납한다(도착 콜백은 부르지 않는다)
    public void Clear()
    {
        clearCount++;
        foreach ((ProjectileView view, Action _) in flights) projectileCreator.ReleaseProjectile(view);
        flights.Clear();
    }
}
