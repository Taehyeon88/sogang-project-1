using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

//아군 유닛 표시. 직업 데이터(이름·스프라이트)로 몸체를 그리고, 이동 중에는 걷기 프레임을 반복하며 공격할 때는 공격 프레임을 한 번 재생한다(Animator 없이 스프라이트 교체). 직업에 Spine 스켈레톤이 지정돼 있으면 몸체 스프라이트 대신 자식 SkeletonAnimation이 idle·walk·공격을 재생하고 이동 방향으로 좌우를 뒤집는다(이때 호버 외곽선은 그리지 않는다). Spine 몸체에는 직업색(BodyColor)을 흰색과 섞은 연한 틴트를 곱해 직업을 구분한다. Spine 공격 애니메이션은 지금 공격 방식(무기 방향)이 정한 것을 쓰고, 공격 간격에 맞춰 재생 속도를 바꾼다. 공격을 시작하면 피해(투사체는 발사)까지의 지연을 알려 주고(공격 방식의 타격 이벤트가 애니메이션에 있으면 그 시점, 여러 개면 타격 간격이 일정하도록 구간별 재생 속도를 바꾼다), 투사체는 Spine 화살 뼈(공격 방식이 타격 순서별 뼈를 정하면 그 뼈 — 쌍도끼는 던지는 손의 도끼) 위치에서 나가며, 발사 뒤에는 애니메이션 속 그 무기 슬롯을 애니메이션이 스스로 비울 때까지(없으면 다음 공격까지) 숨긴다. 배치가 바뀐 유닛은 0.5초 발광하고, 호버되면 캐릭터 모양을 따라 외곽선이 그려지며(외곽선 셰이더), 빙고가 완성되면 버프 후광이 뜬다. 발광·강조·후광은 프리팹에 미리 만든 자식을 켜고 끈다. 스프라이트 캔버스는 휘두르는 무기 여백이 커서, 발광·후광·호버 판정은 캔버스 전체가 아니라 가운데 캐릭터 영역(몸 판정 영역)에 맞춘다.
public class UnitView : CombatantView
{
    public int SourceWeaponId { get; private set; } = -1;
    public UnitClassSO UnitClass { get; private set; }
    public int GlowPlayCount { get; private set; }
    public int BuffEffectPlayCount { get; private set; }
    public bool IsHighlighted => highlight != null && highlight.gameObject.activeSelf;
    public bool IsAttackBuffed { get; private set; }
    public bool UsesProjectile { get; private set; }
    public ProjectileView ProjectilePrefab { get; private set; }
    public int AttackPlayCount { get; private set; }

    //Spine이면 스켈레톤 크기, 아니면 스프라이트 크기
    protected override Vector2 BodySize => spineActive ? spineSize : base.BodySize;

    //몸체 그림 중 실제 캐릭터가 차지하는 크기(월드 단위)
    private Vector2 HitSize => new(BodySize.x * hitWidthRatio, BodySize.y * hitHeightRatio);

    private const float glowSeconds = 0.5f;
    private const float glowGrow = 0.5f;
    private const float buffSeconds = 0.8f;
    private const float buffRise = 0.4f;

