using NUnit.Framework;
using UnityEngine;

public class SmokeTests
{
    [Test]
    public void GameBalanceSO_기본값이_기획서와_일치한다()
    {
        GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();

        Assert.AreEqual(8, balance.GridWidth);
        Assert.AreEqual(8, balance.GridHeight);
        Assert.AreEqual(18, balance.TrayCapacity);
        Assert.AreEqual(4, balance.MaxUnitsPerWeapon);
        Assert.AreEqual(10, balance.MinDamage);
        Assert.AreEqual(15, balance.PityThreshold);

        Object.DestroyImmediate(balance);
    }
}
