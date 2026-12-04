using UnityEngine;

//UI 공용 도우미. 왼쪽 위 기준 배치와 화면 좌표 판정(이벤트 카메라 포함)을 대기·부대 패널, 아이템 메뉴, 강화 창이 함께 쓴다.
public static class UiBuilder
{
    //Publics
    //부모의 왼쪽 위에서 (x, y)만큼 떨어진 곳에 크기 (width, height)로 놓는다(y는 아래쪽이 +)
    public static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static Camera GetEventCamera(Component component)
    {
        Canvas canvas = component.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.rootCanvas.worldCamera;
    }

    public static bool Contains(Component component, Vector2 screenPoint)
    {
        return component != null && component.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint((RectTransform)component.transform, screenPoint, GetEventCamera(component));
    }
}