    [Header("연출 부품")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private SpriteRenderer buffAura;

    [Header("몸 판정 영역")]
    [SerializeField, Tooltip("몸체 그림 폭 대비 실제 캐릭터 폭 비율. 발광·후광·호버 판정에 쓴다")] private float hitWidthRatio = 0.4f;
    [SerializeField, Tooltip("몸체 그림 높이 대비 실제 캐릭터 높이 비율(발밑부터). 발광·후광·호버 판정에 쓴다")] private float hitHeightRatio = 0.8f;

    [Header("Spine")]
    [SerializeField, Tooltip("Spine 스켈레톤을 그리는 자식(SkeletonAnimation). 직업에 Skeleton이 있을 때만 켜진다")] private SkeletonAnimation spine;
    [SerializeField, Tooltip("정지 중 반복 재생하는 Spine 애니메이션 이름")] private string idleAnimation = "idle";
    [SerializeField, Tooltip("이동 중 반복 재생하는 Spine 애니메이션 이름")] private string walkAnimation = "walk";
    [SerializeField, Tooltip("공격할 때 한 번 재생하는 Spine 애니메이션 이름. 공격 방식이 정한 애니메이션이 없거나 스켈레톤에 없을 때 쓴다")] private string attackAnimation = "attack";
    [SerializeField, Range(0f, 1f), Tooltip("Spine 몸체에 직업색(UnitClassSO.BodyColor)을 섞는 강도. 0 = 원래 색, 1 = 직업색 그대로 곱함")] private float spineTintStrength = 0.45f;
    [SerializeField, Tooltip("투사체가 나가는 Spine 뼈 이름. 스켈레톤에 없으면 몸통 가운데에서 나간다")] private string projectileBone = "arrow";
    [SerializeField, Tooltip("투사체를 쏜 뒤 숨기는 Spine 슬롯 이름(애니메이션 속 화살이 투사체와 겹쳐 보이지 않게)")] private string projectileSlot = "arrow";

    [Header("연출 색")]
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.3f, 0.85f);
    [SerializeField] private Color buffColor = new Color(0.4f, 1f, 0.5f, 0.8f);

    [Header("애니메이션")]
    [SerializeField, Tooltip("걷기 프레임 재생 속도(프레임/초)")] private float walkFramesPerSecond = 8f;
    [SerializeField, Tooltip("공격 프레임을 한 번 재생하는 시간(초)")] private float attackSeconds = 0.3f;
    [SerializeField, Tooltip("공격 간격 대비 공격 연출 비율. 스프라이트: 연출 시간 = min(공격 시간, 비율 ÷ 공격 속도). Spine: 연출 시간 = 비율 ÷ 공격 속도")] private float attackIntervalRatio = 0.9f;

    private Coroutine glowRoutine;
    private Coroutine buffRoutine;
    private Sprite idleSprite;
    private bool attacking;
    private float attackElapsed;
    private float walkElapsed;
    private float lastX;
    private bool spineActive;
    private Vector2 spineSize;
    private float spineFacing = 1f;
    private float spineAttackSeconds;
    private string spineLoop;
    private string modeAttackAnimation;
    private float modeHitTimeRatio;
    private string[] modeHitEvents;
    private string[] modeProjectileBones;
    private string[] modeProjectileSlots;
    private Spine.TrackEntry attackEntry;
    private readonly List<float> hitDelays = new();
    private readonly List<float> eventTimes = new();
    //여러 번 때리는 공격의 구간별 재생: (실제 경과 시간, 애니메이션 시간) 꺾은선. 비어 있으면 일정한 속도로 재생
    private readonly List<Vector2> spineWarp = new();
    //발사 뒤 숨기는 중인 슬롯 이름들
    private readonly List<string> hiddenSlots = new();

    private const float moveEpsilon = 0.0001f;

    //skeleton: 이 유닛을 그릴 Spine 스켈레톤(무기 세대 외형). null이면 직업 기본 스켈레톤
    public void Initialize(CombatActor actor, UnitClassSO unitClass, float groundY, int sourceWeaponId = -1, SkeletonDataAsset skeleton = null)
    {
        SourceWeaponId = sourceWeaponId;
        UnitClass = unitClass;
        SetupSpine(unitClass, skeleton != null ? skeleton : unitClass.Skeleton);
        Build(actor, unitClass.ClassName, unitClass.Sprite, groundY);
        if (!spineActive) FitHighlight();

        idleSprite = BodySprite;
        attacking = false;
        attackElapsed = 0f;
        walkElapsed = 0f;
        lastX = actor.X;
    }

    private void Update()
    {
        if (Application.isPlaying && Actor != null) TickAnimation(Time.deltaTime);
    }

