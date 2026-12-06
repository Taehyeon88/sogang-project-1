using NUnit.Framework;

//WindowedOptimizationGuard 값 조립 검증. 다른 항목은 유지하고 SwapEffectUpgradeEnable만 0으로 바꾸는지, 꺼짐 판정이 맞는지 확인한다(레지스트리 읽기·쓰기는 Windows 빌드 전용이라 여기서 다루지 않는다).
public class WindowedOptimizationGuardTests
{
    [Test]
    public void 값이_없으면_끔_항목만_만든다()
    {
        Assert.AreEqual("SwapEffectUpgradeEnable=0;", WindowedOptimizationGuard.WithUpgradeDisabled(null));
    }

    [Test]
    public void 켜짐_항목은_끔으로_바꾸고_다른_항목은_유지한다()
    {
        Assert.AreEqual("GpuPreference=2;SwapEffectUpgradeEnable=0;", WindowedOptimizationGuard.WithUpgradeDisabled(";SwapEffectUpgradeEnable=1;GpuPreference=2;"));
    }

    [Test]
    public void 끔_항목이_있어야_꺼진_것으로_본다()
    {
        Assert.IsTrue(WindowedOptimizationGuard.IsUpgradeDisabled("SwapEffectUpgradeEnable=0;GpuPreference=0;"));
        Assert.IsTrue(WindowedOptimizationGuard.IsUpgradeDisabled("GpuPreference=0;SwapEffectUpgradeEnable=0;"));
        Assert.IsFalse(WindowedOptimizationGuard.IsUpgradeDisabled("SwapEffectUpgradeEnable=1;"));
        Assert.IsFalse(WindowedOptimizationGuard.IsUpgradeDisabled("GpuPreference=0;"));
        Assert.IsFalse(WindowedOptimizationGuard.IsUpgradeDisabled(null));
    }
}
