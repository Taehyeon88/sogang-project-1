//아이템 개체 하나. 같은 아이템 SO라도 개체마다 다른 세대·등급·레벨·경험치를 가진다. 
// ID는 InventorySystem이 발급하며 격자↔대기 슬롯을 오가도 유지된다. 레벨·경험치는 GrowthSystem, 강화 단계는 EnhanceSystem만 바꾼다.
public class ItemInstance
{
    public int Id { get; }
    public ItemDataSO Data { get; }
    public GenerationSO Generation { get; }
    public RarityType Rarity { get; }
    public int Level { get; private set; }
    public int Exp { get; private set; }
    public int EnhanceLevel { get; private set; }

    //level이 0 이하이면 세대 시작 레벨(세대가 없으면 1). 유물은 rarity를 무시하고 SO에 고정된 등급을 쓴다
    public ItemInstance(int id, ItemDataSO data, GenerationSO generation = null, RarityType rarity = RarityType.COMMON,
        int level = 0, int exp = 0)
    {
        Id = id;
        Data = data;
        Generation = generation;
        Rarity = data is RelicItemSO relic ? relic.Rarity : rarity;
        Level = level > 0 ? level : generation != null ? generation.StartLevel : 1;
        Exp = exp;
    }

    //Publics
    public void SetProgress(int level, int exp)
    {
        Level = level;
        Exp = exp;
    }

    //강화 단계(+N). EnhanceSystem만 바꾼다
    public void SetEnhanceLevel(int enhanceLevel)
    {
        EnhanceLevel = enhanceLevel;
    }
}
