using UnityEngine;

//투사체(화살) 표시. 출발점에서 도착점까지 정해진 시간 동안 포물선으로 날아가며 진행 방향으로 기운다(기울이는 방식은 하위 클래스가 바꿀 수 있다 — 회전 도끼는 SpinProjectileView). 시간은 ProjectileSystem이 흘려 주고, 도착 여부만 알려 준다(피해·반납은 하지 않는다).
public class ProjectileView : MonoBehaviour
{
    public bool IsFlying { get; private set; }
    public bool IsArrived => IsFlying && elapsed >= duration;

    protected Vector3 LaunchFrom => start;
    protected Vector3 LaunchTo => target;
    protected float Elapsed => elapsed;

    private Vector3 start;
    private Vector3 target;
    private float arcHeight;
    private float duration;
    private float elapsed;

    //Publics
    //from에서 to까지 seconds 동안 날아간다. height는 포물선 꼭대기가 직선 경로보다 올라가는 높이(월드 단위)
    public void Launch(Vector3 from, Vector3 to, float height, float seconds)
    {
        start = from;
        target = to;
        arcHeight = height;
        duration = Mathf.Max(seconds, 0.0001f);
        elapsed = 0f;
        IsFlying = true;
        Apply();
    }

    //시간을 흘려 포물선 위의 다음 위치로 옮긴다(날아가는 중일 때만)
    public void Tick(float deltaTime)
    {
        if (!IsFlying) return;

        elapsed = Mathf.Min(elapsed + deltaTime, duration);
        Apply();
    }

    //풀 반납 시 비행 상태를 지운다
    public void ResetForReuse()
    {
        IsFlying = false;
        elapsed = 0f;
        duration = 0f;
    }

    //Privates
    //위치 = 직선 보간 + 4·h·t·(1−t), 기울기 = GetRotation(그 지점의 진행 방향)
    private void Apply()
    {
        float t = elapsed / duration;
        transform.position = Vector3.Lerp(start, target, t) + Vector3.up * (4f * arcHeight * t * (1f - t));

        Vector3 direction = (target - start) + Vector3.up * (4f * arcHeight * (1f - 2f * t));
        transform.rotation = GetRotation(direction);
    }

    //기본: 진행 방향으로 기운다
    protected virtual Quaternion GetRotation(Vector3 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return Quaternion.Euler(0f, 0f, angle);
    }
}
