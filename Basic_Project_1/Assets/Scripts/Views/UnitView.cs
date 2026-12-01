using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·색·스프라이트)로 몸체를 그린다. 스프라이트가 없으면 직업 색의 2:1 직사각형을 쓴다.
public class UnitView : CombatantView
{
    private static readonly Color hpColor = new Color(0.3f, 0.9f, 0.35f, 1f);

    public void Initialize(CombatActor actor, UnitClassSO unitClass, float groundY)
    {
        Build(actor, unitClass.ClassName, unitClass.BodyColor, unitClass.Sprite,
            PlaceholderSprites.DefaultBodySize, groundY, hpColor);
    }
}
