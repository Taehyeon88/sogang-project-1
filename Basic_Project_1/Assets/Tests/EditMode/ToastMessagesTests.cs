using NUnit.Framework;
using UnityEngine;

//F10a ToastMessages 검증. 결과별 문구, 받침에 따른 을/를, 한글이 아닐 때 을(를)을 확인한다.
public class ToastMessagesTests
{
    private static readonly Vector2Int[] cell1 = { new Vector2Int(0, 0) };

    private static WeaponItemSO Item(string name)
    {
        return TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: name);
    }

    [Test]
    public void 배치_문구다()
    {
        AcquireResult result = AcquireResult.Placed(new ItemInstance(1, Item("활")), 1, Vector2Int.zero, 0);

        Assert.AreEqual("+ 활 획득 (자동 배치)", ToastMessages.Acquired(result));
    }

    [Test]
    public void 대기_문구다()
    {
        AcquireResult result = AcquireResult.Tray(new ItemInstance(1, Item("활")), 0);

        Assert.AreEqual("활 → 대기 슬롯", ToastMessages.Acquired(result));
    }

    [Test]
    public void 버림_문구는_받침_있으면_을이다()
    {
        AcquireResult result = AcquireResult.Discarded(new ItemInstance(1, Item("활")));

        Assert.AreEqual("대기 슬롯이 가득 차 활을 버렸습니다", ToastMessages.Acquired(result));
    }

    [Test]
    public void 버림_문구는_받침_없으면_를이다()
    {
        AcquireResult result = AcquireResult.Discarded(new ItemInstance(1, Item("지팡이")));

        Assert.AreEqual("대기 슬롯이 가득 차 지팡이를 버렸습니다", ToastMessages.Acquired(result));
    }

    [Test]
    public void 한글이_아니면_을_괄호_를이다()
    {
        Assert.AreEqual("을(를)", ToastMessages.ObjectParticle("Bow"));
        Assert.AreEqual("을(를)", ToastMessages.ObjectParticle(""));
    }

    [Test]
    public void 휴지통_버림_문구는_받침에_따라_을_를을_고른다()
    {
        Assert.AreEqual("활을 버렸습니다", ToastMessages.Discarded(Item("활")));
        Assert.AreEqual("지팡이를 버렸습니다", ToastMessages.Discarded(Item("지팡이")));
    }

    [Test]
    public void 휴지통_확인_문구는_버릴까요로_끝난다()
    {
        Assert.AreEqual("활을 버릴까요?", ToastMessages.DiscardConfirm(Item("활")));
        Assert.AreEqual("지팡이를 버릴까요?", ToastMessages.DiscardConfirm(Item("지팡이")));
    }

    [Test]
    public void 이름이_비면_Id를_쓴다()
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        UnityEditor.SerializedObject obj = new(item);
        obj.FindProperty("<Id>k__BackingField").stringValue = "bow_01";
        obj.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual("bow_01 → 대기 슬롯", ToastMessages.Acquired(AcquireResult.Tray(new ItemInstance(1, item), 0)));
    }
}
