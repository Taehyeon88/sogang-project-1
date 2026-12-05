using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//강화 창(기획 「강화·골드 경제」 6장 이미지 레이아웃). 머리줄(강화·X), 대상·재료 칸(등급 색 테두리·아이콘, 아래에 대상/재료 글자), 가운데 제목(이름 +N → +N+1),
//기본 확률·재료 보너스 줄(이름 왼쪽·값 오른쪽), 성공률(크게), 비용 상자(모자라면 빨강), 불가 사유, 강화·판매 버튼은 프리팹에 미리 만들어 두고 글자·색만 채운다.
//EnhanceSystem의 상태 변경 이벤트로 다시 그린다. 이벤트를 놓치지 않도록 이 오브젝트는 켜 둔 채 안쪽 패널만 켜고 끈다. 칸 우클릭은 그 칸을 비우도록 요청한다.
public class EnhanceWindowUI : MonoBehaviour
{
    public bool IsVisible => panel != null && panel.activeSelf;
    public string TitleText => titleText != null ? titleText.text : string.Empty;
    public string BaseRateText => baseValue != null ? baseValue.text : string.Empty;
    public string BonusText => bonusLabel != null ? $"{bonusLabel.text} {bonusValue.text}".Trim() : string.Empty;
    public string RateText => rateValue != null ? rateValue.text : string.Empty;
    public string CostText => costValue != null ? costValue.text : string.Empty;
    public Color CostColor => costValue != null ? costValue.color : Color.clear;
    public string ReasonText => reasonText != null ? reasonText.text : string.Empty;
    public bool EnhanceInteractable => enhanceButton != null && enhanceButton.interactable;
    public bool SellVisible => sellButton != null && sellButton.gameObject.activeSelf;
    public string SellText => sellLabel != null ? sellLabel.text : string.Empty;

    [Header("참조")]
    [SerializeField] private EnhanceSystem enhance;

