using UnityEngine;

//팝업 위치 계산(순수 함수). Place는 대상 사각형의 오른쪽 위에 붙이고 화면 밖으로 나가면 왼쪽으로 뒤집거나 위로 올려 화면 안에 맞추며, PlaceBelow는 대상 아래에 붙이고 자리가 없으면 위로 뒤집는다. 화면 좌표는 y가 위로 증가한다.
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

    //대상 사각형 바로 아래에 붙이는 위치(팝업 왼쪽 위 모서리). 아래에 자리가 없으면 대상 위로 뒤집고, x는 화면 안으로 맞춘다
    public static Vector2 PlaceBelow(Rect target, Vector2 popupSize, Vector2 screenSize, float margin)
    {
        float x = Mathf.Clamp(target.xMin, 0f, Mathf.Max(0f, screenSize.x - popupSize.x));

        float top = target.yMin - margin;
        if (top - popupSize.y < 0f) top = target.yMax + margin + popupSize.y;
        top = Mathf.Min(top, screenSize.y);

        return new Vector2(x, top);
    }

    //보조 상자 열의 왼쪽 x를 돌려준다. 대상에서 먼 쪽(팝업이 대상 오른쪽이면 팝업 오른쪽)에 붙이고, 화면 밖이면 반대쪽에 붙인다. 양쪽 다 넘치면 먼 쪽을 쓴다.
    public static float PlaceSide(Rect popup, Rect target, float sideWidth, float gap, float screenWidth)
    {
        float right = popup.xMax + gap;
        float left = popup.xMin - gap - sideWidth;
        bool farIsRight = popup.center.x >= target.center.x;

        float preferred = farIsRight ? right : left;
        float opposite = farIsRight ? left : right;
        bool preferredFits = preferred >= 0f && preferred + sideWidth <= screenWidth;
        bool oppositeFits = opposite >= 0f && opposite + sideWidth <= screenWidth;
        return !preferredFits && oppositeFits ? opposite : preferred;
    }
}
