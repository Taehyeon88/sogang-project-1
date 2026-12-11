using System;
using System.Collections.Generic;
using UnityEngine;

//강화 시스템. 강화 창의 대상·재료 칸 상태를 소유하고, 강화(골드·재료 소모 → 성공 판정 → 단계 +1)와 판매(확인 팝업 → 제거 → 골드 지급), 유물 분해(확인 팝업 → 제거 → 조각 지급)를 처리한다.
//개체의 강화 단계는 여기서만 바꾼다. 대상·재료가 다른 경로(판매·교체 등)로 사라지면 칸을 비우고, 인벤토리 창이 닫히면 강화 창도 닫는다.
public class EnhanceSystem : Singleton<EnhanceSystem>
{
    public event Action OnStateChanged;
    public event Action<ItemInstance, bool> OnEnhanced;
    public event Action<ItemInstance, int> OnSold;
    public event Action<ItemInstance, int> OnDismantled;
    public bool IsOpen { get; private set; }
    public bool IsConfirmOpen => popup != null && popup.IsOpen;
    public ItemInstance Target { get; private set; }
    public ItemInstance Material { get; private set; }
    public EnhanceChance Chance => EnhanceCalculator.GetChance(Rule, Target, Material, RarityTable);
    public int Cost => EnhanceCalculator.GetCost(Target);
    public EnhanceCheckType Check => EnhanceCalculator.Check(Rule, Target, Material, gold != null ? gold.Gold : 0);
    public bool CanAffordCost => gold != null && gold.Gold >= Cost;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private GoldSystem gold;
    [SerializeField] private FragmentSystem fragments;
    [SerializeField] private WindowSystem window;
    [SerializeField] private ConfirmPopupUI popup;

    private InventorySystem subscribedInventory;
    private GoldSystem subscribedGold;
    private WindowSystem subscribedWindow;
    private Func<float> random = () => UnityEngine.Random.value;

    private EnhanceRuleSO Rule => DataSystem.Instance != null ? DataSystem.Instance.EnhanceRule : null;
    private RarityTableSO RarityTable => DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;

    private void OnEnable()
    {
        subscribedInventory = inventory;
        subscribedGold = gold;
        subscribedWindow = window;

        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged += OnLayoutChanged;
            subscribedInventory.OnTrayChanged += OnTrayChanged;
        }
        if (subscribedGold != null) subscribedGold.OnGoldChanged += OnGoldChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled += OnWindowToggled;
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnLayoutChanged -= OnLayoutChanged;
            subscribedInventory.OnTrayChanged -= OnTrayChanged;
        }
        if (subscribedGold != null) subscribedGold.OnGoldChanged -= OnGoldChanged;
        if (subscribedWindow != null) subscribedWindow.OnInventoryWindowToggled -= OnWindowToggled;
        subscribedInventory = null;
        subscribedGold = null;
        subscribedWindow = null;
    }

    //Publics
    //강화 창을 열고 대상 칸에 올린다(null이면 빈 창)
    public void Open(ItemInstance target)
    {
        IsOpen = true;
        Target = null;
        Material = null;
        if (target != null) SetTarget(target);
        else OnStateChanged?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        Target = null;
        Material = null;
        OnStateChanged?.Invoke();
    }

    //대상 칸에 올린다. 재료 칸에 같은 개체가 있으면 재료 칸을 비운다
    public void SetTarget(ItemInstance item)
    {
        if (!IsOpen || item == null) return;

        if (Material == item) Material = null;
        Target = item;
        OnStateChanged?.Invoke();
    }

    //재료 칸에 올린다. 대상 칸에 같은 개체가 있으면 대상 칸을 비운다
    public void SetMaterial(ItemInstance item)
    {
        if (!IsOpen || item == null) return;

        if (Target == item) Target = null;
        Material = item;
        OnStateChanged?.Invoke();
    }

    public void ClearTarget()
    {
        if (Target == null) return;

        Target = null;
        OnStateChanged?.Invoke();
    }

    public void ClearMaterial()
    {
        if (Material == null) return;

        Material = null;
        OnStateChanged?.Invoke();
    }

    //강화한다. 검사를 통과하면 골드·재료를 먼저 소모하고(실패해도 돌려주지 않음) 성공하면 대상 단계 +1. 시도했으면 true
    public bool TryEnhance()
    {
        if (!IsOpen || Check != EnhanceCheckType.OK) return false;
        if (!gold.TrySpend(Cost)) return false;

        ItemInstance target = Target;
        ItemInstance material = Material;
        EnhanceChance chance = Chance;

        Material = null;
        inventory.Remove(material);

        bool success = EnhanceCalculator.Roll(chance, random);
        if (success)
        {
            target.SetEnhanceLevel(target.EnhanceLevel + 1);
            inventory.NotifyItemChanged();
        }

        OnEnhanced?.Invoke(target, success);
        OnStateChanged?.Invoke();
        return true;
    }

    //판매를 요청한다. 판매가를 보여 주는 확인 팝업을 띄우고(팝업이 없으면 바로) 확인하면 판다. 팔 수 없는 아이템이면 false
    public bool RequestSell(ItemInstance item)
    {
        if (inventory == null || !inventory.Contains(item)) return false;
        if (!EnhanceCalculator.TryGetSellPrice(item, RarityTable, out int price)) return false;

        if (popup == null) Sell(item, price);
        else popup.Show(EnhanceMessages.SellConfirm(item, price), () => Sell(item, price));
        return true;
    }

    //유물 분해를 요청한다. 얻을 조각 수를 보여 주는 확인 팝업을 띄우고(팝업이 없으면 바로) 확인하면 분해한다. 분해할 수 없는 아이템이면 false
    public bool RequestDismantle(ItemInstance item)
    {
        if (inventory == null || fragments == null || !inventory.Contains(item)) return false;
        if (!EnhanceCalculator.TryGetDismantleFragments(item, RarityTable, out int amount)) return false;

        if (popup == null) Dismantle(item, amount);
        else popup.Show(EnhanceMessages.DismantleConfirm(item, amount), () => Dismantle(item, amount));
        return true;
    }

    //성공 판정 난수(0 이상 1 미만). 테스트에서 고정값을 넣는다. null이면 기본 난수
    public void SetRandom(Func<float> source)
    {
        random = source ?? (() => UnityEngine.Random.value);
    }

    //Privates
    private void Sell(ItemInstance item, int price)
    {
        if (!inventory.Remove(item)) return;

        gold.Add(price);
        OnSold?.Invoke(item, price);
    }

    private void Dismantle(ItemInstance item, int amount)
    {
        if (!inventory.Remove(item)) return;

        fragments.Add(amount);
        OnDismantled?.Invoke(item, amount);
    }

    //칸에 올린 개체가 인벤토리에서 사라졌으면 비우고, 창을 다시 그리게 알린다(레벨 등 바뀐 값 반영)
    private void Revalidate()
    {
        if (!IsOpen) return;

        if (Target != null && !inventory.Contains(Target)) Target = null;
        if (Material != null && !inventory.Contains(Material)) Material = null;
        OnStateChanged?.Invoke();
    }

    private void OnLayoutChanged(LayoutSnapshot snapshot)
    {
        Revalidate();
    }

    private void OnTrayChanged(IReadOnlyList<ItemInstance> slots)
    {
        Revalidate();
    }

    private void OnGoldChanged(int amount)
    {
        if (IsOpen) OnStateChanged?.Invoke();
    }

    private void OnWindowToggled(bool open)
    {
        if (!open) Close();
    }
}
