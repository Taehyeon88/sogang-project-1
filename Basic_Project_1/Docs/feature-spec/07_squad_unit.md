# 07. 부대·유닛 연동 (F08)

> 기획서 6.3~6.4, 8.2 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨: F08 + F12 강조·버프 연동)** — 부대 패널 UI는 F09, 강조·공격력 버프 플래그는 [10_popup_highlight.md](10_popup_highlight.md).

## 범위
격자 레이아웃이 바뀔 때마다(`OnLayoutChanged`) 무기별 `SynergyResult`와 살아 있는 유닛을 맞춘다. F07의 "웨이브 시작 때마다 유닛 재생성"을 대체하며, 웨이브 도중에도 배치 변경이 즉시 유닛에 반영된다.

## 규칙
- 무기(`PlacedItem.InstanceId`)별로 현재 유닛과 `Headcount`를 비교한다.
  - **같음**: 유닛 유지, 스탯이 달라졌을 때만 갱신.
  - **증가**: 기존 유닛 유지, 늘어난 만큼 새로 생성.
  - **감소**: 줄어든 만큼 **체력이 낮은 유닛부터** 제거. 체력이 같으면 목록에서 **나중에 만든 유닛**부터.
  - **무기가 격자에서 사라짐 / 인원 0**: 해당 무기의 유닛 전부 제거.
  - **새 무기**: `Headcount`만큼 생성.
- **스탯 갱신**: 현재 체력 **비율**을 유지(`HP = 비율 × 새 최대 체력`). 쓰러진 개체는 0 유지.
- **변경 감지**: 스탯이 실제로 같으면(부동소수 오차 허용) 갱신하지 않는다.
- **발광 삭제(2026-12-13, 사용자 결정)**: 배치 변경 후광(네모 임시 연출, `UnitView.PlayChangeGlow`)은 삭제했다. 새 유닛·스탯 갱신 유닛에 별도 표시는 없다.
- 직업(`UnitClassSO`)이 없는 무기는 유닛을 만들지 않는다.
- 스폰 위치: `unitStartX − (현재 유닛 수) × unitSpacing`. 웨이브 시작 때는 `ResetUnits()`가 모든 유닛의 체력·위치·쿨다운을 초기화한다.
- 유닛이 0명이던 웨이브에 유닛이 생기면 그때부터 전투가 진행된다.

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `SquadReconciler` | `Logic/` | 현재 유닛 + 목표 `SynergyResult` → `SquadPlan` (순수 계산) |
| `SquadMember`, `SquadSpawn`, `SquadUpdate`, `SquadPlan` | `Logic/` | 재구성 입력·결과 데이터 |
| `CombatActor.UpdateStats`, `HasStats` | `Logic/` | 체력 비율을 유지한 스탯 갱신, 변경 여부 판정 |
| `SquadSystem` | `Systems/` | 유닛 목록 소유. `OnLayoutChanged` 구독(`OnEnable`/`OnDisable` 대칭), `Apply(snapshot)`, `ResetUnits()` |
| `UnitView.SourceWeaponId` | `Views/` | 격자↔유닛 연결 키(F12 강조에서 사용). F12에서 `SetHighlighted`, `SetAttackBuffed`/`IsAttackBuffed`, `ContainsWorldPoint`, `GetScreenRect` 추가. 몸 판정 영역(`hitWidthRatio`/`hitHeightRatio`: 캔버스 중 실제 캐릭터 크기, 호버 판정 크기). 호버 강조는 `Custom/SpriteOutline` 셰이더로 몸체 프레임의 외곽선을 그린다(2026-12-06). `PlayAttack`, 걷기·공격 프레임 애니메이션(이동 중 걷기 반복, 공격 시 1회) |
| `SquadSystem` (F12 확장) | `Systems/` | `HighlightSystem` 구독: 호버한 무기의 유닛 강조, 스폰·스탯 갱신 때 공격력 버프 플래그(`FinalStats.Attack > BaseStats.Attack`) |
| `BattleSystem` | `Systems/` | `SquadSystem.Units`를 읽어 전투 진행, 웨이브 시작 시 `squad.ResetUnits()` 호출 |

## 씬
`--- SYSTEMS ---` › `SquadSystem`(`InventorySystem`·`--- WORLD ---` 참조, 바닥선 −4.8(2026-12-13 −4.6에서 내림: 바닥 그림의 꽉 찬 땅 −5.2~−4.36 가운데에 맞춤), 시작 x −3(2026-12-06 −6에서 안쪽으로), 간격 0.5), `BattleSystem`의 `Squad` 참조. 월드 배치 수치(`groundY`·`unitStartX`·`unitSpacing`)는 `BattleSystem`에서 `SquadSystem`으로 옮겼다.

