using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//설정 창과 해상도 계산 검증. 창 열기·닫기 토글, 작은 해상도 크기 계산, 해상도 선택 라벨 색, 항상 위 토글 전달·라벨 색(StageHudUITests에서 옮김), 사운드 볼륨 슬라이더·백그라운드 토글 라벨 색을 확인한다(실제 창 크기 변경은 빌드에서만 확인 가능).
public class SettingsWindowUITests
{
    private readonly List<GameObject> created = new();
    private SettingsWindowUI window;
    private Button topmostButton;
    private TopmostSystem topmost;
    private ResolutionSystem resolution;
    private SfxSystem sfx;
    private Slider volumeSlider;
    private Button backgroundButton;
    private float savedListenerVolume;

    private static readonly Color ON = new Color(0.6275f, 0.5255f, 0.3451f, 1f);
    private static readonly Color OFF = new Color(0.4902f, 0.4549f, 0.4f, 1f);

    [SetUp]
    public void SetUp()
    {
        savedListenerVolume = AudioListener.volume;
    }

    [TearDown]
    public void TearDown()
    {
        AudioListener.volume = savedListenerVolume;
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    private T Make<T>(string name) where T : Component
    {
        GameObject go = new(name, typeof(RectTransform), typeof(T));
        created.Add(go);
        return go.GetComponent<T>();
    }

    private void Setup(bool withTopmost, bool withResolution, bool withSfx = false)
    {
        sfx = withSfx ? Make<SfxSystem>("SfxSystem") : null;
        volumeSlider = Make<Slider>("VolumeSlider");
        backgroundButton = Make<Button>("Background");
        topmost = withTopmost ? Make<TopmostSystem>("TopmostSystem") : null;
        resolution = withResolution ? Make<ResolutionSystem>("ResolutionSystem") : null;
        topmostButton = Make<Button>("Topmost");

        GameObject windowObject = new("SettingsWindow", typeof(RectTransform));
        created.Add(windowObject);
        windowObject.SetActive(false);
        window = windowObject.AddComponent<SettingsWindowUI>();

        SerializedObject so = new(window);
        so.FindProperty("resolution").objectReferenceValue = resolution;
        so.FindProperty("topmost").objectReferenceValue = topmost;
        so.FindProperty("fullResButton").objectReferenceValue = Make<Button>("FullRes");
        so.FindProperty("fullResLabel").objectReferenceValue = Make<Text>("FullResLabel");
        so.FindProperty("halfResButton").objectReferenceValue = Make<Button>("HalfRes");
        so.FindProperty("halfResLabel").objectReferenceValue = Make<Text>("HalfResLabel");
        so.FindProperty("topmostButton").objectReferenceValue = topmostButton;
        so.FindProperty("topmostLabel").objectReferenceValue = Make<Text>("TopmostLabel");
        so.FindProperty("sfx").objectReferenceValue = sfx;
        so.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
        so.FindProperty("backgroundButton").objectReferenceValue = backgroundButton;
        so.FindProperty("backgroundLabel").objectReferenceValue = Make<Text>("BackgroundLabel");
        so.ApplyModifiedPropertiesWithoutUndo();
        TestLifecycle.Enable(window);
    }

    [Test]
    public void 토글하면_열리고_다시_토글하면_닫힌다()
    {
        Setup(true, true);

        window.Toggle();
        Assert.IsTrue(window.IsOpen);
        window.Toggle();
        Assert.IsFalse(window.IsOpen);
    }

    [Test]
    public void 작은_해상도는_기본_해상도의_4분의_3이다()
    {
        Setup(false, true);

        Assert.AreEqual(new Vector2Int(1280, 720), resolution.GetSize(false));
        Assert.AreEqual(new Vector2Int(960, 540), resolution.GetSize(true));
    }

    [Test]
    public void 기본_해상도면_1280_선택지만_켜짐_색이다()
    {
        Setup(false, true);

        Assert.AreEqual(ON, window.FullResLabelColor);
        Assert.AreEqual(OFF, window.HalfResLabelColor);
    }

    [Test]
    public void 항상_위_버튼을_누르면_토글되고_라벨_색이_따라간다()
    {
        Setup(true, true);
        bool before = topmost.IsTopmost;
        Color beforeColor = window.TopmostLabelColor;

        topmostButton.onClick.Invoke();

        Assert.AreEqual(!before, topmost.IsTopmost);
        Assert.AreNotEqual(beforeColor, window.TopmostLabelColor);

        topmostButton.onClick.Invoke();

        Assert.AreEqual(before, topmost.IsTopmost);
        Assert.AreEqual(beforeColor, window.TopmostLabelColor);
    }

    [Test]
    public void 슬라이더를_움직이면_볼륨이_바뀐다()
    {
        Setup(false, false, true);

        volumeSlider.value = 0.3f;

        Assert.AreEqual(0.3f, sfx.Volume, 0.0001f);
    }

    [Test]
    public void 볼륨이_다른_곳에서_바뀌면_슬라이더가_따라가고_다시_알리지_않는다()
    {
        Setup(false, false, true);
        int changes = 0;
        sfx.OnVolumeChanged += _ => changes++;

        sfx.SetVolume(0.6f);

        Assert.AreEqual(0.6f, volumeSlider.value, 0.0001f);
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void Refresh하면_슬라이더가_현재_볼륨으로_맞춰진다()
    {
        Setup(false, false, true);
        sfx.SetVolume(0.2f);
        volumeSlider.SetValueWithoutNotify(0.9f);

        window.Refresh();

        Assert.AreEqual(0.2f, volumeSlider.value, 0.0001f);
    }

    [Test]
    public void 백그라운드_버튼을_누르면_토글되고_라벨_색이_따라간다()
    {
        Setup(false, false, true);
        Assert.IsTrue(sfx.IsBackgroundOn);
        Assert.AreEqual(ON, window.BackgroundLabelColor);

        backgroundButton.onClick.Invoke();

        Assert.IsFalse(sfx.IsBackgroundOn);
        Assert.AreEqual(OFF, window.BackgroundLabelColor);

        backgroundButton.onClick.Invoke();

        Assert.IsTrue(sfx.IsBackgroundOn);
        Assert.AreEqual(ON, window.BackgroundLabelColor);
    }

    [Test]
    public void 참조가_없어도_예외_없이_동작한다()
    {
        Assert.DoesNotThrow(() =>
        {
            Setup(false, false);
            topmostButton.onClick.Invoke();
            backgroundButton.onClick.Invoke();
            volumeSlider.value = 0.5f;
            window.Refresh();
            TestLifecycle.Disable(window);
        });
    }
}
