using System.Collections.Generic;
using UnityEngine;

//창 영역 자르기용 순수 함수. Unity 화면 좌표(왼쪽 아래 원점) 사각형을 창 좌표(왼쪽 위 원점) 정수 사각형으로 바꾸고, 여유를 더해 화면 안으로 자르며, 빈 사각형을 거른다.
public static class WindowRegionRule
{
    //Publics
    //화면 사각형 하나를 창 좌표로 바꾼다. 여유만큼 키운 뒤 화면 크기 안으로 자른다. 결과가 비면 false
    public static bool TryToWindowRect(Rect screenRect, int screenWidth, int screenHeight, float margin, out RectInt result)
    {
        int left = Mathf.Max(0, Mathf.FloorToInt(screenRect.xMin - margin));
        int right = Mathf.Min(screenWidth, Mathf.CeilToInt(screenRect.xMax + margin));
        int top = Mathf.Max(0, Mathf.FloorToInt(screenHeight - (screenRect.yMax + margin)));
        int bottom = Mathf.Min(screenHeight, Mathf.CeilToInt(screenHeight - (screenRect.yMin - margin)));

        result = new RectInt(left, top, right - left, bottom - top);
        return result.width > 0 && result.height > 0;
    }

    //사각형 여러 개를 창 좌표로 바꿔 빈 것을 뺀 목록을 만든다. 각 항목은 (화면 사각형, 여유)
    public static List<RectInt> Build(IReadOnlyList<(Rect rect, float margin)> screenRects, int screenWidth, int screenHeight)
    {
        List<RectInt> result = new List<RectInt>();
        for (int i = 0; i < screenRects.Count; i++)
        {
            if (TryToWindowRect(screenRects[i].rect, screenWidth, screenHeight, screenRects[i].margin, out RectInt window)) result.Add(window);
        }
        return result;
    }

    //RectTransform 월드 코너 4개(Screen Space Overlay 캔버스에서는 화면 픽셀)를 감싸는 화면 사각형
    public static Rect FromCorners(Vector3[] corners)
    {
        Vector2 min = corners[0];
        Vector2 max = corners[0];
        for (int i = 1; i < corners.Length; i++)
        {
            min = Vector2.Min(min, corners[i]);
            max = Vector2.Max(max, corners[i]);
        }
        return new Rect(min, max - min);
    }

    //두 목록이 같은 사각형을 같은 순서로 담고 있는지(변할 때만 다시 적용하기 위한 비교)
    public static bool AreSame(IReadOnlyList<RectInt> a, IReadOnlyList<RectInt> b)
    {
        if (a == null || b == null) return a == b;
        if (a.Count != b.Count) return false;

        for (int i = 0; i < a.Count; i++)
        {
            if (!a[i].Equals(b[i])) return false;
        }
        return true;
    }
}
