using System.Collections.Generic;
using UnityEngine;

//스테이지 데이터. 기획서 표의 스테이지 한 행으로, 드랍 세대(드랍 레벨은 세대 시작 레벨)·드랍 테이블, 웨이브 클리어 보상(골드·경험치), 웨이브 구성을 정의한다.
[CreateAssetMenu(menuName = "Data/Stage")]
public class StageSO : ScriptableObject
{
    [field: SerializeField, Min(1)] public int Number { get; private set; } = 1;

    [Header("드랍")]
    [field: SerializeField] public GenerationSO DropGeneration { get; private set; }
    [field: SerializeField] public DropTableSO DropTable { get; private set; }

    [Header("웨이브 클리어 보상")]
    [field: SerializeField, Min(0)] public int WaveGold { get; private set; }
    [field: SerializeField, Min(0)] public int WaveExp { get; private set; }

    [Header("웨이브 (순서대로 진행, 마지막까지 클리어하면 판 클리어)")]
    [field: SerializeField] public List<WaveSpec> Waves { get; private set; } = new();
}
