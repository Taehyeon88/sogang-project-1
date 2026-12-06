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

        Assert.AreEqual("<color=#FFFFFF>활</color> 획득!", ToastMessages.Acquired(result));
    }

    [Test]
    public void 대기_문구도_배치와_같다()
    {
        AcquireResult result = AcquireResult.Tray(new ItemInstance(1, Item("활")), 0);

        Assert.AreEqual("<color=#FFFFFF>활</color> 획득!", ToastMessages.Acquired(result));
    }

    [Test]
    public void 가득_참_문구는_받침_있으면_을이다()
    {
        AcquireResult result = AcquireResult.Discarded(new ItemInstance(1, Item("활")));

        Assert.AreEqual("창고가 가득 차 <color=#FFFFFF>활</color>을 얻지 못했습니다", ToastMessages.Acquired(result));
    }

    [Test]
    public void 가득_참_문구는_받침_없으면_를이다()
    {
        AcquireResult result = AcquireResult.Discarded(new ItemInstance(1, Item("지팡이")));

        Assert.AreEqual("창고가 가득 차 <color=#FFFFFF>지팡이</color>를 얻지 못했습니다", ToastMessages.Acquired(result));
    }

    [Test]
    public void 이름은_등급표의_등급_색으로_감싼다()
    {
        RarityTableSO table = TestSoFactory.RarityTable();
        ItemInstance epic = new(1, Item("검"), rarity: RarityType.EPIC);

        Assert.AreEqual("<color=#FF0000>검</color> 획득!", ToastMessages.Acquired(AcquireResult.Tray(epic, 0), table));
        Assert.AreEqual("창고가 가득 차 <color=#FF0000>검</color>을 얻지 못했습니다", ToastMessages.Acquired(AcquireResult.Discarded(epic), table));
    }

    [Test]
    public void 등급표가_없으면_흰색이다()
    {
        ItemInstance epic = new(1, Item("검"), rarity: RarityType.EPIC);

        Assert.AreEqual("<color=#FFFFFF>검</color> 획득!", ToastMessages.Acquired(AcquireResult.Tray(epic, 0), null));
    }

    [Test]
    public void 한글이_아니면_을_괄호_를이다()
    {
        Assert.AreEqual("을(를)", ToastMessages.ObjectParticle("Bow"));
        Assert.AreEqual("을(를)", ToastMessages.ObjectParticle(""));
    }

    [Test]
    public void 이름이_비면_Id를_쓴다()
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass());
        UnityEditor.SerializedObject obj = new(item);
        obj.FindProperty("<Id>k__BackingField").stringValue = "bow_01";
        obj.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual("<color=#FFFFFF>bow_01</color> 획득!", ToastMessages.Acquired(AcquireResult.Tray(new ItemInstance(1, item), 0)));
    }

    [Test]
    public void 교체로_밀려난_아이템은_획득이_아니라_창고_이동_문구다()
    {
        WeaponItemSO item = TestSoFactory.Weapon(cell1, TestSoFactory.UnitClass(), displayName: "활");

        Assert.AreEqual("<color=#FFFFFF>활</color> → 창고", ToastMessages.Acquired(AcquireResult.Displaced(new ItemInstance(1, item), 0)));
    }
}