    //Publics
    //공격 연출을 처음부터 재생하고(재생 중이면 다시 시작), 타격마다 피해(투사체는 발사)가 들어갈 때까지의 지연(초)을 순서대로 돌려준다(보통 1개).
    //타격 이벤트가 애니메이션에 있으면 그 시점, 없으면 타격 시점 비율 × 이번 연출 시간. 돌려준 목록은 다음 PlayAttack까지만 유효하다
    public IReadOnlyList<float> PlayAttack()
    {
        AttackPlayCount++;
        attacking = true;
        attackElapsed = 0f;
        hiddenSlots.Clear();
        hitDelays.Clear();
        spineWarp.Clear();
        attackEntry = null;

        if (Actor == null)
        {
            hitDelays.Add(0f);
            return hitDelays;
        }
        if (!spineActive)
        {
            hitDelays.Add(modeHitTimeRatio * GetAttackDuration());
            return hitDelays;
        }

        attackEntry = spine.AnimationState.SetAnimation(0, GetSpineAttackAnimation(), false);
        float length = attackEntry.Animation.Duration;
        spineAttackSeconds = GetSpineAttackSeconds(length, Actor.AttackSpeed, attackIntervalRatio);
        attackEntry.TimeScale = length / spineAttackSeconds;
        spineLoop = null;

        CollectEventTimes(attackEntry.Animation, modeHitEvents, eventTimes);
        if (eventTimes.Count == 0)
        {
            hitDelays.Add(modeHitTimeRatio * spineAttackSeconds);
            return hitDelays;
        }

        float interval = Actor.AttackSpeed > 0f ? 1f / Actor.AttackSpeed : spineAttackSeconds;
        GetSpineHitTiming(length, eventTimes, spineAttackSeconds, interval, hitDelays, spineWarp);
        if (spineWarp.Count > 0) attackEntry.TimeScale = 0f;
        return hitDelays;
    }

    //Spine 타격 시점(실제 초). 이벤트가 1개면 일정한 속도 재생 기준(이벤트 시간 ÷ 길이 × 연출 시간).
    //2개 이상이면 타격 간격을 공격 간격 ÷ 개수로 일정하게 맞추고, 첫 타격 전 구간과 마지막 타격 뒤 구간은 같은 속도가 되게 첫 타격 시점을 정한다.
    //그 꺾은선(실제 시간, 애니메이션 시간)을 warp에 채운다. 연출 시간 안에 담을 수 없으면 일정한 속도 기준으로 돌아간다(warp 비움)
    public static void GetSpineHitTiming(float length, IReadOnlyList<float> eventTimes, float displaySeconds, float interval,
        List<float> hitTimes, List<Vector2> warp)
    {
        hitTimes.Clear();
        warp.Clear();
        int count = eventTimes.Count;
        if (count == 0 || length <= 0f) return;

        float step = interval / count;
        float rest = displaySeconds - (count - 1) * step;
        float head = eventTimes[0];
        float tail = length - eventTimes[count - 1];
        if (count == 1 || rest <= 0f || head + tail <= 0f)
        {
            foreach (float time in eventTimes) hitTimes.Add(time / length * displaySeconds);
            return;
        }

        float first = head * rest / (head + tail);
        warp.Add(new Vector2(0f, 0f));
        for (int i = 0; i < count; i++)
        {
            float hit = first + i * step;
            hitTimes.Add(hit);
            warp.Add(new Vector2(hit, eventTimes[i]));
        }
        warp.Add(new Vector2(displaySeconds, length));
    }

    //꺾은선(실제 시간 → 애니메이션 시간)에서 실제 경과 시간에 해당하는 애니메이션 시간. 범위 밖은 양 끝 값
    public static float WarpAnimationTime(IReadOnlyList<Vector2> warp, float realTime)
    {
        if (warp.Count == 0) return realTime;
        if (realTime <= warp[0].x) return warp[0].y;

        for (int i = 1; i < warp.Count; i++)
        {
            Vector2 from = warp[i - 1];
            Vector2 to = warp[i];
            if (realTime > to.x) continue;

            float span = to.x - from.x;
            return span <= 0f ? to.y : Mathf.Lerp(from.y, to.y, (realTime - from.x) / span);
        }
        return warp[warp.Count - 1].y;
    }

