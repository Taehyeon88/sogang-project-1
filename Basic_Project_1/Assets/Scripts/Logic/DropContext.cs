//드랍 굴림 입력 상태. 격자의 무기·유물 수(종류 보정), 직전에 나온 아이템(연속 방지), 희귀 이상이 안 나온 연속 횟수(천장), 드랍 무기에 붙일 세대, 드랍이 안 나온 연속 굴림 횟수(확률 상승), 스테이지가 테이블 기본 확률에 더하는 확률 보너스.
public readonly struct DropContext
{
    public int WeaponCount { get; }
    public int RelicCount { get; }
    public ItemDataSO PreviousItem { get; }
    public int PityCounter { get; }
    public GenerationSO Generation { get; }
    public int MissCount { get; }
    public float ChanceBonus { get; }

    public DropContext(int weaponCount, int relicCount, ItemDataSO previousItem, int pityCounter,
        GenerationSO generation = null, int missCount = 0, float chanceBonus = 0f)
    {
        WeaponCount = weaponCount;
        RelicCount = relicCount;
        PreviousItem = previousItem;
        PityCounter = pityCounter;
        Generation = generation;
        MissCount = missCount;
        ChanceBonus = chanceBonus;
    }
}
