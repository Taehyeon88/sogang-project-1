using UnityEngine;

//팝업 위치 계산(순수 함수). 대상 사각형의 오른쪽 위에 붙이고, 화면 밖으로 나가면 왼쪽으로 뒤집거나 위로 올려 화면 안에 맞춘다. 화면 좌표는 y가 위로 증가한다.
public static class PopupPlacer
{
    //팝업의 왼쪽 위 모서리 좌표를 돌려준다(팝업은 그 점에서 오른쪽·아래로 펼쳐진다)
    public static Vector2 Place(Rect target, Vector2 popupSize, Vector2 screenSize, float margin)
    {
        float x = target.xMax + margin;
        if (x + popupSize.x > screenSize.x) x = target.xMin - margin - popupSize.x;
        x = Mathf.Clamp(x, 0f, Mathf.Max(0f, screenSize.x - popupSize.x));

        float top = target.yMax;
        if (top - popupSize.y < 0f) top = popupSize.y;
        top = Mathf.Min(top, screenSize.y);

        return new Vector2(x, top);
    }
}