    //hitIndex번째 타격의 투사체가 나가는 월드 좌표: 공격 방식이 정한 뼈 → 기본 화살 뼈 → 몸통 가운데 순으로 있는 것
    public Vector3 GetProjectileOrigin(int hitIndex = 0)
    {
        if (!spineActive) return BodyCenter;

        Spine.Bone bone = spine.Skeleton.FindBone(PickName(modeProjectileBones, hitIndex, projectileBone)) ?? spine.Skeleton.FindBone(projectileBone);
        if (bone == null) return BodyCenter;
        return spine.transform.TransformPoint(new Vector3(bone.AppliedPose.WorldX, bone.AppliedPose.WorldY, 0f));
    }

    //hitIndex번째 투사체를 쐈으니 애니메이션 속 그 무기 슬롯을 숨긴다. 애니메이션이 슬롯을 스스로 비우면(던진 도끼가 사라지는 시점) 숨김을 풀어 이후 다시 쥐는 장면이 보이고,
    //비우지 않으면 다음 공격까지 숨긴다
    public void HideProjectileSlot(int hitIndex = 0)
    {
        string slotName = PickName(modeProjectileSlots, hitIndex, projectileSlot);
        if (!hiddenSlots.Contains(slotName)) hiddenSlots.Add(slotName);
        if (spineActive) ApplyHiddenSlots(false);
    }

