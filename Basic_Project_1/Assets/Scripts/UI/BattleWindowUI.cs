using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//전투 창(기본 창). 인벤토리 버튼과 대기 슬롯 배지를 담당하며, 버튼 입력은 WindowSystem에 요청으로 전달한다.
public class BattleWindowUI : MonoBehaviour
{
    public bool IsTrayBadgeVisible => trayBadgeText != null && trayBadgeText.gameObject.activeSelf;
    public string TrayBadgeMessage => trayBadgeText != null ? trayBadgeText.text : string.Empty;
    public Color TrayBadgeColor => trayBadgeText != null ? trayBadgeText.color : Color.clear;

    [SerializeField] private WindowSystem windowSystem;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Text trayBadgeText;

    [Header("대기 배지 색")]
    [SerializeField] private Color normalBadgeColor = Color.white;
    [SerializeField] private Color warningBadgeColor = new Color(1f, 0.6f, 0.1f, 1f);

    private void OnEnable()
    {
        if (inventoryButton != null) inventoryButton.onClick.AddListener(OnInventoryButtonClicked);

        if (inventory == null) return;

        inventory.OnTrayChanged += OnTrayChanged;
        if (inventory.TrayItems != null) OnTrayChanged(inventory.TrayItems);
    }

    private void OnDisable()
    {
        if (inventoryButton != null) inventoryButton.onClick.RemoveListener(OnInventoryButtonClicked);
        if (inventory != null) inventory.OnTrayChanged -= OnTrayChanged;
    }

    //Publics
    //인벤토리 버튼의 화면 사각형(회수 점이 날아갈 곳). 버튼이 없으면 빈 사각형
    public Rect GetInventoryButtonScreenRect()
    {
        if (inventoryButton == null) return default(Rect);

        Canvas canvas = inventoryButton.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3[] corners = new Vector3[4];
        ((RectTransform)inventoryButton.transform).GetWorldCorners(corners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }

    //Privates
    private void OnInventoryButtonClicked()
    {
        if (windowSystem != null) windowSystem.ToggleInventory();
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
        trayBadgeText.text = $"창고 {count}";
        trayBadgeText.color = count >= DataSystem.Instance.Balance.TrayWarningCount ? warningBadgeColor : normalBadgeColor;
    }
}
