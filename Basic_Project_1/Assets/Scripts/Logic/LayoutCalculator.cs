//배치 계산의 단일 진입점. 격자 하나로 빙고를 판정한 뒤 그 버프를 넣어 시너지를 계산하고 스냅샷으로 묶는다. 실제 격자와 드래그 미리보기가 같은 규칙을 쓰도록 한다.
public static class LayoutCalculator
{
    //넘겨받은 격자를 그대로 스냅샷에 담으므로, 원본 격자를 계속 바꿀 쪽은 복제본을 넘겨야 한다
    public static LayoutSnapshot Calculate(GridModel grid, BingoRuleSO bingoRule, int maxUnitsPerWeapon, RarityTableSO rarityTable)
    {
        BingoResult bingo = BingoEvaluator.Evaluate(grid, bingoRule);
        SynergyResult synergy = SynergyResolver.Resolve(grid, maxUnitsPerWeapon, bingo.Buffs, rarityTable);
        return new LayoutSnapshot(grid, synergy, bingo);
    }
}