    //타격 순서별 이름 목록에서 index번째(넘치면 마지막). 목록이 비었거나 고른 이름이 비었으면 fallback
    public static string PickName(string[] names, int index, string fallback)
    {
        if (names == null || names.Length == 0) return fallback;

        string name = names[Mathf.Clamp(index, 0, names.Length - 1)];
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    //Spine 공격 연출 시간: 공격 간격(비율 ÷ 공격 속도)에 맞춘다(공속이 낮으면 느리게, 높으면 빠르게). 공격 속도가 0 이하면 애니메이션 원래 길이
    public static float GetSpineAttackSeconds(float animationLength, float attackSpeed, float intervalRatio)
    {
        if (attackSpeed <= 0f) return animationLength;
        return intervalRatio / attackSpeed;
    }

    //Spine 몸체 틴트: 흰색과 직업색을 강도만큼 섞는다(알파는 항상 1)
    public static Color GetSpineTint(Color bodyColor, float strength)
    {
        Color tint = Color.Lerp(Color.white, bodyColor, strength);
        tint.a = 1f;
        return tint;
    }

    //좌우 방향: 움직였으면 이동 방향(+1 오른쪽/−1 왼쪽), 거의 안 움직였으면 직전 방향 유지
    public static float GetFacing(float deltaX, float currentFacing)
    {
        if (Mathf.Abs(deltaX) <= moveEpsilon) return currentFacing;
        return deltaX > 0f ? 1f : -1f;
    }

    //공격 중이면 공격 프레임, 이동 중이면 걷기 프레임 반복, 아니면 기본 스프라이트를 몸체에 넣는다
    public void TickAnimation(float dt)
    {
        if (Actor == null || Body == null) return;

        if (spineActive)
        {
            TickSpine(dt);
            return;
        }

        Sprite[] attackFrames = UnitClass != null ? UnitClass.AttackFrames : null;
        Sprite[] walkFrames = UnitClass != null ? UnitClass.WalkFrames : null;
        bool moving = Mathf.Abs(Actor.X - lastX) > moveEpsilon;
        lastX = Actor.X;

        if (attacking && (attackFrames == null || attackFrames.Length == 0 || attackElapsed >= GetAttackDuration()))
            attacking = false;

        Sprite frame = idleSprite;
        if (attacking)
        {
            float duration = GetAttackDuration();
            int index = Mathf.Min(attackFrames.Length - 1, (int)(attackElapsed / duration * attackFrames.Length));
            frame = attackFrames[index];
            attackElapsed += dt;
            walkElapsed = 0f;
        }
        else if (moving && walkFrames != null && walkFrames.Length > 0)
        {
            int index = (int)(walkElapsed * walkFramesPerSecond) % walkFrames.Length;
            frame = walkFrames[index];
            walkElapsed += dt;
        }
        else
        {
            walkElapsed = 0f;
        }

        if (frame != null && Body.sprite != frame)
        {
            Body.sprite = frame;
            FitHighlight();
        }
    }

    //배치가 바뀐 유닛 표시: 몸체 뒤 후광이 커지며 옅어진다(unscaled time, 재생은 Play 모드에서만)
    public void PlayChangeGlow()
    {
        GlowPlayCount++;
        if (!Application.isPlaying) return;

        if (glowRoutine != null) StopCoroutine(glowRoutine);
        glowRoutine = StartCoroutine(GlowRoutine());
    }

    //빙고 완성 버프 표시: 연두색 후광이 위로 번지며 옅어진다(unscaled time, 재생은 Play 모드에서만)
    public void PlayBuffEffect()
    {
        BuffEffectPlayCount++;
        if (!Application.isPlaying) return;

        if (buffRoutine != null) StopCoroutine(buffRoutine);
        buffRoutine = StartCoroutine(BuffRoutine());
    }

    //호버 강조: 몸체 뒤의 노란 외곽 사각형을 켜고 끈다
    public void SetHighlighted(bool highlighted)
    {
        if (highlight != null) highlight.gameObject.SetActive(highlighted && !spineActive);
    }

    //풀 반납 시 발광·후광·강조를 끄고 원본 무기·버프 기록을 지운다
    public override void ResetForReuse()
    {
        base.ResetForReuse();
        glowRoutine = null;
        buffRoutine = null;
        if (glow != null) glow.gameObject.SetActive(false);
        if (buffAura != null) buffAura.gameObject.SetActive(false);
        if (highlight != null) highlight.gameObject.SetActive(false);

        SourceWeaponId = -1;
        UnitClass = null;
        IsAttackBuffed = false;
        UsesProjectile = false;
        ProjectilePrefab = null;
        GlowPlayCount = 0;
        BuffEffectPlayCount = 0;
        AttackPlayCount = 0;
        attacking = false;
        attackElapsed = 0f;
        walkElapsed = 0f;
        idleSprite = null;
        spineActive = false;
        spineFacing = 1f;
        spineLoop = null;
        modeAttackAnimation = null;
        modeHitTimeRatio = 0f;
        modeHitEvents = null;
        modeProjectileBones = null;
        modeProjectileSlots = null;
        attackEntry = null;
        spineWarp.Clear();
        hiddenSlots.Clear();
        if (spine != null) spine.gameObject.SetActive(false);
        if (Body != null) Body.enabled = true;
    }

    //시너지로 공격력이 기본보다 오른 유닛인지(이 유닛이 낸 피해 숫자의 색을 바꾼다)
    public void SetAttackBuffed(bool buffed)
    {
        IsAttackBuffed = buffed;
    }

    //지금 공격 방식(무기 방향)을 반영한다: 투사체 발사 여부·프리팹·발사 뼈·숨길 슬롯(전투에서 발사에 쓴다)과 Spine 공격 애니메이션
    public void SetAttackMode(AttackModeSO mode)
    {
        UsesProjectile = mode != null && mode.UseProjectile;
        ProjectilePrefab = mode != null ? mode.ProjectilePrefab : null;
        modeProjectileBones = mode != null ? mode.ProjectileBones : null;
        modeProjectileSlots = mode != null ? mode.ProjectileSlots : null;
        modeAttackAnimation = mode != null ? mode.SpineAnimation : null;
        modeHitTimeRatio = mode != null ? mode.HitTimeRatio : 0f;
        modeHitEvents = mode != null ? mode.HitEvents : null;
    }

    //월드 좌표가 보이는 몸 판정 영역 위인지(호버 판정)
    public bool ContainsWorldPoint(Vector3 worldPoint)
    {
        if (!IsVisible || Body == null) return false;

        Bounds bounds = GetHitBounds();
        return worldPoint.x >= bounds.min.x && worldPoint.x <= bounds.max.x
            && worldPoint.y >= bounds.min.y && worldPoint.y <= bounds.max.y;
    }

    //몸 판정 영역의 화면 사각형(팝업 위치용)
    public Rect GetScreenRect(Camera camera)
    {
        Bounds bounds = GetHitBounds();
        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    //Privates
    //몸 판정 영역의 월드 경계: 몸체 가운데 x, 발밑(피벗이 아래 가운데)부터 판정 높이까지
    private Bounds GetHitBounds()
    {
        Bounds body = spineActive
            ? new Bounds(transform.position + Vector3.up * (spineSize.y * 0.5f), new Vector3(spineSize.x, spineSize.y, 0.1f))
            : Body.bounds;
        Vector2 size = HitSize;
        return new Bounds(new Vector3(body.center.x, body.min.y + size.y * 0.5f, body.center.z), new Vector3(size.x, size.y, body.size.z));
    }

    //직업에 스켈레톤이 있으면 Spine을 켜고 몸체 스프라이트를 끈다(없으면 반대). 몸 크기는 스켈레톤 크기 × 배율
    private void SetupSpine(UnitClassSO unitClass, SkeletonDataAsset skeleton)
    {
        spineActive = spine != null && skeleton != null;
        if (spine != null) spine.gameObject.SetActive(spineActive);
        if (Body != null) Body.enabled = !spineActive;
        spineFacing = 1f;
        spineLoop = null;
        if (!spineActive) return;

        spine.skeletonDataAsset = skeleton;
        spine.transform.localScale = Vector3.one * unitClass.SkeletonScale;
        spine.Initialize(true);
        Color tint = GetSpineTint(unitClass.BodyColor, spineTintStrength);
        spine.Skeleton.SetColor(tint.r, tint.g, tint.b, tint.a);
        spine.UpdateLocal -= OnSpineUpdateLocal;
        spine.UpdateLocal += OnSpineUpdateLocal;
        spine.Skeleton.ScaleX = spineFacing;
        Spine.SkeletonData data = spine.Skeleton.Data;
        spineSize = new Vector2(data.Width, data.Height) * skeleton.scale * unitClass.SkeletonScale;
        SetSpineLoop(idleAnimation);
    }

    //공격 중이 아니면 이동 여부에 따라 walk/idle을 반복하고, 이동 방향으로 좌우를 뒤집는다
    private void TickSpine(float dt)
    {
        float deltaX = Actor.X - lastX;
        lastX = Actor.X;
        spineFacing = GetFacing(deltaX, spineFacing);
        spine.Skeleton.ScaleX = spineFacing;

        if (attacking)
        {
            attackElapsed += dt;
            if (attackElapsed < spineAttackSeconds)
            {
                if (spineWarp.Count > 0 && attackEntry != null) attackEntry.TrackTime = WarpAnimationTime(spineWarp, attackElapsed);
                return;
            }
            attacking = false;
        }

        SetSpineLoop(Mathf.Abs(deltaX) > moveEpsilon ? walkAnimation : idleAnimation);
    }

    //애니메이션 속 이벤트 가운데 이름이 names에 있는 것의 시간을 오름차순으로 모은다
    private static void CollectEventTimes(Spine.Animation animation, string[] names, List<float> times)
    {
        times.Clear();
        if (names == null || names.Length == 0) return;

        foreach (Spine.Timeline timeline in animation.Timelines)
        {
            if (timeline is not Spine.EventTimeline eventTimeline) continue;

            foreach (Spine.Event spineEvent in eventTimeline.Events)
            {
                if (System.Array.IndexOf(names, spineEvent.Data.Name) >= 0) times.Add(spineEvent.Time);
            }
        }
        times.Sort();
    }

    //애니메이션이 슬롯 attachment를 매 프레임 다시 켜므로, 숨김 중이면 애니메이션 적용 직후(월드 변환 전)마다 다시 끈다.
    //이때 애니메이션이 이미 비운 슬롯은 숨김을 푼다
    private void OnSpineUpdateLocal(ISkeletonRenderer skeletonRenderer)
    {
        if (hiddenSlots.Count > 0) ApplyHiddenSlots(true);
    }

    //이번 프레임 렌더(AppliedPose)와 다음 갱신(Pose) 모두에서 숨길 슬롯의 attachment를 끈다. releaseCleared면 애니메이션이 비운 슬롯·없는 슬롯은 목록에서 뺀다
    private void ApplyHiddenSlots(bool releaseCleared)
    {
        for (int i = hiddenSlots.Count - 1; i >= 0; i--)
        {
            Spine.Slot slot = spine.Skeleton.FindSlot(hiddenSlots[i]);
            if (slot == null || (releaseCleared && slot.Pose.Attachment == null))
            {
                hiddenSlots.RemoveAt(i);
                continue;
            }

            slot.Pose.Attachment = null;
            slot.AppliedPose.Attachment = null;
        }
    }

    //공격 방식이 정한 애니메이션이 스켈레톤에 있으면 그것, 없으면 기본 공격 애니메이션
    private string GetSpineAttackAnimation()
    {
        if (!string.IsNullOrEmpty(modeAttackAnimation) && spine.Skeleton.Data.FindAnimation(modeAttackAnimation) != null)
            return modeAttackAnimation;
        return attackAnimation;
    }

    private void SetSpineLoop(string animationName)
    {
        if (spineLoop == animationName) return;

        spineLoop = animationName;
        spine.AnimationState.SetAnimation(0, animationName, true);
    }

    //공격 연출 시간: 공격 간격을 넘지 않게 제한한다
    private float GetAttackDuration()
    {
        if (Actor.AttackSpeed <= 0f) return attackSeconds;
        return Mathf.Min(attackSeconds, attackIntervalRatio / Actor.AttackSpeed);
    }

    //강조 외곽선 렌더러를 몸체와 같은 스프라이트·스케일·위치로 맞춘다(외곽선 셰이더가 캐릭터 모양을 따라 선을 그린다). 초기화와 프레임이 바뀔 때마다
    private void FitHighlight()
    {
        if (highlight == null) return;

        highlight.sprite = Body.sprite;
        highlight.transform.localScale = Body.transform.localScale;
        highlight.transform.localPosition = Body.transform.localPosition;
    }

    private IEnumerator GlowRoutine()
    {
        if (glow == null) yield break;
        glow.gameObject.SetActive(true);

        Vector2 size = HitSize;
        float elapsed = 0f;
        while (elapsed < glowSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / glowSeconds);

            glow.transform.localScale = new Vector3(size.x * (1.4f + glowGrow * t), size.y * (1.1f + glowGrow * t * 0.5f), 1f);
            Color color = glowColor;
            color.a = glowColor.a * (1f - t);
            glow.color = color;
            yield return null;
        }

        glow.gameObject.SetActive(false);
        glowRoutine = null;
    }

    private IEnumerator BuffRoutine()
    {
        if (buffAura == null) yield break;
        buffAura.gameObject.SetActive(true);

        Vector2 size = HitSize;
        float elapsed = 0f;
        while (elapsed < buffSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / buffSeconds);

            buffAura.transform.localScale = new Vector3(size.x * 1.5f, size.y * (1.1f + 0.6f * t), 1f);
            buffAura.transform.localPosition = new Vector3(0f, buffRise * t, 0f);
            Color color = buffColor;
            color.a = buffColor.a * (1f - t);
            buffAura.color = color;
            yield return null;
        }

        buffAura.gameObject.SetActive(false);
        buffRoutine = null;
    }
}
