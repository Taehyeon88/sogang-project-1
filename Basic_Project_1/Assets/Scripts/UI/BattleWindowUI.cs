using UnityEngine;
using UnityEngine.UI;

//전투 창(기본 창). 인벤토리 버튼과 "일시정지됨" 표시를 담당하며, 버튼 입력은 WindowSystem에 요청으로 전달한다.
public class BattleWindowUI : MonoBehaviour
{
    public bool IsPausedTextVisible => pausedText != null && pausedText.gameObject.activeSelf;

    [SerializeField] private WindowSystem windowSystem;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Text pausedText;

    private void OnEnable()
    {
        if (inventoryButton != null) inventoryButton.onClick.AddListener(OnInventoryButtonClicked);
        if (windowSystem == null) return;

        windowSystem.OnInventoryWindowToggled += OnInventoryWindowToggled;
        OnInventoryWindowToggled(windowSystem.IsInventoryOpen);
    }

    private void OnDisable()
    {
        if (inventoryButton != null) inventoryButton.onClick.RemoveListener(OnInventoryButtonClicked);
        if (windowSystem != null) windowSystem.OnInventoryWindowToggled -= OnInventoryWindowToggled;
    }

    //Privates
    private void OnInventoryButtonClicked()
    {
        if (windowSystem != null) windowSystem.ToggleInventory();
    }

    private void OnInventoryWindowToggled(bool open)
    {
        if (pausedText != null) pausedText.gameObject.SetActive(open);
    }
}
