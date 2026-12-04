using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//강화 창(기획 「강화·골드 경제」 6장 이미지 레이아웃). 머리줄(강화·X), 대상·재료 칸(등급 색 테두리·아이콘, 아래에 대상/재료 글자), 가운데 제목(이름 +N → +N+1),
//기본 확률·재료 보너스 줄(이름 왼쪽·값 오른쪽), 성공률(크게), 비용 상자(모자라면 빨강), 불가 사유, 강화·판매 버튼을 코드로 만들어 그린다.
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

    [Header("레이아웃")]
    [SerializeField] private Vector2 size = new Vector2(390f, 740f);
    [SerializeField] private float headerHeight = 50f;
    [SerializeField] private float padding = 26f;
    [SerializeField] private float slotSize = 112f;
    [SerializeField] private float slotBorder = 3f;
    [SerializeField] private float rowHeight = 34f;
    [SerializeField] private float costBoxHeight = 60f;
    [SerializeField] private float buttonHeight = 68f;
    [SerializeField] private float sellButtonHeight = 44f;

    [Header("글자 크기")]
    [SerializeField] private int headerSize = 22;
    [SerializeField] private int captionSize = 18;
    [SerializeField] private int titleSize = 28;
    [SerializeField] private int bodySize = 20;
    [SerializeField] private int rateSize = 30;
    [SerializeField] private int costSize = 24;
    [SerializeField] private int buttonSize = 26;
    [SerializeField] private int reasonSize = 17;

    [Header("색")]
    [SerializeField] private Color backgroundColor = new Color(0.09f, 0.11f, 0.16f, 1f);
    [SerializeField] private Color headerColor = new Color(0.15f, 0.18f, 0.25f, 1f);
    [SerializeField] private Color slotColor = new Color(0.07f, 0.09f, 0.13f, 1f);
    [SerializeField] private Color emptyBorderColor = new Color(0.35f, 0.38f, 0.45f, 1f);
    [SerializeField] private Color costBoxColor = new Color(0.07f, 0.09f, 0.13f, 1f);
    [SerializeField] private Color costBoxBorderColor = new Color(0.3f, 0.34f, 0.42f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.79f, 0.58f, 0.16f, 1f);
    [SerializeField] private Color buttonTextColor = new Color(0.1f, 0.08f, 0.04f, 1f);
    [SerializeField] private Color sellButtonColor = new Color(0.2f, 0.24f, 0.32f, 1f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color dimTextColor = new Color(0.62f, 0.66f, 0.74f, 1f);
    [SerializeField] private Color bonusColor = new Color(0.36f, 0.85f, 0.55f, 1f);
    [SerializeField] private Color rateColor = new Color(0.97f, 0.76f, 0.25f, 1f);
    [SerializeField] private Color coinColor = new Color(0.97f, 0.76f, 0.25f, 1f);
    [SerializeField] private Color shortColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color separatorColor = new Color(1f, 1f, 1f, 0.15f);

    private EnhanceSystem subscribedEnhance;
    private GameObject panel;
    private Slot targetSlot;
    private Slot materialSlot;
    private Text titleText;
    private Text baseLabel;
    private Text baseValue;
    private Text bonusLabel;
    private Text bonusValue;
    private Text rateLabel;
    private Text rateValue;
    private Text costValue;
    private Text coinText;
    private Text reasonText;
    private Button closeButton;
    private Button enhanceButton;
    private Button sellButton;
    private Text sellLabel;

    private void OnEnable()
    {
        EnsureLayout();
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
        EnsureLayout();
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

        bool canSell = EnhanceCalculator.TryGetSellPrice(target, out int price);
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

    private void EnsureLayout()
    {
        if (panel != null) return;

        RectTransform root = (RectTransform)transform;
        root.sizeDelta = size;

        Image background = UiBuilder.CreateImage("Panel", transform, backgroundColor, true);
        panel = background.gameObject;
        UiBuilder.Stretch((RectTransform)panel.transform);
        Transform parent = panel.transform;
        float contentWidth = size.x - padding * 2f;

        //머리줄
        Image header = UiBuilder.CreateImage("Header", parent, headerColor);
        UiBuilder.SetTopLeft((RectTransform)header.transform, 0f, 0f, size.x, headerHeight);
        Text headerText = UiBuilder.CreateText("HeaderText", header.transform, headerSize, textColor, TextAnchor.MiddleLeft);
        UiBuilder.SetTopLeft((RectTransform)headerText.transform, 18f, 0f, size.x - 80f, headerHeight);
        headerText.text = "<b>강화</b>";
        closeButton = UiBuilder.CreateButton("CloseButton", header.transform, Color.clear, headerSize, dimTextColor, out Text closeLabel);
        UiBuilder.SetTopLeft((RectTransform)closeButton.transform, size.x - headerHeight, 0f, headerHeight, headerHeight);
        closeLabel.text = "X";

        //칸
        float y = headerHeight + 30f;
        float slotGap = 64f;
        float slotsX = (size.x - slotSize * 2f - slotGap) / 2f;
        targetSlot = CreateSlot("TargetSlot", parent, slotsX, y, "대상");
        materialSlot = CreateSlot("MaterialSlot", parent, slotsX + slotSize + slotGap, y, "재료");
        Text plus = UiBuilder.CreateText("Plus", parent, titleSize + 6, dimTextColor, TextAnchor.MiddleCenter);
        UiBuilder.SetTopLeft((RectTransform)plus.transform, slotsX + slotSize, y, slotGap, slotSize);
        plus.text = "+";
        y += slotSize + 8f + captionSize + 26f;

        titleText = UiBuilder.CreateText("Title", parent, titleSize, textColor, TextAnchor.MiddleCenter);
        UiBuilder.SetTopLeft((RectTransform)titleText.transform, padding, y, contentWidth, titleSize + 10f);
        titleText.fontStyle = FontStyle.Bold;
        y += titleSize + 10f + 28f;

        //확률
        CreateSeparator(parent, y);
        y += 14f;
        CreateRow("BaseRate", parent, bodySize, dimTextColor, textColor, ref y, out baseLabel, out baseValue);
        CreateRow("Bonus", parent, bodySize, dimTextColor, bonusColor, ref y, out bonusLabel, out bonusValue);
        y += 6f;
        CreateSeparator(parent, y);
        y += 14f;
        CreateRow("Rate", parent, rateSize, textColor, rateColor, ref y, out rateLabel, out rateValue);
        rateLabel.fontStyle = FontStyle.Bold;
        rateValue.fontStyle = FontStyle.Bold;
        y += 24f;

        //비용 상자
        Image costBorder = UiBuilder.CreateImage("CostBox", parent, costBoxBorderColor);
        UiBuilder.SetTopLeft((RectTransform)costBorder.transform, padding, y, contentWidth, costBoxHeight);
        Image costInner = UiBuilder.CreateImage("Inner", costBorder.transform, costBoxColor);
        Inset((RectTransform)costInner.transform, 1f);
        Text costLabel = UiBuilder.CreateText("CostLabel", costInner.transform, bodySize, dimTextColor, TextAnchor.MiddleLeft);
        UiBuilder.SetTopLeft((RectTransform)costLabel.transform, 18f, 0f, 120f, costBoxHeight - 2f);
        costLabel.text = "비용";
        costValue = UiBuilder.CreateText("CostValue", costInner.transform, costSize, textColor, TextAnchor.MiddleRight);
        UiBuilder.SetTopLeft((RectTransform)costValue.transform, contentWidth - 18f - 120f, 0f, 120f, costBoxHeight - 2f);
        costValue.fontStyle = FontStyle.Bold;
        coinText = UiBuilder.CreateText("Coin", costInner.transform, costSize, coinColor, TextAnchor.MiddleRight);
        UiBuilder.SetTopLeft((RectTransform)coinText.transform, contentWidth - 18f - 120f - 50f, 0f, 44f, costBoxHeight - 2f);
        coinText.text = "●";
        y += costBoxHeight + 8f;

        reasonText = UiBuilder.CreateText("Reason", parent, reasonSize, shortColor, TextAnchor.MiddleCenter);
        UiBuilder.SetTopLeft((RectTransform)reasonText.transform, padding, y, contentWidth, reasonSize + 10f);
        y += reasonSize + 18f;

        //버튼
        enhanceButton = UiBuilder.CreateButton("EnhanceButton", parent, buttonColor, buttonSize, buttonTextColor, out Text enhanceLabel);
        UiBuilder.SetTopLeft((RectTransform)enhanceButton.transform, padding, y, contentWidth, buttonHeight);
        enhanceLabel.text = "<b>강화</b>";
        y += buttonHeight + 12f;

        sellButton = UiBuilder.CreateButton("SellButton", parent, sellButtonColor, bodySize, textColor, out sellLabel);
        UiBuilder.SetTopLeft((RectTransform)sellButton.transform, padding, y, contentWidth, sellButtonHeight);

        panel.SetActive(false);
    }

    private void CreateRow(string objectName, Transform parent, int fontSize, Color labelColor, Color valueColor, ref float y,
        out Text label, out Text value)
    {
        float contentWidth = size.x - padding * 2f;
        float height = Mathf.Max(rowHeight, fontSize + 8f);
        label = UiBuilder.CreateText(objectName + "Label", parent, fontSize, labelColor, TextAnchor.MiddleLeft);
        UiBuilder.SetTopLeft((RectTransform)label.transform, padding, y, contentWidth, height);
        value = UiBuilder.CreateText(objectName + "Value", parent, fontSize, valueColor, TextAnchor.MiddleRight);
        UiBuilder.SetTopLeft((RectTransform)value.transform, padding, y, contentWidth, height);
        y += height;
    }

    private void CreateSeparator(Transform parent, float y)
    {
        Image separator = UiBuilder.CreateImage("Separator", parent, separatorColor);
        UiBuilder.SetTopLeft((RectTransform)separator.transform, padding, y, size.x - padding * 2f, 1f);
    }

    private Slot CreateSlot(string objectName, Transform parent, float x, float y, string caption)
    {
        Image border = UiBuilder.CreateImage(objectName, parent, emptyBorderColor);
        UiBuilder.SetTopLeft((RectTransform)border.transform, x, y, slotSize, slotSize);

        Image inner = UiBuilder.CreateImage("Inner", border.transform, slotColor);
        Inset((RectTransform)inner.transform, slotBorder);

        Image icon = UiBuilder.CreateImage("Icon", inner.transform, Color.white);
        icon.preserveAspect = true;
        Inset((RectTransform)icon.transform, 16f);

        Text name = UiBuilder.CreateText("Name", inner.transform, captionSize, textColor, TextAnchor.MiddleCenter);
        UiBuilder.Stretch((RectTransform)name.transform);

        Text captionText = UiBuilder.CreateText(objectName + "Caption", parent, captionSize, dimTextColor, TextAnchor.MiddleCenter);
        UiBuilder.SetTopLeft((RectTransform)captionText.transform, x, y + slotSize + 8f, slotSize, captionSize + 6f);
        captionText.text = caption;
        return new Slot { border = border, icon = icon, name = name };
    }

    private static void Inset(RectTransform rect, float amount)
    {
        UiBuilder.Stretch(rect);
        rect.offsetMin = new Vector2(amount, amount);
        rect.offsetMax = new Vector2(-amount, -amount);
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
