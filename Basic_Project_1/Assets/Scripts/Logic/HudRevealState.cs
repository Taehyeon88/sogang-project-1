//HUD 표시 상태 순수 클래스(F21). 보여야 하면 즉시 보이고, 보일 이유가 사라진 뒤 지연 시간이 지나야 숨긴다.
public class HudRevealState
{
    public bool IsVisible { get; private set; }

    private float hiddenTimer;

    public HudRevealState(bool initialVisible)
    {
        IsVisible = initialVisible;
    }

    //Publics
    public bool Update(bool wantVisible, float deltaTime, float hideDelay)
    {
        if (wantVisible)
        {
            IsVisible = true;
            hiddenTimer = 0f;
            return IsVisible;
        }

        hiddenTimer += deltaTime;
        if (hideDelay <= 0f || hiddenTimer >= hideDelay) IsVisible = false;
        return IsVisible;
    }
}
