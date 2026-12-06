using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//DamageTextCreator 검증. 띄우면 활성·루트 하위에 숫자·색·위치가 맞게 뜨고, 연출 시간이 지나면 비활성으로 풀에 반납되며, 다시 띄우면 같은 인스턴스가 불투명하게 재사용됨을 확인한다.
public class DamageTextCreatorTests
{
    private const float delta = 0.001f;

    private readonly List<GameObject> created = new();
    private DamageTextCreator creator;

    [SetUp]
    public void SetUp()
    {
        creator = TestCreators.DamageText(created);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    [Test]
    public void 띄우면_활성_상태로_루트_아래에_숫자와_색과_위치가_맞게_뜬다()
    {
        DamageTextView view = creator.Show(new Vector3(2f, 1f, 0f), 37, Color.red);

        Assert.IsTrue(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "DamageTexts"), view.transform.parent);
        Assert.AreEqual("37", view.Text);
        Assert.AreEqual(Color.red, view.TextColor);
        Assert.AreEqual(new Vector3(2f, 1f, 0f), view.transform.position);
        Assert.IsTrue(view.IsPlaying);
    }

    [Test]
    public void 치명타는_굵은_글씨에_외곽선을_두르고_일반은_외곽선이_없다()
    {
        DamageTextView crit = creator.Show(Vector3.zero, 88, Color.red, true);
        Assert.IsTrue(crit.IsOutlined);
        TextMesh outline = crit.transform.Find("Outline0").GetComponent<TextMesh>();
        Assert.AreEqual("88", outline.text);
        Assert.AreEqual(FontStyle.Bold, outline.fontStyle);

        crit.Tick(10f);
        DamageTextView normal = creator.Show(Vector3.zero, 5, Color.white);

        Assert.AreSame(crit, normal);
        Assert.IsFalse(normal.IsOutlined);
    }

    [Test]
    public void 시간이_지나면_위로_떠오르며_옅어진다()
    {
        DamageTextView view = creator.Show(Vector3.zero, 5, Color.white);

        view.Tick(0.3f);

        Assert.Greater(view.transform.position.y, 0f);
        Assert.Less(view.TextColor.a, 1f);
        Assert.IsTrue(view.IsPlaying);
    }

    [Test]
    public void 연출이_끝나면_비활성으로_풀에_반납된다()
    {
        DamageTextView view = creator.Show(Vector3.zero, 5, Color.white);

        view.Tick(10f);

        Assert.IsFalse(view.IsPlaying);
        Assert.IsFalse(view.gameObject.activeSelf);
        Assert.AreSame(TestCreators.Root(creator, "Pool"), view.transform.parent);
    }

    [Test]
    public void 반납된_숫자는_재사용되고_다시_불투명하게_시작한다()
    {
        DamageTextView first = creator.Show(Vector3.zero, 5, Color.white);
        first.Tick(10f);

        DamageTextView second = creator.Show(new Vector3(1f, 0f, 0f), 9, Color.yellow);

        Assert.AreSame(first, second);
        Assert.IsTrue(second.gameObject.activeSelf);
        Assert.AreEqual("9", second.Text);
        Assert.AreEqual(1f, second.TextColor.a, delta);
        Assert.AreEqual(1f, second.transform.position.x, delta);
    }

    [Test]
    public void 연출_중에는_새_인스턴스를_만든다()
    {
        DamageTextView first = creator.Show(Vector3.zero, 5, Color.white);
        DamageTextView second = creator.Show(Vector3.zero, 6, Color.white);

        Assert.AreNotSame(first, second);
    }
}
