using System;
using UnityEngine;

//인벤토리 시스템(읽기 전용 버전). 격자를 소유하고 시작 배치를 적용한 뒤, 빙고·시너지를 계산해 OnLayoutChanged로 알린다. 배치·교체는 F06에서 추가.
[DefaultExecutionOrder(-100)]
public class InventorySystem : Singleton<InventorySystem>
{
    public event Action<LayoutSnapshot> OnLayoutChanged;
    public LayoutSnapshot Current { get; private set; }

    [SerializeField] private GameBalanceSO balance;
    [SerializeField] private BingoRuleSO bingoRule;
    [SerializeField] private StartingLayoutSO startingLayout;

    private GridModel grid;
    private int nextInstanceId = 1;

    private void Start()
    {
        if (cannotInitialize) return;
        Initialize();
    }

    //Publics
    public void Initialize()
    {
        grid = new GridModel(balance.GridWidth, balance.GridHeight);
        nextInstanceId = 1;

        if (startingLayout != null)
        {
            ApplyLockedCells(startingLayout);
            ApplyPlacements(startingLayout);
        }

        Recalculate();
    }

    public void Recalculate()
    {
        BingoResult bingo = BingoEvaluator.Evaluate(grid, bingoRule);
        SynergyResult synergy = SynergyResolver.Resolve(grid, balance.MaxUnitsPerWeapon, bingo.Buffs);

        Current = new LayoutSnapshot(grid.Clone(), synergy, bingo);
        OnLayoutChanged?.Invoke(Current);
    }

    //Privates
    private void ApplyLockedCells(StartingLayoutSO layout)
    {
        foreach (Vector2Int cell in layout.LockedCells)
        {
            if (!grid.IsInside(cell))
            {
                Debug.LogError($"[InventorySystem] 잠긴 칸이 격자 밖: {cell}");
                continue;
            }
            grid.SetLocked(cell);
        }
    }

    private void ApplyPlacements(StartingLayoutSO layout)
    {
        foreach (StartingPlacement placement in layout.Placements)
        {
            if (placement.Item == null)
            {
                Debug.LogError("[InventorySystem] 시작 배치에 아이템이 비어 있음");
                continue;
            }

            PlacedItem item = new(nextInstanceId, new ItemShape(placement.Item.ShapeCells),
                placement.Position, placement.Rotation, placement.Item);
            if (!grid.Place(item))
            {
                Debug.LogError($"[InventorySystem] 시작 배치 실패: {placement.Item.name} {placement.Position} 회전 {placement.Rotation}");
                continue;
            }
            nextInstanceId++;
        }
    }
}
