using System.Collections.Generic;

//획득 큐. 들어온 아이템을 희귀도 높은 순으로, 같은 희귀도는 들어온 순으로 꺼낸다(좋은 아이템이 먼저 빈칸을 차지하게 함).
public class AcquisitionQueue
{
    public int Count => entries.Count;

    private readonly List<ItemDataSO> entries = new();

    //Publics
    public void Enqueue(ItemDataSO item)
    {
        if (item != null) entries.Add(item);
    }

    public bool TryDequeue(out ItemDataSO item)
    {
        item = null;
        if (entries.Count == 0) return false;

        int best = 0;
        for (int i = 1; i < entries.Count; i++)
        {
            if (entries[i].Rarity > entries[best].Rarity) best = i;
        }

        item = entries[best];
        entries.RemoveAt(best);
        return true;
    }
}
