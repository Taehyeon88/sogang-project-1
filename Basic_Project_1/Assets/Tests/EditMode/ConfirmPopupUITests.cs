using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//F10b ConfirmPopupUI 검증. 열기·메시지, 확인(콜백 후 닫힘)·취소(콜백 없음), 버튼 연결, 비활성화 시 리스너 해제를 확인한다.
public class ConfirmPopupUITests
{
    private readonly List<GameObject> created = new();
    private ConfirmPopupUI popup;
    private Text message;
    private Button confirmButton;
    private Button cancelButton;

    [SetUp]
    public void SetUp()
    {
        GameObject messageObject = new("Message", typeof(RectTransform), typeof(Text));
        GameObject confirmObject = new("Confirm", typeof(RectTransform), typeof(Image), typeof(Button));
        GameObject cancelObject = new("Cancel", typeof(RectTransform), typeof(Image), typeof(Button));
        created.Add(messageObject);
        created.Add(confirmObject);
        created.Add(cancelObject);
        message = messageObject.GetComponent<Text>();
        confirmButton = confirmObject.GetComponent<Button>();
        cancelButton = cancelObject.GetComponent<Button>();

        GameObject popupObject = new("PopupForTest");
        created.Add(popupObject);
        popup = popupObject.AddComponent<ConfirmPopupUI>();
        SerializedObject so = new(popup);
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("confirmButton").objectReferenceValue = confirmButton;
        so.FindProperty("cancelButton").objectReferenceValue = cancelButton;
        so.ApplyModifiedPropertiesWithoutUndo();
        popupObject.SetActive(false);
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
    public void Show는_메시지를_표시하고_열린다()
    {
        popup.Show("활을 버릴까요?", null);

        Assert.IsTrue(popup.IsOpen);
        Assert.IsTrue(popup.gameObject.activeSelf);
        Assert.AreEqual("활을 버릴까요?", message.text);
        Assert.AreEqual("활을 버릴까요?", popup.Message);
    }

    [Test]
    public void Confirm은_콜백을_한_번_호출하고_닫는다()
    {
        int called = 0;
        popup.Show("?", () => called++);

        popup.Confirm();
        popup.Confirm();

        Assert.AreEqual(1, called);
        Assert.IsFalse(popup.IsOpen);
        Assert.IsFalse(popup.gameObject.activeSelf);
    }

    [Test]
    public void Cancel은_콜백_없이_닫는다()
    {
        int called = 0;
        popup.Show("?", () => called++);

        popup.Cancel();

        Assert.AreEqual(0, called);
        Assert.IsFalse(popup.IsOpen);
    }

    [Test]
    public void 열려_있지_않으면_Confirm과_Cancel은_무시된다()
    {
        Assert.DoesNotThrow(() => popup.Confirm());
        Assert.DoesNotThrow(() => popup.Cancel());
        Assert.IsFalse(popup.IsOpen);
    }

    [Test]
    public void 버튼_클릭이_확인과_취소로_연결된다()
    {
        TestLifecycle.Enable(popup);
        int called = 0;

        popup.Show("?", () => called++);
        confirmButton.onClick.Invoke();
        Assert.AreEqual(1, called);
        Assert.IsFalse(popup.IsOpen);

        popup.Show("?", () => called++);
        cancelButton.onClick.Invoke();
        Assert.AreEqual(1, called);
        Assert.IsFalse(popup.IsOpen);
    }

    [Test]
    public void 비활성화하면_버튼_리스너가_해제된다()
    {
        TestLifecycle.Enable(popup);
        int called = 0;
        popup.Show("?", () => called++);
        TestLifecycle.Disable(popup);

        confirmButton.onClick.Invoke();

        Assert.AreEqual(0, called);
        Assert.IsTrue(popup.IsOpen);
    }
}
