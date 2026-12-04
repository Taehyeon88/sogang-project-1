//아이템 등급. 드랍 때 개체마다 굴려 정한다. 현재 쓰는 등급은 일반 / 희귀 / 에픽이며, 고급·전설은 이전 4단계의 멤버로 남겨 둔 미사용 값이다(열거형은 확장만 한다는 규약). 값이 클수록 좋은 등급이며 획득 큐 정렬·천장 판정에 쓰인다.
public enum RarityType
{
    COMMON,
    UNCOMMON,
    RARE,
    LEGENDARY,
    EPIC
}