    [Header("부품")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Slot targetSlot;
    [SerializeField] private Slot materialSlot;
    [SerializeField] private Text titleText;
    [SerializeField] private Text baseLabel;
    [SerializeField] private Text baseValue;
    [SerializeField] private Text bonusLabel;
    [SerializeField] private Text bonusValue;
    [SerializeField] private Text rateLabel;
    [SerializeField] private Text rateValue;
    [SerializeField] private Text costValue;
    [SerializeField] private Text coinText;
    [SerializeField] private Text reasonText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button enhanceButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Text sellLabel;

    [Header("색")]
    [SerializeField] private Color emptyBorderColor = new Color(0.35f, 0.38f, 0.45f, 1f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color coinColor = new Color(0.97f, 0.76f, 0.25f, 1f);
    [SerializeField] private Color shortColor = new Color(1f, 0.35f, 0.35f, 1f);

    private EnhanceSystem subscribedEnhance;

    private void OnEnable()
    {
        closeButton.onClick.AddListener(OnCloseClicked);
        enhanceButton.onClick.AddListener(OnEnhanceClicked);
        sellButton.onClick.AddListener(OnSellClicked);

        subscribedEnhance = enhance;
        if (subscribedEnhance != null) subscribedEnhance.OnStateChanged += Render;
        Render();
    }

    private void OnDisable()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(OnCloseClicked);
        if (enhanceButton != null) enhanceButton.onClick.RemoveListener(OnEnhanceClicked);
        if (sellButton != null) sellButton.onClick.RemoveListener(OnSellClicked);

        if (subscribedEnhance != null) subscribedEnhance.OnStateChanged -= Render;
        subscribedEnhance = null;
    }

    private void Update()
    {
        if (!IsVisible || enhance == null) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

        if (!TryGetSlotAtScreenPoint(mouse.position.ReadValue(), out DropTarget slot)) return;
        if (slot.Type == DropTargetType.ENHANCE_TARGET) enhance.ClearTarget();
        else enhance.ClearMaterial();
    }

    //Publics
    //EnhanceSystem 상태로 창을 다시 그린다. 닫혀 있으면 패널을 숨긴다
    public void Render()
    {
        bool open = enhance != null && enhance.IsOpen;
        if (panel.activeSelf != open) panel.SetActive(open);
        if (!open) return;

        ItemInstance target = enhance.Target;
        ItemInstance material = enhance.Material;
        RenderSlot(targetSlot, target);
        RenderSlot(materialSlot, material);

        EnhanceRuleSO rule = DataSystem.Instance != null ? DataSystem.Instance.EnhanceRule : null;
        bool enhanceable = EnhanceCalculator.CanEnhance(target);
        bool max = enhanceable && EnhanceCalculator.IsMaxLevel(target, rule);
        bool showChance = enhanceable && !max;
        EnhanceChance chance = enhance.Chance;

        titleText.text = GetTitle(target, enhanceable, max);
        SetRow(baseLabel, baseValue, showChance, "기본 확률", $"{chance.BaseRate:0}%");
        SetRow(bonusLabel, bonusValue, showChance && material != null,
            material != null ? $"{RarityLookup.GetName(material.Rarity)} 재료" : string.Empty, $"+{chance.MaterialBonus:0}%p");
        SetRow(rateLabel, rateValue, showChance, "성공률", $"{chance.Total:0}%");

        coinText.gameObject.SetActive(showChance);
        costValue.text = showChance ? enhance.Cost.ToString() : "-";
        costValue.color = !showChance || enhance.CanAffordCost ? textColor : shortColor;

        EnhanceCheckType check = enhance.Check;
        reasonText.text = EnhanceMessages.GetReason(check);
        enhanceButton.interactable = check == EnhanceCheckType.OK;

        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        bool canSell = EnhanceCalculator.TryGetSellPrice(target, rarityTable, out int price);
        sellButton.gameObject.SetActive(canSell);
        sellLabel.text = canSell ? $"판매  <color=#{ColorUtility.ToHtmlStringRGB(coinColor)}>●</color> {price}" : string.Empty;
    }

    //화면 좌표가 대상·재료 칸 위인지 판정한다(창이 닫혀 있으면 false)
    public bool TryGetSlotAtScreenPoint(Vector2 screenPoint, out DropTarget result)
    {
        result = DropTarget.None;
        if (!IsVisible) return false;

        if (UiBuilder.Contains(targetSlot.border, screenPoint))
        {
            result = DropTarget.EnhanceTarget;
            return true;
        }
        if (UiBuilder.Contains(materialSlot.border, screenPoint))
        {
            result = DropTarget.EnhanceMaterial;
            return true;
        }
        return false;
    }

    public bool ContainsScreenPoint(Vector2 screenPoint)
    {
        return IsVisible && UiBuilder.Contains(panel.transform, screenPoint);
    }

    //Privates
    //대상·재료 칸의 부품(테두리 = 칸 루트)
    [Serializable]
    private sealed class Slot
    {
        public Image border;
        public Image icon;
        public Text name;
    }

    private string GetTitle(ItemInstance target, bool enhanceable, bool max)
    {
        if (target == null) return string.Empty;

        string name = target.Data.DisplayName;
        if (!enhanceable) return name;
        if (max) return $"{name} +{target.EnhanceLevel} (최대 강화)";
        return $"{name} +{target.EnhanceLevel} → +{target.EnhanceLevel + 1}";
    }

    private static void SetRow(Text label, Text value, bool visible, string labelText, string valueText)
    {
        label.text = visible ? labelText : string.Empty;
        value.text = visible ? valueText : string.Empty;
    }

    //칸: 테두리 = 등급 색, 아이콘이 있으면 아이콘, 없으면 이름(+N)을 칸 안에 쓴다
    private void RenderSlot(Slot slot, ItemInstance item)
    {
        if (item == null)
        {
            slot.border.color = emptyBorderColor;
            slot.icon.gameObject.SetActive(false);
            slot.name.text = string.Empty;
            return;
        }

        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        slot.border.color = RarityLookup.GetColor(rarityTable, item.Rarity, Color.white);
        Sprite icon = ItemVisuals.GetIcon(item.Data, item.Generation);
        slot.icon.sprite = icon;
        slot.icon.gameObject.SetActive(icon != null);
        slot.name.text = icon != null ? string.Empty : ItemVisuals.GetLabel(item);
    }

    private void OnEnhanceClicked()
    {
        if (enhance != null) enhance.TryEnhance();
    }

    private void OnSellClicked()
    {
        if (enhance != null && enhance.Target != null) enhance.RequestSell(enhance.Target);
    }

    private void OnCloseClicked()
    {
        if (enhance != null) enhance.Close();
    }
}
