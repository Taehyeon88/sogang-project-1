using UnityEngine;

//회전하며 날아가는 투사체(던진 도끼) 표시. 포물선 비행은 ProjectileView와 같고, 진행 방향으로 기우는 대신 일정한 속도로 돈다(오른쪽으로 던지면 시계 방향, 왼쪽이면 반시계).
public class SpinProjectileView : ProjectileView
{
    [SerializeField, Tooltip("회전 속도(도/초). 720 = 초당 두 바퀴")] private float spinDegreesPerSecond = 720f;

    //Publics
    //경과 시간만큼 돈 각도(도). 앞으로 넘어가도록 오른쪽으로 던지면 음수(시계 방향), 왼쪽이면 양수
    public static float GetSpinAngle(Vector3 from, Vector3 to, float elapsed, float degreesPerSecond)
    {
        float sign = to.x >= from.x ? -1f : 1f;
        return sign * degreesPerSecond * elapsed;
    }

    //Privates
    protected override Quaternion GetRotation(Vector3 direction)
    {
        return Quaternion.Euler(0f, 0f, GetSpinAngle(LaunchFrom, LaunchTo, Elapsed, spinDegreesPerSecond));
    }
}
