using UnityEngine;
using UnityEngine.UI;

//인벤토리 창 루트(1차 창). 표시/숨김과 [부대] 버튼을 담당하며, 버튼 입력은 WindowSystem에 요청으로 전달한다.
public class InventoryWindowUI : MonoBehaviour
{
    public bool IsVisible => gameObject.activeSelf;

    [SerializeField] private WindowSystem windowSystem;
    [SerializeField] private Button squadButton;
    [SerializeField] private Button trayButton;

    private void OnEnable()
    {
        if (squadButton != null) squadButton.onClick.AddListener(OnSquadButtonClicked);
        if (trayButton != null) trayButton.onClick.AddListener(OnTrayButtonClicked);
    }

    private void OnDisable()
    {
        if (squadButton != null) squadButton.onClick.RemoveListener(OnSquadButtonClicked);
        if (trayButton != null) trayButton.onClick.RemoveListener(OnTrayButtonClicked);
    }

    //Publics
    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    //Privates
    private void OnSquadButtonClicked()
    {
        if (windowSystem != null) windowSystem.ToggleSquadPanel();
    }

    private void OnTrayButtonClicked()
    {
        if (windowSystem != null) windowSystem.ToggleTrayPanel();
    }
}
