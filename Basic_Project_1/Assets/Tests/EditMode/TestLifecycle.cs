using System.Reflection;
using UnityEngine;

//테스트 전용 수명주기 헬퍼. EditMode에서는 OnEnable/OnDisable이 자동 호출되지 않으므로 리플렉션으로 호출해 구독·해제를 검증한다.
public static class TestLifecycle
{
    public static void Enable(MonoBehaviour behaviour)
    {
        Invoke(behaviour, "OnEnable");
    }

    public static void Disable(MonoBehaviour behaviour)
    {
        Invoke(behaviour, "OnDisable");
    }

    private static void Invoke(MonoBehaviour behaviour, string methodName)
    {
        MethodInfo method = behaviour.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        method?.Invoke(behaviour, null);
    }
}
