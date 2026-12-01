using UnityEngine;

[CreateAssetMenu(menuName = "Data/GameBalance")]
public class GameBalanceSO : ScriptableObject
{
    [Header("격자")]
    [field: SerializeField] public int GridWidth { get; private set; } = 8;
    [field: SerializeField] public int GridHeight { get; private set; } = 8;

    [Header("인벤토리")]
    [field: SerializeField] public int TrayCapacity { get; private set; } = 7;
    [field: SerializeField] public int MaxUnitsPerWeapon { get; private set; } = 4;

    [Header("전투")]
    [field: SerializeField] public int MinDamage { get; private set; } = 5;
    [field: SerializeField] public float WaveDelay { get; private set; } = 1f;

    [Header("드랍")]
    [field: SerializeField] public int PityThreshold { get; private set; } = 15;
}
