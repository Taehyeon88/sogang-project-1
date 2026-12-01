using System;
using System.Collections.Generic;
using UnityEngine;

//전투 시스템. 웨이브 데이터로 적을 만들고, 부대(SquadSystem)의 유닛이 매 틱 타깃팅·이동·공격을 진행해 전멸 시 총 피해량과 처치 시간을 기록한다. 드랍 회수 시스템이 있으면 회수가 끝날 때까지 COLLECT 상태로 기다린다.
public class BattleSystem : Singleton<BattleSystem>
{
    public event Action<int> OnWaveStarted;
    public event Action<WaveResult> OnWaveCleared;
    public event Action<EnemyView> OnEnemyKilled;
    public event Action<float> OnUnitDamaged;
    public WaveStateType State { get; private set; }
    public int WaveIndex { get; private set; }
    public float WaveElapsed => elapsed;
    public float WaveDamage => waveDamage;
    public IReadOnlyList<UnitView> Units => squad != null ? squad.Units : Array.Empty<UnitView>();
    public IReadOnlyList<EnemyView> Enemies => enemies;

    [Header("참조")]
    [SerializeField] private SquadSystem squad;
    [SerializeField] private GameBalanceSO balance;
    [SerializeField] private WaveDataSO wave;
    [SerializeField] private Transform viewRoot;
    [SerializeField] private LootSystem loot;

    [Header("월드 배치")]
    [SerializeField] private float enemyStartX = 4.5f;

    private readonly List<EnemyView> enemies = new();
    private readonly List<CombatActor> enemyActors = new();
    private readonly Dictionary<CombatActor, EnemyView> enemyByActor = new();
    private float elapsed;
    private float waveDamage;
    private float nextWaveTimer;
    private LootSystem subscribedLoot;

    private void OnEnable()
    {
        subscribedLoot = loot;
        if (subscribedLoot != null) subscribedLoot.OnCollectFinished += OnCollectFinished;
    }

    private void OnDisable()
    {
        if (subscribedLoot != null) subscribedLoot.OnCollectFinished -= OnCollectFinished;
        subscribedLoot = null;
    }

    private void Start()
    {
        if (cannotInitialize) return;
        StartWave();
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    //Publics
    public void StartWave()
    {
        if (squad == null || balance == null || wave == null)
        {
            Debug.LogError("[BattleSystem] 참조가 비어 있음(squad / balance / wave)");
            return;
        }

        WaveIndex++;
        ClearEnemies();
        BuildEnemies();
        squad.ResetUnits();
        elapsed = 0f;
        waveDamage = 0f;
        State = WaveStateType.ENGAGE;
        OnWaveStarted?.Invoke(WaveIndex);
    }

    public void Tick(float dt)
    {
        if (State == WaveStateType.NEXT)
        {
            nextWaveTimer -= dt;
            if (nextWaveTimer <= 0f) StartWave();
            return;
        }

        IReadOnlyList<UnitView> units = squad != null ? squad.Units : null;
        if (State != WaveStateType.ENGAGE || units == null || units.Count == 0 || enemies.Count == 0) return;

        elapsed += dt;
        foreach (UnitView unit in units)
        {
            StepUnit(unit, dt);
        }
        RefreshViews(units);

        if (AllEnemiesDead()) ClearWave(units.Count);
    }

    //Privates
    private void BuildEnemies()
    {
        for (int i = 0; i < wave.Enemies.Count; i++)
        {
            EnemyDataSO data = wave.Enemies[i];
            float x = enemyStartX + i * wave.SpawnSpacing;
            CombatActor actor = new(data.MaxHP, 0f, data.Defense, 0f, 0f, 0f, 1f, x);

            GameObject viewObject = new("Enemy");
            if (viewRoot != null) viewObject.transform.SetParent(viewRoot, false);
            EnemyView view = viewObject.AddComponent<EnemyView>();
            view.Initialize(actor, data, squad.GroundY);

            enemies.Add(view);
            enemyActors.Add(actor);
            enemyByActor[actor] = view;
        }
    }

    private void StepUnit(UnitView unit, float dt)
    {
        CombatActor actor = unit.Actor;
        CombatActor target = TargetSelector.FindNearest(actor, enemyActors);
        if (target == null) return;

        CombatTickResult result = actor.Tick(dt, target, balance.MinDamage);
        if (!result.Attacked) return;

        waveDamage += result.AppliedDamage;
        OnUnitDamaged?.Invoke(result.AppliedDamage);

        EnemyView enemyView = enemyByActor[target];
        enemyView.ShowDamage(result.Damage, unit.IsAttackBuffed);
        if (result.TargetKilled) OnEnemyKilled?.Invoke(enemyView);
    }

    private bool AllEnemiesDead()
    {
        foreach (CombatActor actor in enemyActors)
        {
            if (actor.IsAlive) return false;
        }
        return true;
    }

    //회수 시스템이 있으면 COLLECT로 가서 회수 완료 이벤트를 기다리고, 없으면 바로 다음 웨이브 대기로 간다
    private void ClearWave(int unitCount)
    {
        State = loot != null ? WaveStateType.COLLECT : WaveStateType.NEXT;
        nextWaveTimer = balance.WaveDelay;

        WaveResult result = new(WaveIndex, waveDamage, elapsed, unitCount);
        Debug.Log($"[Battle] 웨이브 {result.WaveIndex} 클리어 — 총 피해량 {result.TotalDamage:F1}, 처치 시간 {result.ClearTime:F2}초, 유닛 {result.UnitCount}명");
        OnWaveCleared?.Invoke(result);
    }

    private void OnCollectFinished()
    {
        if (State != WaveStateType.COLLECT) return;

        State = WaveStateType.NEXT;
        nextWaveTimer = balance.WaveDelay;
    }

    private void RefreshViews(IReadOnlyList<UnitView> units)
    {
        foreach (UnitView unit in units) unit.Refresh();
        foreach (EnemyView enemy in enemies) enemy.Refresh();
    }

    private void ClearEnemies()
    {
        foreach (EnemyView enemy in enemies) DestroyObject(enemy.gameObject);
        enemies.Clear();
        enemyActors.Clear();
        enemyByActor.Clear();
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
