using UnityEditor;
using UnityEngine;

//칸 해금 스프라이트 임포트 설정 에디터 도구. Assets/Art/UI/CellUnlock의 @2x PNG를 Sprite로 바꾸고 9-slice 테두리를 가이드 표대로(1x 값 × 2) 지정한다. 다시 실행해도 같은 결과(GUID 유지).
//메뉴: Tools/칸 해금 스프라이트 임포트 설정
public static class CellUnlockSpriteImporter
{
    private const string FOLDER = "Assets/Art/UI/CellUnlock";
    private const float PIXELS_PER_UNIT = 100f;

    //(파일 이름, 9-slice 테두리 px). 테두리 0 = 9-slice 아님. 가이드 1x 값(팝업 15·아이콘 칸 14·나머지 2) × 2
    private static readonly (string name, int border)[] SPRITES =
    {
        ("popup_frame@2x", 30),
        ("icon_slot_frame@2x", 28),
        ("cost_pill@2x", 4),
        ("btn_yes@2x", 4),
        ("btn_yes_hover@2x", 4),
        ("btn_no@2x", 4),
        ("btn_no_hover@2x", 4),
        ("tooltip_frame_poor@2x", 4),
        ("btn_close@2x", 0),
        ("btn_close_hover@2x", 0),
        ("popup_title_line@2x", 0),
        ("icon_lock_open@2x", 0),
        ("icon_relic_128@2x", 0),
        ("icon_relic_32@2x", 0),
        ("icon_relic_small_20@2x", 0),
        ("cell_unlock_flash@2x", 0),
    };

    [MenuItem("Tools/칸 해금 스프라이트 임포트 설정")]
    public static void Apply()
    {
        int applied = 0;
        foreach ((string name, int border) in SPRITES)
        {
            string path = $"{FOLDER}/{name}.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                Debug.LogWarning($"[CellUnlockSpriteImporter] 파일을 찾지 못함: {path}");
                continue;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
            applied++;
        }

        Debug.Log($"[CellUnlockSpriteImporter] {applied}/{SPRITES.Length}개 스프라이트 설정 완료");
    }
}
