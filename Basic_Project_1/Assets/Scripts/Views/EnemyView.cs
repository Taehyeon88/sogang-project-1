using UnityEngine;

//적(허수아비) 표시. 적 데이터(이름·색·크기·스프라이트)로 몸체를 그린다. 쓰러지면 몸체와 체력 바를 숨긴다.
public class EnemyView : CombatantView
{
    public EnemyDataSO Data { get; private set; }

    private static readonly Color hpColor = new Color(0.95f, 0.3f, 0.3f, 1f);

    public void Initialize(CombatActor actor, EnemyDataSO data, float groundY)
    {
        Data = data;
        Vector2 size = data.Size.sqrMagnitude > 0f ? data.Size : PlaceholderSprites.DefaultBodySize;
        Build(actor, data.DisplayName, data.BodyColor, data.Sprite, size, groundY, hpColor);
    }
}
