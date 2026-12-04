# 06. 빙고 (F04)

> 기획서 7.4, 3.1 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — EditMode 테스트 18개(BingoEvaluator 16, 에셋 2) 통과

## 범위
격자의 줄 완성 판정과 줄 수별 전체 % 버프 계산(순수 Logic + 규칙 SO). 줄이 빛나는 연출(F12 `GridHighlightUI`)과 부대 패널 표시(F09)는 이 결과를 읽어 처리한다. 새로 완성된 줄은 `BingoDiff`로 구해 `HighlightSystem.OnBingoCompleted`로 알린다([10_popup_highlight.md](10_popup_highlight.md)).

## 규칙
- **판정 대상**: 가로 `Height`줄 + 세로 `Width`줄 + 대각선. 8×8이면 최대 18줄.
- **완성 조건**: 줄의 모든 셀이 **점유 또는 잠김**. 아이템 종류는 상관없다. 단, 빙고 제외 유물(`RelicItemSO.ExcludeFromBingo`, 예: 선물)이 덮은 칸은 빈칸으로 본다(F18). 잠김을 충족으로 보는 것은 기획서 3.1 표 기준이며 11.2는 미결이다.
- **대각선**: 가로·세로 크기가 같을 때만 2줄(주: (0,0)→(W−1,H−1), 반대: (0,H−1)→(W−1,0)). 정사각형이 아니면 없음.
- **단계별 버프(기획서 초안, 수치는 `BingoRuleSO`)**: 1줄 공격력 +5%, 2줄 +10%, 3줄 공격력 +15%·공속 +5%, 4줄 공격력 +20%·공속 +10%. **5줄 이상**은 4줄 효과에 더해 **초과 줄당 공격력 +5%**(5줄 25%, 7줄 35%, 공속 10% 유지).
- 해당하는 **가장 높은 단계 하나**만 적용한다(단계끼리 누적 없음).
- 같은 스탯 버프는 합쳐서 `StatBuff` 목록으로 돌려준다(`StatType` 값 순서 → 결정적).
- "전투 시간" 효과는 허수아비 단계에서 의미가 없어 보류한다.

## 데이터
| 타입 | 필드 |
|---|---|
| `BingoTier` | `Lines`(이 단계가 시작되는 줄 수), `Buffs`(`List<StatBuff>`) |
| `BingoRuleSO` | `Tiers`(`List<BingoTier>`, 줄 수 순서는 코드가 정렬하므로 무관), `ExtraLineBuffs`(마지막 단계 줄 수를 넘는 줄 하나당 추가되는 버프) |

## API
| 타입 | 멤버 |
|---|---|
| `BingoEvaluator` (static) | `FindCompletedLines(GridModel)`, `GetBuffs(int completedCount, BingoRuleSO rule)`, `Evaluate(GridModel, BingoRuleSO)` |
| `BingoLine` | `Type`(`ROW`/`COLUMN`/`DIAGONAL`), `Index`(행·열 번호, 대각선은 0=주, 1=반대), `Cells` |
| `BingoResult` | `Lines`, `Count`, `Buffs` |

## 연결
- `SynergyResolver`는 수정하지 않는다. 호출자(F06 `InventorySystem`)가 `Evaluate(...).Buffs`를 `SynergyResolver.Resolve(..., globalBuffs)`에 넘긴다. 효과 출처는 `SynergySourceType.GLOBAL`이며 F12 팝업이 "빙고 n줄"로 표시한다.
- 부대 패널의 "빙고 n줄"은 `BingoResult.Count`를 읽는다.

## 기획서 예시 재현 (테스트)
가로 2줄 완성(+10%) + 기수(+15%) → 활 공격력 12 × 1.25 = 15.

## 미결·후속
- 5줄 이상 해석("초과 줄당 공격력 +5%")과 잠긴 칸 취급은 기획서 확정 시 에셋 수치 또는 판정 함수 한 곳만 바꾼다.
- 웨이브 제한 시간이 생기면 "줄당 +N초" 효과를 추가한다.
