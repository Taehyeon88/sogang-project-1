using UnityEngine;

//툴팁 위치 계산기(순수 함수). 화면 좌표(왼쪽 아래 원점, y 위로 증가)에서 칸 오른쪽에 붙이고 위쪽을 칸 윗변보다 gap만큼 아래에 맞춘다.
//오른쪽 끝을 넘으면 칸 왼쪽으로, 아래 끝을 넘으면 칸 아래변보다 gap만큼 위에 아래쪽을 맞추는 위쪽으로 뒤집고, 마지막으로 화면 안에 가둔다.
public static class TooltipPlacer
{
    //Publics
    //툴팁 사각형(왼쪽 아래 기준 위치)을 돌려준다
    public static Rect Place(Rect cellRect, Vector2 tooltipSize, Vector2 screenSize, float gap)
    {
        float x = cellRect.xMax + gap;
        if (x + tooltipSize.x > screenSize.x) x = cellRect.xMin - gap - tooltipSize.x;

        float y = cellRect.yMax - gap - tooltipSize.y;
        if (y < 0f) y = cellRect.yMin + gap;

        x = Mathf.Clamp(x, 0f, Mathf.Max(0f, screenSize.x - tooltipSize.x));
        y = Mathf.Clamp(y, 0f, Mathf.Max(0f, screenSize.y - tooltipSize.y));
        return new Rect(x, y, tooltipSize.x, tooltipSize.y);
    }
}
