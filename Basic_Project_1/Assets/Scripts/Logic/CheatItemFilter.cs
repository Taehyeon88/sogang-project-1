using System.Collections.Generic;

//치트 지급 대상 거르기(순수 함수). 지급 목록에서 이미 가진 아이템·중복·null을 빼고 아직 없는 아이템만 목록 순서대로 돌려준다.
public static class CheatItemFilter
{
    public static List<ItemDataSO> FilterMissing(IReadOnlyList<ItemDataSO> wanted, IEnumerable<ItemDataSO> owned)
    {
        HashSet<ItemDataSO> skip = new();
        if (owned != null)
        {
            foreach (ItemDataSO item in owned)
            {
                if (item != null) skip.Add(item);
            }
        }

        List<ItemDataSO> result = new();
        if (wanted == null) return result;

        foreach (ItemDataSO item in wanted)
        {
            if (item == null || !skip.Add(item)) continue;

            result.Add(item);
        }
        return result;
    }
}
