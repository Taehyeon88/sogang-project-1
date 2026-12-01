using System;
using UnityEngine;
using UnityEngine.UI;

//확인 팝업. 메시지와 [확인]/[취소] 버튼을 보여 주고, 확인하면 전달받은 콜백을 호출한다. 열려 있는 동안 전체 화면 막이 뒤쪽 UI 입력을 가로챈다.
public class ConfirmPopupUI : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    public string Message => messageText != null ? messageText.text : string.Empty;

    [SerializeField] private Text messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private Action onConfirm;

    private void OnEnable()
    {
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
    }

    private void OnDisable()
    {
        if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
    }

    //Publics
    public void Show(string message, Action onConfirmed)
    {
        onConfirm = onConfirmed;
        if (messageText != null) messageText.text = message;

        IsOpen = true;
        gameObject.SetActive(true);
    }

    public void Confirm()
    {
        if (!IsOpen) return;

        Action callback = onConfirm;
        Close();
        callback?.Invoke();
    }

    public void Cancel()
    {
        if (!IsOpen) return;

        Close();
    }

    //Privates
    private void Close()
    {
        IsOpen = false;
        onConfirm = null;
        gameObject.SetActive(false);
    }
}
