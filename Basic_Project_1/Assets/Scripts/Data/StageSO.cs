using System.Collections.Generic;
using UnityEngine;

//스테이지 데이터. 기획서 표의 스테이지 한 행으로, 드랍 세대(드랍 레벨은 세대 시작 레벨)·드랍 테이블·드랍 확률 보너스, 웨이브 클리어 보상(골드·경험치), 웨이브 구성을 정의한다.
[CreateAssetMenu(menuName = "Data/Stage")]
public class StageSO : ScriptableObject
{
    [field: SerializeField, Min(1), Tooltip("스테이지 번호")] public int Number { get; private set; } = 1;

    [Header("드랍")]
    [field: SerializeField, Tooltip("이 스테이지에서 드랍되는 아이템의 세대. 드랍 레벨은 그 세대의 시작 레벨")] public GenerationSO DropGeneration { get; private set; }
    [field: SerializeField, Tooltip("이 스테이지의 드랍 테이블")] public DropTableSO DropTable { get; private set; }
    [field: SerializeField, Range(0f, 1f), Tooltip("이 스테이지에서 드랍 테이블 기본 확률에 더하는 값(0~1). 같은 세대 테이블을 쓰는 뒤 스테이지일수록 높게")] public float DropChanceBonus { get; private set; }

    [Header("표시")]
    [field: SerializeField, Tooltip("이 스테이지의 전투 바닥 스프라이트. 비우면 프리팹 기본 바닥을 쓴다")] public Sprite GroundSprite { get; private set; }

    [Header("웨이브 클리어 보상")]
    [field: SerializeField, Min(0), Tooltip("웨이브 하나를 클리어할 때마다 주는 골드")] public int WaveGold { get; private set; }
    [field: SerializeField, Min(0), Tooltip("웨이브 하나를 클리어할 때마다 무기에 주는 경험치")] public int WaveExp { get; private set; }

    [Header("웨이브 (순서대로 진행, 마지막까지 클리어하면 판 클리어)")]
    [field: SerializeField, Tooltip("웨이브 구성. 순서대로 진행하고, 마지막 웨이브까지 클리어하면 스테이지 클리어")] public List<WaveSpec> Waves { get; private set; } = new();
}
