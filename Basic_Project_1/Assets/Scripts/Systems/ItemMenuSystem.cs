using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//아이템 메뉴 시스템. 인벤토리 창에서 격자·대기 아이템을 우클릭하면 커서 위치에 메뉴(강화·판매·분해)를 띄우고, 고른 항목을 EnhanceSystem에 요청한다.
//할 수 없는 항목은 회색으로 둔다. 메뉴 밖 클릭·우클릭·Esc(WindowSystem이 요청)·창 닫힘·아이템이 사라지면 닫는다. 열려 있는 동안 호버를 막는다.
public class ItemMenuSystem : Singleton<ItemMenuSystem>
{
    public bool IsOpen => Item != null;
    public ItemInstance Item { get; private set; }

    [Header("참조")]
    [SerializeField] private HighlightSystem highlight;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private EnhanceSystem enhance;
    [SerializeField] private WindowSystem window;
    [SerializeField] private ItemMenuUI menuUI;
    [SerializeField] private EnhanceWindowUI enhanceWindow;

    private InventorySystem subscribedInventory;
    private WindowSystem subscribedWindow;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedWindow = window;

        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged += OnLayoutChanged;
            subscribedInventory.OnTrayChanged += OnTrayChanged;
        }
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnWindowToggled;
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
            subscribedInventory.OnTrayChanged -= OnTrayChanged;
        }
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnWindowToggled;
        subscribedInventory = null;
        subscribedWindow = null;
    }

    private void Update()
    {
        ReadInput();
    }

    //Publics
    //호버 대상(격자·대기 아이템)의 메뉴를 화면 좌표에 띄운다. 아이템이 아니면 false
    public bool Open(HoverTarget target, Vector2 screenPoint)
    {
        ItemInstance item = Resolve(target);
        if (item == null) return false;

        Item = item;
        bool canEnhance = EnhanceCalculator.CanEnhance(item) && !EnhanceCalculator.IsMaxLevel(item, Rule);
        bool canSell = EnhanceCalculator.TryGetSellPrice(item, RarityTable, out int price);
        bool canDismantle = EnhanceCalculator.TryGetDismantleFragments(item, RarityTable, out int fragmentAmount);
        if (menuUI != null) menuUI.Show(screenPoint, canEnhance, canSell, price, canDismantle, fragmentAmount);
        if (highlight != null) highlight.Suppress(true);
        return true;
    }

    public void Close()
    {
        if (!IsOpen) return;

        Item = null;
        if (menuUI != null) menuUI.Hide();
        if (highlight != null) highlight.Suppress(false);
    }

    //메뉴의 강화: 강화 창을 열고 이 아이템을 대상 칸에 올린다
    public void ChooseEnhance()
    {
        ItemInstance item = Item;
        Close();
        if (item != null && enhance != null) enhance.Open(item);
    }

    //메뉴의 판매: 판매 확인 팝업을 띄운다
    public void ChooseSell()
    {
        ItemInstance item = Item;
        Close();
        if (item != null && enhance != null) enhance.RequestSell(item);
    }

    //메뉴의 분해: 분해 확인 팝업을 띄운다
    public void ChooseDismantle()
    {
        ItemInstance item = Item;
        Close();
        if (item != null && enhance != null) enhance.RequestDismantle(item);
    }

    //Privates
    private EnhanceRuleSO Rule => DataSystem.Instance != null ? DataSystem.Instance.EnhanceRule : null;
    private RarityTableSO RarityTable => DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;

    private void ReadInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 point = mouse.position.ReadValue();
        if (IsOpen)
        {
            bool outside = menuUI == null || !menuUI.ContainsScreenPoint(point);
            if (mouse.rightButton.wasPressedThisFrame || (mouse.leftButton.wasPressedThisFrame && outside)) Close();
            return;
        }

        if (!mouse.rightButton.wasPressedThisFrame || highlight == null || !highlight.CanHover) return;
        if (enhanceWindow != null && enhanceWindow.ContainsScreenPoint(point)) return;

        Open(highlight.Current, point);
    }

    private ItemInstance Resolve(HoverTarget target)
    {
        if (inventory == null) return null;

        switch (target.Type)
        {
            case HoverTargetType.GRID_ITEM:
                if (inventory.Current == null) return null;
                foreach (PlacedItem placed in inventory.Current.Grid.Items)
                {
                    if (placed.InstanceId == target.InstanceId) return placed.Item;
                }
                return null;
            case HoverTargetType.TRAY_ITEM:
                IReadOnlyList<ItemInstance> items = inventory.TrayItems;
                return items != null && target.SlotIndex >= 0 && target.SlotIndex < items.Count ? items[target.SlotIndex] : null;
            default:
                return null;
        }
    }

    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        if (IsOpen && !inventory.Contains(Item)) Close();
    }

    private void OnTrayChanged(IReadOnlyList<ItemInstance> slots)
    {
        if (IsOpen && !inventory.Contains(Item)) Close();
    }

    private void OnWindowToggled(bool open)
    {
        if (!open) Close();
    }
}
