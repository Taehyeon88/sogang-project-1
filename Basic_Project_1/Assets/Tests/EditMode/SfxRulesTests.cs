using NUnit.Framework;

//F22 SfxRules 검증. 재질 매핑, 빙고 피치, 쿨다운 경계, 포커스·백그라운드·볼륨 조합을 확인한다.
public class SfxRulesTests
{
    [Test]
    public void 아이템_종류별_재질이_정해진다()
    {
        Assert.AreEqual(SfxMaterialType.METAL, SfxRules.MaterialOf(ItemCategoryType.WEAPON));
        Assert.AreEqual(SfxMaterialType.STONE, SfxRules.MaterialOf(ItemCategoryType.RELIC));
        Assert.AreEqual(SfxMaterialType.WOOD, SfxRules.MaterialOf(ItemCategoryType.SUPPORT));
    }

    [Test]
    public void 빙고_피치는_1줄이_1이고_줄당_step만큼_오른다()
    {
        Assert.AreEqual(1f, SfxRules.BingoPitch(1, 0.08f), 0.0001f);
        Assert.AreEqual(1.08f, SfxRules.BingoPitch(2, 0.08f), 0.0001f);
        Assert.AreEqual(1.16f, SfxRules.BingoPitch(3, 0.08f), 0.0001f);
    }

    [Test]
    public void 빙고_피치는_줄_수_0_이하나_step_0_이하면_1이다()
    {
        Assert.AreEqual(1f, SfxRules.BingoPitch(0, 0.08f), 0.0001f);
        Assert.AreEqual(1f, SfxRules.BingoPitch(-2, 0.08f), 0.0001f);
        Assert.AreEqual(1f, SfxRules.BingoPitch(3, 0f), 0.0001f);
        Assert.AreEqual(1f, SfxRules.BingoPitch(3, -0.5f), 0.0001f);
    }

    [Test]
    public void 쿨다운은_경계_시각부터_재생할_수_있다()
    {
        Assert.IsFalse(SfxRules.IsOffCooldown(1f, 1.25f, 0.5f));
        Assert.IsTrue(SfxRules.IsOffCooldown(1f, 1.5f, 0.5f));
        Assert.IsTrue(SfxRules.IsOffCooldown(1f, 2f, 0.05f));
        Assert.IsTrue(SfxRules.IsOffCooldown(float.NegativeInfinity, 0f, 0.05f));
    }

    [Test]
    public void 볼륨은_0에서_1로_맞춘다()
    {
        Assert.AreEqual(0.4f, SfxRules.EffectiveVolume(0.4f, true, true), 0.0001f);
        Assert.AreEqual(1f, SfxRules.EffectiveVolume(2f, true, true), 0.0001f);
        Assert.AreEqual(0f, SfxRules.EffectiveVolume(-1f, true, true), 0.0001f);
    }

    [Test]
    public void 포커스가_없고_백그라운드가_꺼져_있으면_0이다()
    {
        Assert.AreEqual(0.7f, SfxRules.EffectiveVolume(0.7f, true, true), 0.0001f);
        Assert.AreEqual(0.7f, SfxRules.EffectiveVolume(0.7f, true, false), 0.0001f);
        Assert.AreEqual(0.7f, SfxRules.EffectiveVolume(0.7f, false, true), 0.0001f);
        Assert.AreEqual(0f, SfxRules.EffectiveVolume(0.7f, false, false), 0.0001f);
    }
}
