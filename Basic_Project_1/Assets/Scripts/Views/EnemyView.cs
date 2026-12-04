using UnityEngine;

//적(허수아비) 표시. 적 데이터(이름·스프라이트)로 몸체를 그린다. 크기·색은 스프라이트가 담당한다. 쓰러지면 몸체와 체력 바를 숨긴다.
public class EnemyView : CombatantView
{
    public EnemyDataSO Data { get; private set; }

    public void Initialize(CombatActor actor, EnemyDataSO data, float groundY)
    {
        Data = data;
        Build(actor, data.DisplayName, data.Sprite, groundY);
    }
}
