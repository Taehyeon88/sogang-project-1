using UnityEngine;

//HUD 자동 숨김(F21) 판정 순수 함수. 커서가 (여유를 더한) 영역 안인지 판단한다(Unity 화면 좌표: 아래가 0).
public static class HudRevealRule
{
    //Publics
    public static bool IsInArea(bool cursorInWindow, Vector2 cursor, Rect area, float margin)
    {
        if (!cursorInWindow) return false;
        return cursor.x >= area.xMin - margin && cursor.x <= area.xMax + margin
            && cursor.y >= area.yMin - margin && cursor.y <= area.yMax + margin;
    }
}
