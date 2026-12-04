using UnityEngine;

//무기 성장 시스템. 웨이브가 클리어될 때마다 부대원이 있는 격자 무기에 경험치를 주도록 InventorySystem에 요청한다. 지급량은 스테이지 시스템이 생기기 전까지 임시 고정값.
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

    //Privates
    private void OnWaveCleared(WaveResult result)
    {
        if (inventory != null) inventory.GrantExp(waveClearExp);
    }
}
