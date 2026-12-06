using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F12 ItemPopupUI 검증. 줄마다 Text 생성(빈 줄은 간격만), 제목 좌우 정렬·등급 색, 스탯 값 열, 숫자만 색칠, 설명 줄바꿈·투명도, 위에서부터 쌓기, 줄 재사용, 표시/숨김을 확인한다.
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

    //이미지 레이아웃 축약: 제목 / 빈 줄 / 스탯 / 부대원 / 설명
    private static PopupContent Content(RarityType rarity = RarityType.COMMON, Color? headColor = null)
    {
        return new PopupContent(new List<PopupLine>
        {
            new(PopupLineType.HEAD, "활", PopupLineStyle.TITLE, "일반", PopupLineType.HEAD),
            new(PopupLineType.INFO, string.Empty, PopupLineStyle.SPACER),
            new(PopupLineType.INFO, "공격력", PopupLineStyle.STAT, "40", PopupLineType.POSITIVE, "(30)"),
            new(PopupLineType.INFO, "부대원 ", PopupLineStyle.BODY, "3", PopupLineType.POSITIVE, "명 활성화"),
            new(PopupLineType.DESCRIPTION, "설명", PopupLineStyle.DESCRIPTION)
        }, rarity, headColor);
    }

    private Text[] ActiveTexts()
    {
        return popup.GetComponentsInChildren<Text>(false);
    }

    private Text TextContaining(string part)
    {
        foreach (Text text in ActiveTexts())
        {
            if (text.text.Contains(part)) return text;
        }
        Assert.Fail($"'{part}' 글 없음");
        return null;
    }

    [Test]
    public void 줄마다_Text가_생기고_빈_줄은_Text_없이_간격만_둔다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        //제목(왼쪽·오른쪽) + 스탯(이름·값) + 부대원 + 설명
        Assert.AreEqual(6, ActiveTexts().Length);
        Assert.IsFalse(body.gameObject.activeSelf);
    }

    [Test]
    public void 제목은_굵게_등급은_오른쪽_정렬로_등급_색이다()
    {
        popup.Show(Content(RarityType.EPIC, Color.red), new Rect(0f, 0f, 10f, 10f));

        Text left = TextContaining("<b>활</b>");
        Text right = TextContaining("일반");
        Assert.AreEqual(TextAnchor.UpperLeft, left.alignment);
        Assert.AreEqual(TextAnchor.UpperRight, right.alignment);
        StringAssert.Contains("#FF0000", right.text);
        Assert.Greater(left.fontSize, TextContaining("공격력").fontSize);
    }

    [Test]
    public void 스탯_값은_값_열에_값_색과_기본값으로_나온다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        Text label = TextContaining("공격력");
        Text value = TextContaining("40");
        Assert.Greater(value.rectTransform.anchoredPosition.x, label.rectTransform.anchoredPosition.x);
        Assert.AreEqual(label.rectTransform.anchoredPosition.y, value.rectTransform.anchoredPosition.y, 0.001f);
        StringAssert.Contains("<color=#4cff6a>40</color>", value.text);
        StringAssert.Contains("(30)", value.text);
    }

    [Test]
    public void 본문_값은_같은_줄_안에서_숫자만_색칠한다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        StringAssert.Contains("부대원 <color=#4cff6a>3</color>명 활성화", TextContaining("부대원").text);
    }

    [Test]
    public void 설명은_줄바꿈되고_투명도가_적용된다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        Text description = TextContaining("설명");
        Assert.AreEqual(HorizontalWrapMode.Wrap, description.horizontalOverflow);
        StringAssert.Contains("#B8C4D8BF", description.text);
    }

    [Test]
    public void 줄은_위에서부터_쌓이고_팝업_높이에_반영된다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        float titleY = TextContaining("<b>활</b>").rectTransform.anchoredPosition.y;
        float statY = TextContaining("공격력").rectTransform.anchoredPosition.y;
        float descriptionY = TextContaining("설명").rectTransform.anchoredPosition.y;
        Assert.Greater(titleY, statY);
        Assert.Greater(statY, descriptionY);
        Assert.Greater(((RectTransform)popup.transform).sizeDelta.y, -descriptionY);
    }

    [Test]
    public void 다시_그리면_만든_줄을_재사용하고_남는_줄은_숨긴다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));
        int created = popup.GetComponentsInChildren<Text>(true).Length;

        PopupContent shorter = new(new List<PopupLine> { new(PopupLineType.HEAD, "검", PopupLineStyle.TITLE, "희귀", PopupLineType.HEAD) });
        popup.Show(shorter, new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(created, popup.GetComponentsInChildren<Text>(true).Length);
        Assert.AreEqual(2, ActiveTexts().Length);
    }

    private static PopupContent RelicContent()
    {
        PopupMiniCell[] cells =
        {
            new(new Vector2Int(0, 0), PopupMiniCellType.RELIC, 0, true),
            new(new Vector2Int(1, 0), PopupMiniCellType.PLUS, 1, true),
            new(new Vector2Int(1, 1), PopupMiniCellType.MINUS, -2, false)
        };
        return new PopupContent(new List<PopupLine>
        {
            new(PopupLineType.HEAD, "양육", PopupLineStyle.TITLE, "일반", PopupLineType.HEAD),
            new(PopupLineType.INFO, string.Empty, PopupLineStyle.MINI_GRID),
            new(PopupLineType.NEGATIVE, "벽에 닿아야 발동", PopupLineStyle.CONDITION),
            new(PopupLineType.NEGATIVE, "회전하면 무효", PopupLineStyle.CONDITION)
        }, RarityType.COMMON, null, new PopupMiniGrid(2, 2, cells));
    }

    [Test]
    public void 유물은_미니_격자_칸과_조건_띠를_내용만큼_그린다()
    {
        popup.Show(RelicContent(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(3, popup.MiniCellCount);
        Assert.AreEqual(2, popup.ConditionStripCount);
        StringAssert.Contains("회전하면 무효", TextContaining("회전하면 무효").text);
        Assert.IsNotNull(TextContaining("−2"));
    }

    [Test]
    public void 유물을_다시_그리면_미니_격자와_조건_띠_풀을_재사용하고_남는_것은_숨긴다()
    {
        popup.Show(RelicContent(), new Rect(0f, 0f, 10f, 10f));
        int created = popup.GetComponentsInChildren<Image>(true).Length;

        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(created, popup.GetComponentsInChildren<Image>(true).Length);
        Assert.AreEqual(0, popup.MiniCellCount);
        Assert.AreEqual(0, popup.ConditionStripCount);
        Assert.AreEqual(0, popup.GetComponentsInChildren<Image>(false).Length);

        popup.Show(RelicContent(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(created, popup.GetComponentsInChildren<Image>(true).Length);
        Assert.AreEqual(3, popup.MiniCellCount);
    }

    private static PopupContent WeaponContent()
    {
        return new PopupContent(new List<PopupLine>
        {
            new(PopupLineType.HEAD, "활", PopupLineStyle.TITLE, "일반", PopupLineType.HEAD)
        }, RarityType.COMMON, null, null, new List<PopupSideNote>
        {
            new("가로 배치", "넓게 쏜다\n두 줄", true),
            new("세로 배치", "멀리 쏜다", false)
        });
    }

    [Test]
    public void 무기는_보조_상자를_노트_수만큼_제목_순서와_활성_색으로_그린다()
    {
        popup.Show(WeaponContent(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(2, popup.SideNoteCount);
        Assert.AreEqual("가로 배치", popup.GetSideNoteTitle(0));
        Assert.AreEqual("세로 배치", popup.GetSideNoteTitle(1));
        Assert.IsTrue(ColorUtility.TryParseHtmlString("#A08658", out Color activeTitle));
        Assert.IsTrue(ColorUtility.TryParseHtmlString("#B8B0A2", out Color activeBody));
        Assert.IsTrue(ColorUtility.TryParseHtmlString("#9a9a9a", out Color neutral));
        (Color title, Color bodyColor) first = popup.GetSideNoteColors(0);
        (Color title, Color bodyColor) second = popup.GetSideNoteColors(1);
        Assert.AreEqual(activeTitle, first.title);
        Assert.AreEqual(activeBody, first.bodyColor);
        Assert.AreEqual(neutral, second.title);
        Assert.AreEqual(neutral, second.bodyColor);
    }

    [Test]
    public void 노트가_없으면_보조_상자가_없다()
    {
        popup.Show(RelicContent(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(0, popup.SideNoteCount);
    }

    [Test]
    public void 상자를_띄운_뒤_노트_없이_다시_그리면_남는_상자를_숨긴다()
    {
        popup.Show(WeaponContent(), new Rect(0f, 0f, 10f, 10f));
        int created = popup.GetComponentsInChildren<Image>(true).Length;

        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        Assert.AreEqual(0, popup.SideNoteCount);
        Assert.AreEqual(created, popup.GetComponentsInChildren<Image>(true).Length);
        Assert.AreEqual(0, popup.GetComponentsInChildren<Image>(false).Length);
    }

    [Test]
    public void Show는_내용을_채우고_표시하고_Hide는_숨긴다()
    {
        popup.Show(Content(), new Rect(0f, 0f, 10f, 10f));

        Assert.IsTrue(popup.IsVisible);
        StringAssert.Contains("부대원 3명 활성화", popup.BodyText);
        StringAssert.Contains("공격력 40(30)", popup.BodyText);

        popup.Hide();
        Assert.IsFalse(popup.IsVisible);
    }
}
