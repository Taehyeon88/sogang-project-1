using UnityEngine;

//무기 성장 시스템. 웨이브가 클리어될 때마다 부대원이 있는 격자 무기에 경험치를 주고, 바뀐 무기가 있으면 InventorySystem에 다시 계산을 요청한다. 지급량은 스테이지 시스템이 생기기 전까지 임시 고정값.
public class GrowthSystem : Singleton<GrowthSystem>
{
    [Header("참조")]
    [SerializeField] private BattleSystem battle;
    [SerializeField] private InventorySystem inventory;

    [Header("웨이브 클리어 경험치 (임시: 스테이지 1 값)")]
    [SerializeField, Min(0)] private int waveClearExp = 10;

    private BattleSystem subscribedBattle;

    private void OnEnable()
    {
        subscribedBattle = battle;
        if (subscribedBattle != null) subscribedBattle.OnWaveCleared += OnWaveCleared;
    }

    private void OnDisable()
    {
        if (subscribedBattle != null) subscribedBattle.OnWaveCleared -= OnWaveCleared;
        subscribedBattle = null;
    }

    //Publics
    //부대원이 1명 이상인 격자 무기에 같은 양의 경험치를 준다(세대가 없는 무기·레벨 상한 무기 제외, 상한에서 남는 경험치는 버림). 바뀐 무기가 있으면 다시 계산을 요청한다
    public void GrantExp(int amount)
    {
        if (inventory == null || inventory.Current == null || amount <= 0) return;

        bool changed = false;
        foreach (WeaponSynergy weapon in inventory.Current.Synergy.Weapons)
        {
            ItemInstance item = weapon.Weapon.Item;
            if (weapon.Headcount < 1 || item == null || item.Generation == null) continue;

            LevelProgress progress = ItemLeveling.AddExp(item.Generation, item.Level, item.Exp, amount);
            if (progress.Level == item.Level && progress.Exp == item.Exp) continue;

            item.SetProgress(progress.Level, progress.Exp);
            changed = true;
        }

        if (changed) inventory.Recalculate();
    }

    //Privates
    private void OnWaveCleared(WaveResult result)
    {
        GrantExp(waveClearExp);
    }
}
