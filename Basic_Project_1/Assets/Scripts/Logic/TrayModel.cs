using System;
using System.Collections.Generic;

//대기 슬롯 모델. 용량이 고정된 슬롯 목록으로, 한 칸에 아이템 개체 하나를 담는다(모양 크기와 무관). 빈 칸은 null.
public class TrayModel
{
    public int Capacity { get; }
    public int Count { get; private set; }
    public bool IsFull => Count >= Capacity;
    public bool HasRoom => Count < Capacity;
    public IReadOnlyList<ItemInstance> Slots => slots;

    private readonly ItemInstance[] slots;

    public TrayModel(int capacity)
    {
        if (capacity <= 0) throw new ArgumentException("용량은 1 이상");

        Capacity = capacity;
        slots = new ItemInstance[capacity];
    }

    //Publics
    //첫 빈 칸에 넣는다. 가득 차 있으면 false
    public bool TryAdd(ItemInstance item, out int slotIndex)
    {
        slotIndex = -1;
        if (item == null) return false;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) continue;

            slots[i] = item;
            Count++;
            slotIndex = i;
            return true;
        }
        return false;
    }

    //슬롯의 아이템을 꺼내 칸을 비운다. 범위 밖이거나 빈 칸이면 null
    public ItemInstance Remove(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Length) return null;

        ItemInstance item = slots[slotIndex];
        if (item == null) return null;

        slots[slotIndex] = null;
        Count--;
        return item;
    }
}