## 검증 결과 (F08)
- EditMode 테스트 28개 추가(재구성 11, `SquadSystem` 11, `CombatActor` 3, 뷰 2, 배치 변경 반영 1), 전체 200개 통과.
- Play 모드(웨이브 1 진행 중): 활의 −1 표식을 주던 유물을 멀리 옮기자 같은 웨이브에서 유닛이 2 → 3명이 되고(궁수 생성, 웨이브 번호 그대로), 유물을 되돌리자 3 → 2명으로 즉시 줄었다.

## 배치 타원 (유닛 겹침 해소)
- 문제: 사거리가 같은 유닛(같은 직업)이 `타깃.X − 사거리` 한 점에 겹쳐 섰다.
- 규칙(사용자 확정, 2026-12-05):
  - 유닛마다 생성 시 **자리 오프셋**(dx, dy) 하나를 정한다. **사거리 지점 중심의 타원**(가로 지름 `GameBalanceSO.FormationDiameter` 0.2, 세로 지름 `GameBalanceSO.FormationHeight` 0.7(2026-12-06 0.6 → 1.0, 2026-12-13 사용자 확정 1.0 → 0.7: 발이 −5.15~−4.45로 꽉 찬 땅 안에만 서게 함), 모든 직업 공통) 안에서 균일 랜덤이며, dx는 적 쪽이 +, dy는 화면 위쪽이 +다.
  - 화면 위치 = (`X`, `groundY + dy`).
  - 오프셋은 스탯이 바뀌거나 웨이브가 넘어가도 유지한다. 타원 중심은 사거리를 따라 움직인다.
- **적보다 앞에 서지 않음**: 정지 거리 = `max(MinStopDistance 0.3, 사거리 − dx)`라서 항상 `X < 타깃.X`다. 뽑을 때도 `dx ≤ 사거리 − MinStopDistance`로 접는다.
- **최소 거리**: 직업과 무관하게 모든 기존 유닛의 오프셋과 `FormationMinDistance`(0.1, 2026-12-06 확정) 이상 떨어진 후보를 최대 20번 뽑는다. 거리는 위아래(dy) 차이로만 잰다(2026-12-06: 같은 높이면 dx가 달라도 겹친 것으로 본다). 못 찾으면 가장 먼 후보를 쓴다(최선 노력).
- **공격 판정**: 자기 정지 거리 안이면 공격한다. 타원 뒤쪽(dx < 0)에 선 유닛은 명목 사거리보다 가로 반지름(0.1)만큼 멀리서 공격한다. 명세와의 차이이며, 그렇게 하지 않으면 그 자리에서 공격하지 못한다.
- 타깃팅은 그대로 x 거리 기준이고, 적은 `groundY` 한 줄이다.
- 그리기 순서(Order in Layer): y가 클수록 안쪽이라 **아래에 선 개체가 통째로 앞**에 그려진다.
  - 부품 순서 = 프리팹 기본 순서 + (깊이 − 100) × 10. 깊이 = clamp(−round(dy × 100), −100, 100)이다.
  - 한 개체 안의 부품 순서(Highlight −2 … Name 3)는 유지된다.
  - 가장 앞이어도 3 이하라 드랍 아이콘(5)·피해 숫자(10)보다 아래에 그려진다.
  - 적도 같은 식(dy = 0)을 쓴다. 지면보다 아래 선 유닛은 허수아비 앞, 위에 선 유닛은 뒤에 그려진다.
  - 프리팹 작업은 필요 없다(`SortingGroup`은 쓰지 않는다).
- 호버: 겹친 곳이면 가장 아래(앞) 유닛을 고른다.
- 구성:
  - `FormationPlanner.PickOffset`(순수 함수, 난수 주입)
  - `CombatActor.Offset`·`StopDistance`·`SetFormation`
  - `SquadSystem.PlaceInFormation`·`SetRandom`
  - `UnitView.UnitClass`
  - `CombatantView`의 y와 부품별 Order in Layer
- 테스트: `FormationPlannerTests`, `FormationSquadTests`

## 미결·후속
- F09: 부대 패널(`SquadPanelUI`)에 인원·빙고 줄 수 표시(창 열림 시 일시정지는 이후 제거).
- (F12에서 완료) `SourceWeaponId` 기반 격자↔유닛↔패널 3자 강조.
