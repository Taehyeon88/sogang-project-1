using UnityEngine;

//데이터 시스템. 여러 System·UI가 함께 읽는 공용 SO(밸런스·빙고 규칙·희귀도 표·강화 규칙·시작 배치)를 한곳에 할당해 두고 읽기 전용으로 제공한다. 다른 System보다 먼저 Instance가 준비되도록 실행 순서를 가장 앞에 둔다.
[DefaultExecutionOrder(-200)]
public class DataSystem : Singleton<DataSystem>
{
    [Header("공용 SO")]
    [field: SerializeField] public GameBalanceSO Balance { get; private set; }
    [field: SerializeField] public BingoRuleSO BingoRule { get; private set; }
    [field: SerializeField] public RarityTableSO RarityTable { get; private set; }
    [field: SerializeField] public EnhanceRuleSO EnhanceRule { get; private set; }
    [field: SerializeField] public StartingLayoutSO StartingLayout { get; private set; }
}
