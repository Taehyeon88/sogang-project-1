using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

//UnitView 스프라이트 프레임 애니메이션 검증. TickAnimation을 직접 호출해 걷기 반복·공격 1회·기본 스프라이트 복귀와, 타격 순서별 투사체 뼈·슬롯 이름 고르기를 확인한다.
public class UnitAnimationTests
{
    private readonly List<GameObject> created = new();
    private readonly List<Object> assets = new();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        created.Clear();
        foreach (Object asset in assets)
        {
            if (asset != null) Object.DestroyImmediate(asset);
        }
        assets.Clear();
    }

    private Sprite MakeSprite()
    {
        Texture2D texture = new(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0f));
        assets.Add(texture);
        assets.Add(sprite);
        return sprite;
    }

    private Sprite[] MakeSprites(int count)
    {
        Sprite[] sprites = new Sprite[count];
        for (int i = 0; i < count; i++) sprites[i] = MakeSprite();
        return sprites;
    }

    private UnitView MakeUnit(CombatActor actor, Sprite idle, Sprite[] walk, Sprite[] attack)
    {
        UnitView view = TestViews.Make<UnitView>(created);
        view.Initialize(actor, TestSoFactory.UnitClass(className: "검사", idleSprite: idle, walkFrames: walk, attackFrames: attack), -4.6f);
        return view;
    }

    //공격 속도 1(간격 1초), 이동 속도 1, 사거리 2
    private static CombatActor Actor(float x)
    {
        return new CombatActor(100f, 10f, 0f, 1f, 2f, 1f, 1f, x);
    }

    //타깃 쪽으로 걸어가게 한다(사거리 밖이라 X가 변한다)
    private static void Move(CombatActor actor)
    {
        CombatActor target = new(100f, 10f, 0f, 1f, 2f, 1f, 1f, 10f);
        actor.TryBeginAttack(0.5f, target, out _);
    }

    [Test]
    public void 정지해_있으면_기본_스프라이트를_보인다()
    {
        Sprite idle = MakeSprite();
        UnitView view = MakeUnit(Actor(0f), idle, MakeSprites(2), MakeSprites(2));

        view.TickAnimation(0.1f);

        Assert.AreSame(idle, view.BodySprite);
    }

    [Test]
    public void 이동하면_걷기_프레임이_시간에_따라_순환한다()
    {
        Sprite idle = MakeSprite();
        Sprite[] walk = MakeSprites(2);
        CombatActor actor = Actor(0f);
        UnitView view = MakeUnit(actor, idle, walk, null);

        //초당 8프레임이면 0.125초가 한 프레임
        Move(actor);
        view.TickAnimation(0.125f);
        Assert.AreSame(walk[0], view.BodySprite);

        Move(actor);
        view.TickAnimation(0.125f);
        Assert.AreSame(walk[1], view.BodySprite);

        Move(actor);
        view.TickAnimation(0.125f);
        Assert.AreSame(walk[0], view.BodySprite);
    }

    [Test]
    public void 이동이_멈추면_기본_스프라이트로_돌아온다()
    {
        Sprite idle = MakeSprite();
        CombatActor actor = Actor(0f);
        UnitView view = MakeUnit(actor, idle, MakeSprites(2), null);
        Move(actor);
        view.TickAnimation(0.01f);

        view.TickAnimation(0.01f);

        Assert.AreSame(idle, view.BodySprite);
    }

    [Test]
    public void PlayAttack은_공격_프레임을_재생하고_끝나면_기본_스프라이트로_돌아온다()
    {
        Sprite idle = MakeSprite();
        Sprite[] attack = MakeSprites(3);
        UnitView view = MakeUnit(Actor(0f), idle, null, attack);

        //연출 시간 0.3초(공격 속도 1이라 간격 0.9초보다 짧음)
        view.PlayAttack();
        view.TickAnimation(0.21f);
        Assert.AreSame(attack[0], view.BodySprite);
        Assert.AreEqual(1, view.AttackPlayCount);

        view.TickAnimation(0.01f);
        Assert.AreSame(attack[2], view.BodySprite);

        view.TickAnimation(0.2f);
        view.TickAnimation(0.01f);
        Assert.AreSame(idle, view.BodySprite);
    }

    [Test]
    public void 공격_연출_시간은_공격_간격을_넘지_않는다()
    {
        Sprite idle = MakeSprite();
        Sprite[] attack = MakeSprites(2);
        CombatActor fast = new(100f, 10f, 0f, 10f, 2f, 1f, 1f, 0f);
        UnitView view = MakeUnit(fast, idle, null, attack);

        view.PlayAttack();
        view.TickAnimation(0.05f);
        view.TickAnimation(0.05f);
        view.TickAnimation(0.05f);

        Assert.AreSame(idle, view.BodySprite);
    }

    [Test]
    public void PlayAttack을_다시_부르면_처음부터_재생한다()
    {
        Sprite[] attack = MakeSprites(2);
        UnitView view = MakeUnit(Actor(0f), MakeSprite(), null, attack);
        view.PlayAttack();
        view.TickAnimation(0.2f);
        view.TickAnimation(0.01f);
        Assert.AreSame(attack[1], view.BodySprite);

        view.PlayAttack();
        view.TickAnimation(0.01f);

        Assert.AreSame(attack[0], view.BodySprite);
        Assert.AreEqual(2, view.AttackPlayCount);
    }

    [Test]
    public void 프레임이_비어_있으면_기본_스프라이트를_유지한다()
    {
        Sprite idle = MakeSprite();
        CombatActor actor = Actor(0f);
        UnitView view = MakeUnit(actor, idle, new Sprite[0], null);

        view.PlayAttack();
        Move(actor);
        Assert.DoesNotThrow(() => view.TickAnimation(0.1f));

        Assert.AreSame(idle, view.BodySprite);
    }

    [Test]
    public void 프레임이_바뀌면_강조_외곽선도_같은_프레임을_따라간다()
    {
        Sprite[] attack = MakeSprites(2);
        UnitView view = MakeUnit(Actor(0f), MakeSprite(), null, attack);
        SpriteRenderer highlight = view.transform.Find("Visual/Highlight").GetComponent<SpriteRenderer>();

        view.PlayAttack();
        view.TickAnimation(0.01f);

        Assert.AreSame(attack[0], view.BodySprite);
        Assert.AreSame(attack[0], highlight.sprite);
    }

    [Test]
    public void PlayAttack은_타격_시점_비율_곱하기_연출_시간을_지연으로_돌려준다()
    {
        UnitView view = MakeUnit(Actor(0f), MakeSprite(), null, MakeSprites(2));
        Assert.AreEqual(0f, view.PlayAttack()[0], 0.0001f);

        //공격 속도 1 → 연출 0.3초(간격 0.9초보다 짧음) × 0.5
        AttackModeSO mode = TestSoFactory.AttackMode("베기", hitTimeRatio: 0.5f);
        assets.Add(mode);
        view.SetAttackMode(mode);
        Assert.AreEqual(0.15f, view.PlayAttack()[0], 0.0001f);
    }

    [Test]
    public void Spine_공격_연출_시간은_공격_간격에_맞춘다()
    {
        Assert.AreEqual(1.8f, UnitView.GetSpineAttackSeconds(0.7f, 0.5f, 0.9f), 0.0001f);
        Assert.AreEqual(0.9f, UnitView.GetSpineAttackSeconds(0.7f, 1f, 0.9f), 0.0001f);
        Assert.AreEqual(0.45f, UnitView.GetSpineAttackSeconds(0.7f, 2f, 0.9f), 0.0001f);
        Assert.AreEqual(0.7f, UnitView.GetSpineAttackSeconds(0.7f, 0f, 0.9f), 0.0001f);
    }

    [Test]
    public void 타격_이벤트가_하나면_일정한_속도_기준_시점이고_구간_재생은_없다()
    {
        List<float> hits = new();
        List<Vector2> warp = new();

        //길이 0.8초 중 0.3초 이벤트, 연출 1.6초 → 0.6초
        UnitView.GetSpineHitTiming(0.8f, new List<float> { 0.3f }, 1.6f, 2f, hits, warp);

        Assert.AreEqual(1, hits.Count);
        Assert.AreEqual(0.6f, hits[0], 0.0001f);
        Assert.AreEqual(0, warp.Count);
    }

    [Test]
    public void 타격_이벤트가_여럿이면_타격_간격이_공격_간격_나누기_개수로_일정하다()
    {
        List<float> hits = new();
        List<Vector2> warp = new();

        //도끼: 길이 1.35초, 이벤트 0.275·0.59초, 공격 간격 1초, 연출 0.9초
        UnitView.GetSpineHitTiming(1.35f, new List<float> { 0.275f, 0.59f }, 0.9f, 1f, hits, warp);

        Assert.AreEqual(2, hits.Count);
        Assert.AreEqual(0.5f, hits[1] - hits[0], 0.0001f);
        //첫 타격 전 구간과 마지막 타격 뒤 구간의 재생 속도가 같다
        float headSpeed = 0.275f / hits[0];
        float tailSpeed = (1.35f - 0.59f) / (0.9f - hits[1]);
        Assert.AreEqual(headSpeed, tailSpeed, 0.0001f);
        //구간 재생: 타격 순간에 애니메이션이 정확히 이벤트 시간에 있다
        Assert.AreEqual(0.275f, UnitView.WarpAnimationTime(warp, hits[0]), 0.0001f);
        Assert.AreEqual(0.59f, UnitView.WarpAnimationTime(warp, hits[1]), 0.0001f);
        Assert.AreEqual(1.35f, UnitView.WarpAnimationTime(warp, 0.9f), 0.0001f);
        Assert.AreEqual(0f, UnitView.WarpAnimationTime(warp, 0f), 0.0001f);
    }

    [Test]
    public void 연출_시간에_일정한_간격을_담을_수_없으면_일정한_속도_기준으로_돌아간다()
    {
        List<float> hits = new();
        List<Vector2> warp = new();

        //간격 2초 ÷ 2 = 1초인데 연출이 0.9초뿐
        UnitView.GetSpineHitTiming(1.35f, new List<float> { 0.275f, 0.59f }, 0.9f, 2f, hits, warp);

        Assert.AreEqual(0, warp.Count);
        Assert.AreEqual(0.275f / 1.35f * 0.9f, hits[0], 0.0001f);
        Assert.AreEqual(0.59f / 1.35f * 0.9f, hits[1], 0.0001f);
    }

    [Test]
    public void Spine_틴트는_흰색과_직업색을_강도만큼_섞고_알파는_1이다()
    {
        Color body = new(0.2f, 0.6f, 1f, 0.5f);

        Color none = UnitView.GetSpineTint(body, 0f);
        Color full = UnitView.GetSpineTint(body, 1f);
        Color half = UnitView.GetSpineTint(body, 0.5f);

        Assert.AreEqual(1f, none.r, 0.0001f);
        Assert.AreEqual(1f, none.b, 0.0001f);
        Assert.AreEqual(0.2f, full.r, 0.0001f);
        Assert.AreEqual(0.6f, full.g, 0.0001f);
        Assert.AreEqual(0.6f, half.r, 0.0001f);
        Assert.AreEqual(0.8f, half.g, 0.0001f);
        Assert.AreEqual(1f, none.a, 0.0001f);
        Assert.AreEqual(1f, full.a, 0.0001f);
        Assert.AreEqual(1f, half.a, 0.0001f);
    }

    [Test]
    public void 좌우_방향은_이동_방향을_따르고_멈추면_직전_방향을_유지한다()
    {
        Assert.AreEqual(-1f, UnitView.GetFacing(-0.5f, 1f));
        Assert.AreEqual(1f, UnitView.GetFacing(0.5f, -1f));
        Assert.AreEqual(-1f, UnitView.GetFacing(0f, -1f));
    }

    [Test]
    public void ResetForReuse는_애니메이션_상태를_지운다()
    {
        Sprite[] attack = MakeSprites(2);
        UnitView view = MakeUnit(Actor(0f), MakeSprite(), null, attack);
        view.PlayAttack();

        view.ResetForReuse();

        Assert.AreEqual(0, view.AttackPlayCount);
        Assert.DoesNotThrow(() => view.TickAnimation(0.1f));
    }

    [Test]
    public void 타격_순서별_이름은_넘치면_마지막_비면_기본값을_쓴다()
    {
        string[] names = { "back-axe", "front-axe" };

        Assert.AreEqual("back-axe", UnitView.PickName(names, 0, "arrow"));
        Assert.AreEqual("front-axe", UnitView.PickName(names, 1, "arrow"));
        Assert.AreEqual("front-axe", UnitView.PickName(names, 5, "arrow"));
        Assert.AreEqual("arrow", UnitView.PickName(null, 0, "arrow"));
        Assert.AreEqual("arrow", UnitView.PickName(new string[0], 1, "arrow"));
        Assert.AreEqual("arrow", UnitView.PickName(new[] { "" }, 0, "arrow"));
    }
}
