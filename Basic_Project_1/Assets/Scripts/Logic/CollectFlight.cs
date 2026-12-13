using System.Collections.Generic;
using UnityEngine;

//회수 연출 한 건. 드랍이 놓였던 월드 위치와 그 아이템의 획득 결과(어디로 갔는지), 등급 색을 담는다. UI가 이 정보로 점을 날린다.
public readonly struct CollectFlight
{
    public Vector3 WorldStart { get; }
    public AcquireResult Result { get; }
    public Color RarityColor { get; }

    public CollectFlight(Vector3 worldStart, AcquireResult result, Color rarityColor)
    {
        WorldStart = worldStart;
        Result = result;
        RarityColor = rarityColor;
    }

    //Publics
    //획득 결과를 드랍과 짝짓는다. 획득은 등급 높은 순으로 처리돼 결과 순서가 드랍 순서와 다르므로, 같은 아이템·세대·등급(유물은 등급 무시)의 아직 안 쓴 드랍을 앞에서부터 찾아 붙인다. 못 찾으면 마지막 드랍의 위치·색을 쓴다
    public static List<CollectFlight> Build(IReadOnlyList<ItemSpec> specs, IReadOnlyList<Vector3> positions, IReadOnlyList<Color> colors, IReadOnlyList<AcquireResult> results)
    {
        List<CollectFlight> flights = new();
        if (results == null || positions.Count == 0) return flights;

        bool[] used = new bool[specs.Count];
        foreach (AcquireResult result in results)
        {
            int index = positions.Count - 1;
            for (int i = 0; i < specs.Count && i < positions.Count; i++)
            {
                if (used[i] || !Matches(specs[i], result.Item)) continue;

                used[i] = true;
                index = i;
                break;
            }
            flights.Add(new CollectFlight(positions[index], result, colors[index]));
        }
        return flights;
    }

    //Privates
    private static bool Matches(ItemSpec spec, ItemInstance item)
    {
        return item != null && spec.Data == item.Data && spec.Generation == item.Generation && (spec.Data is RelicItemSO || spec.Rarity == item.Rarity);
    }
}
