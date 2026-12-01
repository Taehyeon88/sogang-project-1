using System.Collections.Generic;

//드랍 굴림 결과. 나온 아이템 목록과 굴림 뒤 갱신된 천장 카운터·직전 아이템(다음 굴림 입력으로 이어진다).
public class DropRollResult
{
    public IReadOnlyList<ItemDataSO> Items { get; }
    public int PityCounter { get; }
    public ItemDataSO LastItem { get; }

    public DropRollResult(IReadOnlyList<ItemDataSO> items, int pityCounter, ItemDataSO lastItem)
    {
        Items = items;
        PityCounter = pityCounter;
        LastItem = lastItem;
    }
}
