using System;
using System.Collections.Generic;
using UnityEngine;

//드랍 시스템. 웨이브가 클리어되면 StageSystem의 요청으로 스테이지 드랍 테이블을 한 번 굴리고(연속 미드랍만큼 확률 상승, 천장·연속 방지 상태 유지, 무기는 드랍 세대·등급 포함), 나온 아이템을 등급 색 아이콘으로 띄워 부대 쪽으로 모은 뒤 한꺼번에 InventorySystem.Acquire로 넘긴다. 드랍이 없으면 바로 회수 완료를 알린다.
public class LootSystem : Singleton<LootSystem>
{
    public event Action OnCollectFinished;
    public bool IsCollecting { get; private set; }
    public int PendingCount => pending.Count;
    public int PityCounter { get; private set; }
    public int MissCount { get; private set; }
    public ItemDataSO PreviousItem { get; private set; }
    public IReadOnlyList<DropView> DropViews => views;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private SquadSystem squad;
    [SerializeField] private DropCreator dropCreator;

    [Header("드랍 아이콘")]
    [SerializeField] private float iconSpacing = 0.25f;

    private readonly List<ItemSpec> pending = new();
    private readonly List<DropView> views = new();
    private Func<float> random = () => UnityEngine.Random.value;
    private float collectTimer;

    private GameBalanceSO Balance => DataSystem.Instance != null ? DataSystem.Instance.Balance : null;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    //난수 공급원을 바꾼다(테스트용). 0 이상 1 미만을 돌려줘야 한다
    public void SetRandom(Func<float> source)
    {
        random = source ?? (() => UnityEngine.Random.value);
    }

    //회수 연출을 진행하고, 끝나면 보관한 아이템을 획득 큐로 넘긴다
    public void Tick(float dt)
    {
        if (!IsCollecting) return;

        foreach (DropView view in views) view.Tick(dt);

        collectTimer -= dt;
        if (collectTimer <= 0f) FinishCollect();
    }

    //웨이브 클리어 드랍을 한 번 굴린다. 나오면 position에 아이콘을 띄워 회수 연출을 시작하고, 안 나오면 바로 회수 완료를 알린다
    public void DropWave(DropTableSO table, GenerationSO generation, Vector3 position)
    {
        Clear();

        if (table != null && Balance != null)
        {
            DropRollResult result = DropRoller.Roll(table, BuildContext(generation), DropRules.From(Balance), false, random);
            PityCounter = result.PityCounter;
            PreviousItem = result.LastItem;
            MissCount = result.Items.Count > 0 ? 0 : MissCount + 1;

            for (int i = 0; i < result.Items.Count; i++)
            {
                pending.Add(result.Items[i]);
                views.Add(CreateView(result.Items[i], position + Vector3.right * (i * iconSpacing)));
            }
        }

        if (pending.Count == 0)
        {
            Finish(Array.Empty<ItemSpec>());
            return;
        }

        IsCollecting = true;
        collectTimer = Balance.CollectDuration;
        Vector3 target = GetCollectTarget();
        foreach (DropView view in views) view.StartCollect(target, collectTimer);
    }

    //회수하지 못한 드랍을 획득 없이 정리한다(스테이지 이동·재시작). 회수 완료는 알리지 않는다
    public void Clear()
    {
        ClearViews();
        pending.Clear();
        IsCollecting = false;
    }

    //Privates

    private void FinishCollect()
    {
        List<ItemSpec> items = new(pending);
        Finish(items);
    }

    private void Finish(IReadOnlyList<ItemSpec> items)
    {
        ClearViews();
        pending.Clear();
        IsCollecting = false;

        if (items.Count > 0 && inventory != null) inventory.Acquire(items);
        OnCollectFinished?.Invoke();
    }

    private DropContext BuildContext(GenerationSO generation)
    {
        int weapons = 0;
        int relics = 0;
        if (inventory != null && inventory.Current != null)
        {
            foreach (PlacedItem item in inventory.Current.Grid.Items)
            {
                if (item.Data is WeaponItemSO) weapons++;
                else if (item.Data is RelicItemSO) relics++;
            }
        }
        return new DropContext(weapons, relics, PreviousItem, PityCounter, generation, MissCount);
    }

    private Vector3 GetCollectTarget()
    {
        if (squad != null && squad.Units.Count > 0) return squad.Units[0].transform.position;
        return views.Count > 0 ? views[0].transform.position : Vector3.zero;
    }

    private DropView CreateView(ItemSpec item, Vector3 position)
    {
        RarityTableSO rarityTable = DataSystem.Instance != null ? DataSystem.Instance.RarityTable : null;
        DropView view = dropCreator.GetDrop();
        view.Initialize(item.Data, ItemVisuals.GetSlotIcon(item.Data, item.Generation, item.Rarity),
            RarityLookup.GetColor(rarityTable, item.Rarity, Color.white), position);
        return view;
    }

    private void ClearViews()
    {
        foreach (DropView view in views) dropCreator.ReleaseDrop(view);
        views.Clear();
    }
}
