using System;
using System.Collections.Generic;
using UnityEngine;

//전투 시스템. 웨이브가 시작될 때 격자 스냅샷으로 아군 유닛을, 웨이브 데이터로 적을 만들고, 매 틱 타깃팅·이동·공격을 진행해 전멸 시 총 피해량과 처치 시간을 기록한다.
public class BattleSystem : Singleton<BattleSystem>
{
    public event Action<WaveResult> OnWaveCleared;
    public event Action<EnemyView> OnEnemyKilled;
    public event Action<float> OnUnitDamaged;
    public WaveStateType State { get; private set; }
    public int WaveIndex { get; private set; }
    public IReadOnlyList<UnitView> Units => units;
    public IReadOnlyList<EnemyView> Enemies => enemies;

    [Header("참조")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private GameBalanceSO balance;
    [SerializeField] private WaveDataSO wave;
    [SerializeField] private Transform viewRoot;

    [Header("월드 배치")]
    [SerializeField] private float groundY = -4.6f;
    [SerializeField] private float unitStartX = -6f;
    [SerializeField] private float unitSpacing = 0.5f;
    [SerializeField] private float enemyStartX = 4.5f;

    private readonly List<UnitView> units = new();
    private readonly List<EnemyView> enemies = new();
    private readonly List<CombatActor> enemyActors = new();
    private readonly Dictionary<CombatActor, EnemyView> enemyByActor = new();
    private float elapsed;
    private float waveDamage;
    private float nextWaveTimer;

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
        if (inventory == null || balance == null || wave == null)
        {
            Debug.LogError("[BattleSystem] 참조가 비어 있음(inventory / balance / wave)");
            return;
        }

        WaveIndex++;
        ClearViews();
        BuildEnemies();
        BuildUnits();
        elapsed = 0f;
        waveDamage = 0f;
        State = WaveStateType.ENGAGE;
    }

    public void Tick(float dt)
    {
        if (State == WaveStateType.NEXT)
        {
            nextWaveTimer -= dt;
            if (nextWaveTimer <= 0f) StartWave();
            return;
        }

        if (State != WaveStateType.ENGAGE || units.Count == 0 || enemies.Count == 0) return;

        elapsed += dt;
        foreach (UnitView unit in units)
        {
            StepUnit(unit.Actor, dt);
        }
        RefreshViews();

        if (AllEnemiesDead()) ClearWave();
    }

    //Privates
    private void BuildEnemies()
    {
        for (int i = 0; i < wave.Enemies.Count; i++)
        {
            EnemyDataSO data = wave.Enemies[i];
            float x = enemyStartX + i * wave.SpawnSpacing;
            CombatActor actor = new(data.MaxHP, 0f, data.Defense, 0f, 0f, 0f, 1f, x);

            EnemyView view = CreateView<EnemyView>("Enemy");
            view.Initialize(actor, data, groundY);
            enemies.Add(view);
            enemyActors.Add(actor);
            enemyByActor[actor] = view;
        }
    }

    private void BuildUnits()
    {
        LayoutSnapshot snapshot = inventory.Current;
        if (snapshot == null) return;

        foreach (WeaponSynergy synergy in snapshot.Synergy.Weapons)
        {
            WeaponItemSO weapon = synergy.Weapon.Data as WeaponItemSO;
            if (weapon == null || weapon.UnitClass == null) continue;

            UnitStats stats = synergy.FinalStats;
            for (int i = 0; i < synergy.Headcount; i++)
            {
                float x = unitStartX - units.Count * unitSpacing;
                CombatActor actor = new(stats.MaxHP, stats.Attack, stats.Defense, stats.AttackSpeed,
                    stats.AttackRange, stats.MoveSpeed, synergy.DamageMultiplier, x);

                UnitView view = CreateView<UnitView>("Unit");
                view.Initialize(actor, weapon.UnitClass, groundY);
                units.Add(view);
            }
        }
    }

    private T CreateView<T>(string objectName) where T : CombatantView
    {
        GameObject viewObject = new(objectName);
        if (viewRoot != null) viewObject.transform.SetParent(viewRoot, false);
        return viewObject.AddComponent<T>();
    }

    private void StepUnit(CombatActor actor, float dt)
    {
        CombatActor target = TargetSelector.FindNearest(actor, enemyActors);
        if (target == null) return;

        CombatTickResult result = actor.Tick(dt, target, balance.MinDamage);
        if (!result.Attacked) return;

        waveDamage += result.AppliedDamage;
        OnUnitDamaged?.Invoke(result.AppliedDamage);

        EnemyView enemyView = enemyByActor[target];
        enemyView.ShowDamage(result.Damage);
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

    private void ClearWave()
    {
        State = WaveStateType.NEXT;
        nextWaveTimer = balance.WaveDelay;

        WaveResult result = new(WaveIndex, waveDamage, elapsed, units.Count);
        Debug.Log($"[Battle] 웨이브 {result.WaveIndex} 클리어 — 총 피해량 {result.TotalDamage:F1}, 처치 시간 {result.ClearTime:F2}초, 유닛 {result.UnitCount}명");
        OnWaveCleared?.Invoke(result);
    }

    private void RefreshViews()
    {
        foreach (UnitView unit in units) unit.Refresh();
        foreach (EnemyView enemy in enemies) enemy.Refresh();
    }

    private void ClearViews()
    {
        foreach (UnitView unit in units) DestroyObject(unit.gameObject);
        foreach (EnemyView enemy in enemies) DestroyObject(enemy.gameObject);
        units.Clear();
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
