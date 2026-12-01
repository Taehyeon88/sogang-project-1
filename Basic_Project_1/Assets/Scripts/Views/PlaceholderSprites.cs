using UnityEngine;

//임시 시각 자원 모음. 흰색 1×1 스프라이트, 내장 글꼴, 월드 텍스트 생성 헬퍼. 아트가 들어오면 SO의 Sprite로 대체되므로 여기만 임시로 둔다.
public static class PlaceholderSprites
{
    //세로 2 : 가로 1 (32×64px 환산, 1px = 0.01 단위)
    public static readonly Vector2 DefaultBodySize = new Vector2(0.32f, 0.64f);

    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                Texture2D texture = new(1, 1, TextureFormat.RGBA32, false);
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                white = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0f), 1f);
            }
            return white;
        }
    }

    private static Sprite white;

    //Publics
    public static TextMesh CreateText(Transform parent, string objectName, string text, float characterSize,
        Color color, int sortingOrder)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject textObject = new(objectName, typeof(TextMesh));
        textObject.transform.SetParent(parent, false);

        TextMesh textMesh = textObject.GetComponent<TextMesh>();
        textMesh.font = font;
        textMesh.text = text;
        textMesh.fontSize = 48;
        textMesh.characterSize = characterSize;
        textMesh.anchor = TextAnchor.LowerCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = color;

        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = font.material;
        renderer.sortingOrder = sortingOrder;
        return textMesh;
    }
}
