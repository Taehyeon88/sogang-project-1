using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F12 ItemPopupUI 검증. 줄 종류별 색 태그, 머리말 희귀도 색·굵게, 고정 머리말, 표시/숨김, 고정 플래그를 확인한다.
public class ItemPopupUITests
{
    private readonly List<GameObject> created = new();
    private ItemPopupUI popup;
    private Text body;

    [SetUp]
    public void SetUp()
    {
        GameObject textObject = new("PopupText", typeof(RectTransform), typeof(Text));
        created.Add(textObject);
        body = textObject.GetComponent<Text>();

        GameObject popupObject = new("ItemPopupUITest", typeof(RectTransform));
        created.Add(popupObject);
        popup = popupObject.AddComponent<ItemPopupUI>();
        SerializedObject so = new(popup);
        so.FindProperty("bodyText").objectReferenceValue = body;
        so.ApplyModifiedPropertiesWithoutUndo();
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

    private static PopupContent Content(RarityType rarity = RarityType.COMMON, Color? headColor = null)
    {
        return new PopupContent(new List<PopupLine>
        {
            new(PopupLineType.HEAD, "활 · 일반 · 무기"),
            new(PopupLineType.POSITIVE, "인원 +2"),
            new(PopupLineType.NEGATIVE, "인원 -1"),
            new(PopupLineType.NEUTRAL, "효과 없음"),
            new(PopupLineType.RESULT, "인원 ×3"),
            new(PopupLineType.DESCRIPTION, "설명")
        }, rarity, headColor);
    }

    [Test]
    public void 줄_종류마다_다른_색_태그가_붙고_줄은_개행으로_이어진다()
    {
        string text = popup.Build(Content(), false);
        string[] lines = text.Split('\n');

        Assert.AreEqual(6, lines.Length);
        StringAssert.Contains("#4cff6a", lines[1]);
        StringAssert.Contains("#ff5a5a", lines[2]);
        StringAssert.Contains("#9a9a9a", lines[3]);
        StringAssert.Contains("#ffe680", lines[4]);
        StringAssert.Contains("#b8c4d8", lines[5]);
    }

    [Test]
    public void 머리말은_굵게_등급_색으로_표시된다()
    {
        string common = popup.Build(Content(RarityType.COMMON), false).Split('\n')[0];
        string epic = popup.Build(Content(RarityType.EPIC, Color.red), false).Split('\n')[0];

        StringAssert.Contains("<b>활 · 일반 · 무기</b>", common);
        StringAssert.Contains("#FFFFFF", common);
        StringAssert.Contains("#FF0000", epic);
    }

    [Test]
    public void 고정이면_머리말에_고정이_붙는다()
    {
        string pinned = popup.Build(Content(), true).Split('\n')[0];
        string normal = popup.Build(Content(), false).Split('\n')[0];

        StringAssert.Contains("(고정)", pinned);
        StringAssert.DoesNotContain("(고정)", normal);
    }

    [Test]
    public void Show는_내용을_채우고_표시하고_Hide는_숨긴다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f), true);

        Assert.IsTrue(popup.IsVisible);
        Assert.IsTrue(popup.IsPinned);
        StringAssert.Contains("인원 +2", popup.BodyText);

        popup.Hide();
        Assert.IsFalse(popup.IsVisible);
        Assert.IsFalse(popup.IsPinned);
    }
}
