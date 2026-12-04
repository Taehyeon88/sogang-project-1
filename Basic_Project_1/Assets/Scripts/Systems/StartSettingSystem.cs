using UnityEngine;

//시작 설정 시스템. 게임 시작 시 InventorySystem을 초기화하고 DataSystem의 시작 배치(잠긴 칸·아이템)를 적용하도록 요청한 뒤 한 번 다시 계산시킨다. 실제 칸 잠금·아이템 배치 처리는 InventorySystem이 한다.
[DefaultExecutionOrder(-90)]
public class StartSettingSystem : Singleton<StartSettingSystem>
{
    [Header("참조")]
    [SerializeField] private InventorySystem inventory;

    private void Start()
    {
        if (cannotInitialize) return;
        Apply();
    }

    //Publics
    public void Apply()
    {
        if (inventory == null)
        {
            Debug.LogError("[StartSettingSystem] 참조가 비어 있음(inventory)");
            return;
        }

        inventory.Initialize();

        StartingLayoutSO layout = DataSystem.Instance.StartingLayout;
        if (layout == null) return;

        ApplyLockedCells(layout);
        ApplyPlacements(layout);
        inventory.Recalculate();
    }

    //Privates
    private void ApplyLockedCells(StartingLayoutSO layout)
    {
        foreach (Vector2Int cell in layout.LockedCells)
        {
            if (!inventory.LockCell(cell)) Debug.LogError($"[StartSettingSystem] 잠긴 칸이 격자 밖: {cell}");
        }
    }

    private void ApplyPlacements(StartingLayoutSO layout)
    {
        foreach (StartingPlacement placement in layout.Placements)
        {
            if (placement.Item == null)
            {
                Debug.LogError("[StartSettingSystem] 시작 배치에 아이템이 비어 있음");
                continue;
            }

            ItemSpec spec = new(placement.Item, placement.Generation, placement.Rarity);
            if (!inventory.TryPlaceNew(spec, placement.Position, placement.Rotation))
            {
                Debug.LogError($"[StartSettingSystem] 시작 배치 실패: {placement.Item.name} {placement.Position} 회전 {placement.Rotation}");
            }
        }
    }
}
