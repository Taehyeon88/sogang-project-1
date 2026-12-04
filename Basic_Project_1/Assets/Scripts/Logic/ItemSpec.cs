//획득 요청 한 건. 드랍·치트가 만들고 InventorySystem이 ID를 붙여 ItemInstance로 만든다. 세대는 무기에만 붙는다.
public readonly struct ItemSpec
{
    public ItemDataSO Data { get; }
    public GenerationSO Generation { get; }
    public RarityType Rarity { get; }
    public int Level { get; }

    //level이 0 이하이면 세대 시작 레벨. 무기가 아니면 세대를 버린다
    public ItemSpec(ItemDataSO data, GenerationSO generation = null, RarityType rarity = RarityType.COMMON, int level = 0)
    {
        Data = data;
        Generation = data is WeaponItemSO ? generation : null;
        Rarity = rarity;
        Level = level;
    }

    //Publics
    public ItemInstance ToInstance(int id)
    {
        return new ItemInstance(id, Data, Generation, Rarity, Level);
    }
}
