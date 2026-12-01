using System;
using System.Collections.Generic;
using UnityEngine;

//드랍 시스템. 적이 죽을 때마다 드랍 굴림(천장·연속 방지 상태 유지)을 하고 그 자리에 아이콘을 띄워 보관하다가, 웨이브가 끝나면 아이콘을 부대 쪽으로 모은 뒤 한꺼번에 InventorySystem.Acquire로 넘긴다.
public class LootSystem : Singleton<LootSystem>
{
    public event Action OnCollectFinished;
    public bool IsCollecting { get; private set; }
    public int PendingCount => pending.Count;
    public int PityCounter { get; private set; }
    public ItemDataSO PreviousItem { get; private set; }
    public IReadOnlyList<DropView> DropViews => views;

    [Header("참조")]
    [SerializeField] private BattleSystem battle;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private SquadSystem squad;
    [SerializeField] private GameBalanceSO balance;
    [SerializeField] private Transform viewRoot;

    [Header("드랍 아이콘")]
    [SerializeField] private Color[] rarityColors =
    {
        Color.white,
        new Color(0.3f, 0.9f, 0.4f, 1f),
        new Color(0.3f, 0.55f, 1f, 1f),
        new Color(1f, 0.6f, 0.1f, 1f)
    };
    [SerializeField] private float iconSpacing = 0.25f;

    private readonly List<ItemDataSO> pending = new();
    private readonly List<DropView> views = new();
    private Func<float> random = () => UnityEngine.Random.value;
    private BattleSystem subscribedBattle;
    private float collectTimer;

    private void OnEnable()
    {
        subscribedBattle = battle;
        if (subscribedBattle == null) return;

        subscribedBattle.OnEnemyKilled += OnEnemyKilled;
        subscribedBattle.OnWaveCleared += OnWaveCleared;
        subscribedBattle.OnWaveStarted += OnWaveStarted;
    }

    private void OnDisable()
    {
        if (subscribedBattle != null)
        {
            subscribedBattle.OnEnemyKilled -= OnEnemyKilled;
            subscribedBattle.OnWaveCleared -= OnWaveCleared;
            subscribedBattle.OnWaveStarted -= OnWaveStarted;
        }
        subscribedBattle = null;
    }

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

    //Privates
    private void OnEnemyKilled(EnemyView enemy)
    {
        if (enemy == null || enemy.Data == null || enemy.Data.DropTable == null || balance == null) return;

        DropContext context = BuildContext();
        DropRules rules = DropRules.From(balance);
        DropRollResult result = DropRoller.Roll(enemy.Data.DropTable, context, rules, false, random);

        //웨이브 보장: 정상 굴림에서도 웨이브 전체에 드랍이 하나도 없으면 마지막 적이 1개를 확정 드랍한다
        if (result.Items.Count == 0 && pending.Count == 0 && AllEnemiesDead())
        {
            result = DropRoller.Roll(enemy.Data.DropTable, context, rules, true, random);
        }

        PityCounter = result.PityCounter;
        PreviousItem = result.LastItem;
        for (int i = 0; i < result.Items.Count; i++)
        {
            pending.Add(result.Items[i]);
            views.Add(CreateView(result.Items[i], enemy.transform.position + Vector3.right * (i * iconSpacing)));
        }
    }

    private void OnWaveCleared(WaveResult result)
    {
        if (pending.Count == 0)
        {
            Finish(Array.Empty<ItemDataSO>());
            return;
        }

        IsCollecting = true;
        collectTimer = balance != null ? balance.CollectDuration : 0f;
        Vector3 target = GetCollectTarget();
        foreach (DropView view in views) view.StartCollect(target, collectTimer);
    }

    //새 웨이브가 시작되면 회수하지 못한 잔여 드랍을 정리한다
    private void OnWaveStarted(int waveIndex)
    {
        ClearViews();
        pending.Clear();
        IsCollecting = false;
    }

    private void FinishCollect()
    {
        List<ItemDataSO> items = new(pending);
        Finish(items);
    }

    private void Finish(IReadOnlyList<ItemDataSO> items)
    {
        ClearViews();
        pending.Clear();
        IsCollecting = false;

        if (items.Count > 0 && inventory != null) inventory.Acquire(items);
        OnCollectFinished?.Invoke();
    }

    private bool AllEnemiesDead()
    {
        if (battle == null) return false;

        foreach (EnemyView enemy in battle.Enemies)
        {
            if (enemy.Actor != null && enemy.Actor.IsAlive) return false;
        }
        return true;
    }

    private DropContext BuildContext()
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
        return new DropContext(weapons, relics, PreviousItem, PityCounter);
    }

    private Vector3 GetCollectTarget()
    {
        if (squad != null && squad.Units.Count > 0) return squad.Units[0].transform.position;
        return views.Count > 0 ? views[0].transform.position : Vector3.zero;
    }

    private DropView CreateView(ItemDataSO item, Vector3 position)
    {
        GameObject viewObject = new("Drop");
        if (viewRoot != null) viewObject.transform.SetParent(viewRoot, false);

        DropView view = viewObject.AddComponent<DropView>();
        view.Initialize(item, GetRarityColor(item.Rarity), position);
        return view;
    }

    private Color GetRarityColor(RarityType rarity)
    {
        int index = (int)rarity;
        return rarityColors != null && index < rarityColors.Length ? rarityColors[index] : Color.white;
    }

    private void ClearViews()
    {
        foreach (DropView view in views)
        {
            if (view == null) continue;

            if (Application.isPlaying) Destroy(view.gameObject);
            else DestroyImmediate(view.gameObject);
        }
        views.Clear();
    }
}
