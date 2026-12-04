using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//전투 창(기본 창). 인벤토리 버튼, "일시정지됨" 표시, 대기 슬롯 배지를 담당하며, 버튼 입력은 WindowSystem에 요청으로 전달한다.
public class BattleWindowUI : MonoBehaviour
{
    public bool IsPausedTextVisible => pausedText != null && pausedText.gameObject.activeSelf;
    public bool IsTrayBadgeVisible => trayBadgeText != null && trayBadgeText.gameObject.activeSelf;
    public string TrayBadgeMessage => trayBadgeText != null ? trayBadgeText.text : string.Empty;
    public Color TrayBadgeColor => trayBadgeText != null ? trayBadgeText.color : Color.clear;

    [SerializeField] private WindowSystem windowSystem;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Text pausedText;
    [SerializeField] private Text trayBadgeText;

    [Header("대기 배지 색")]
    [SerializeField] private Color normalBadgeColor = Color.white;
    [SerializeField] private Color warningBadgeColor = new Color(1f, 0.6f, 0.1f, 1f);

    private void OnEnable()
    {
        if (inventoryButton != null) inventoryButton.onClick.AddListener(OnInventoryButtonClicked);
        if (windowSystem != null)
        {
            windowSystem.OnInventoryWindowToggled += OnInventoryWindowToggled;
            OnInventoryWindowToggled(windowSystem.IsInventoryOpen);
        }

        if (inventory == null) return;

        inventory.OnTrayChanged += OnTrayChanged;
        if (inventory.TrayItems != null) OnTrayChanged(inventory.TrayItems);
    }

    private void OnDisable()
    {
        if (inventoryButton != null) inventoryButton.onClick.RemoveListener(OnInventoryButtonClicked);
        if (windowSystem != null) windowSystem.OnInventoryWindowToggled -= OnInventoryWindowToggled;
        if (inventory != null) inventory.OnTrayChanged -= OnTrayChanged;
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

    //대기 슬롯 사용 칸 수를 배지에 표시한다(0이면 숨김, 경고 수 이상이면 주황색)
    private void OnTrayChanged(IReadOnlyList<ItemInstance> slots)
    {
        if (trayBadgeText == null) return;

        int count = 0;
        foreach (ItemInstance item in slots)
        {
            if (item != null) count++;
        }

        trayBadgeText.gameObject.SetActive(count > 0);
        trayBadgeText.text = $"대기 {count}";
        trayBadgeText.color = count >= DataSystem.Instance.Balance.TrayWarningCount ? warningBadgeColor : normalBadgeColor;
    }
}
