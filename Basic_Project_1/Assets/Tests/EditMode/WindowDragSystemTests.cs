using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

//WindowDragSystem 검증. 바닥 영역 안을 눌렀을 때만 창 끌기를 시작할 수 있고, UI 위·바닥 밖·참조 누락이면 시작하지 않는지 확인한다(에디터에서 NativeWindow는 창을 옮기지 않는다).
public class WindowDragSystemTests
{
    private readonly List<Object> created = new();
    private WindowDragSystem system;
    private Camera camera;

    [SetUp]
    public void SetUp()
    {
        GameObject cameraObject = Track(new GameObject("DragTestCamera"));
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.aspect = 16f / 9f;
        camera.pixelRect = new Rect(0f, 0f, 1920f, 1080f);

        //바닥: 화면 아래쪽 가로 24 × 세로 2 (y −5.6 ~ −3.6)
        Texture2D texture = new(4, 4);
        created.Add(texture);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        created.Add(sprite);
        GameObject ground = Track(new GameObject("DragTestGround"));
        ground.transform.position = new Vector3(0f, -4.6f, 0f);
        ground.transform.localScale = new Vector3(24f, 2f, 1f);
        SpriteRenderer area = ground.AddComponent<SpriteRenderer>();
        area.sprite = sprite;

        system = Track(new GameObject("WindowDragSystem")).AddComponent<WindowDragSystem>();
        SerializedObject so = new(system);
        so.FindProperty("dragArea").objectReferenceValue = area;
        so.FindProperty("worldCamera").objectReferenceValue = camera;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object item in created)
        {
            if (item != null) Object.DestroyImmediate(item);
        }
        created.Clear();
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private Vector2 ScreenOf(float worldX, float worldY)
    {
        Vector3 screen = camera.WorldToScreenPoint(new Vector3(worldX, worldY, 0f));
        return new Vector2(screen.x, screen.y);
    }

    [Test]
    public void 바닥_안을_누르면_끌기를_시작할_수_있다()
    {
        Assert.IsTrue(system.CanStartDrag(ScreenOf(0f, -4.6f), false));
    }

    [Test]
    public void 바닥_위쪽_하늘을_누르면_시작하지_않는다()
    {
        Assert.IsFalse(system.CanStartDrag(ScreenOf(0f, 0f), false));
    }

    [Test]
    public void UI_위면_바닥_안이어도_시작하지_않는다()
    {
        Assert.IsFalse(system.CanStartDrag(ScreenOf(0f, -4.6f), true));
    }

    [Test]
    public void 바닥_참조가_없으면_시작하지_않는다()
    {
        SerializedObject so = new(system);
        so.FindProperty("dragArea").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();

        Assert.IsFalse(system.CanStartDrag(ScreenOf(0f, -4.6f), false));
    }

    [Test]
    public void 바닥_아래가_화면_아래를_넘으면_위로_밀어_올린다()
    {
        //모니터 아래 1080(작업 표시줄 포함), 창 높이 720, 바닥 아래 투명 여백 13 → 위쪽 y 최대 373
        Assert.AreEqual(373, WindowDragSystem.ClampAboveMonitorBottom(400, 720, 1080, 13));
    }

    [Test]
    public void 바닥_아래_여백은_창_높이_비율로_계산한다()
    {
        //SetUp 바닥 아래 변 −5.6은 카메라 아래(−5.4)보다 낮아 여백 0
        Assert.AreEqual(0, system.GetGroundBottomMargin(720));

        GameObject ground = GameObject.Find("DragTestGround");
        ground.transform.position = new Vector3(0f, -4.2f, 0f); //아래 변 −5.2 → 카메라 아래에서 0.2 / 10.8 × 720 = 13.3
        Assert.AreEqual(13, system.GetGroundBottomMargin(720));
        Assert.AreEqual(7, system.GetGroundBottomMargin(360));
    }

    [Test]
    public void 화면_안이면_위치를_그대로_둔다()
    {
        Assert.AreEqual(100, WindowDragSystem.ClampAboveMonitorBottom(100, 720, 1080, 13));
        Assert.AreEqual(373, WindowDragSystem.ClampAboveMonitorBottom(373, 720, 1080, 13));
    }
}
