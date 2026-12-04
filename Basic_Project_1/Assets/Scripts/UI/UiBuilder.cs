using UnityEngine;
using UnityEngine.UI;

//코드로 만드는 UI 조각(레거시 Text·Image·Button)과 왼쪽 위 기준 배치 도우미. 아이템 메뉴·강화 창이 함께 쓴다.
public static class UiBuilder
{
    //Publics
    public static Text CreateText(string objectName, Transform parent, int fontSize, Color color, TextAnchor anchor)
    {
        GameObject textObject = new(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = anchor;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    public static Image CreateImage(string objectName, Transform parent, Color color, bool raycastTarget = false)
    {
        GameObject imageObject = new(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    //배경 Image + 가운데 글자의 버튼. 글자는 label로 돌려준다
    public static Button CreateButton(string objectName, Transform parent, Color color, int fontSize, Color textColor, out Text label)
    {
        Image image = CreateImage(objectName, parent, color, true);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        label = CreateText("Label", image.transform, fontSize, textColor, TextAnchor.MiddleCenter);
        Stretch((RectTransform)label.transform);
        return button;
    }

    //부모의 왼쪽 위에서 (x, y)만큼 떨어진 곳에 크기 (width, height)로 놓는다(y는 아래쪽이 +)
    public static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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
