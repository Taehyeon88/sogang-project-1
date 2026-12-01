# 07. 부대·유닛 연동 (F08)

> 기획서 6.3~6.4, 8.2 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨: F08 + F12 강조·버프 연동)** — 부대 패널 UI는 F09, 강조·빙고 버프 효과·공격력 버프 플래그는 [10_popup_highlight.md](10_popup_highlight.md).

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
- **변경 감지**: 스탯이 실제로 같으면(부동소수 오차 허용) 갱신·발광하지 않는다.
- **발광**: 새로 생긴 유닛과 스탯이 바뀐 유닛이 0.5초 발광한다(몸체 뒤 후광이 커지며 옅어짐). 일시정지(`timeScale 0`) 중에도 보이도록 unscaled time을 쓴다(F09 대비).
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
| `UnitView.SourceWeaponId`, `PlayChangeGlow()` | `Views/` | 격자↔유닛 연결 키(F12 강조에서 사용), 발광 연출. F12에서 `SetHighlighted`, `PlayBuffEffect`, `SetAttackBuffed`/`IsAttackBuffed`, `ContainsWorldPoint`, `GetScreenRect` 추가 |
| `SquadSystem` (F12 확장) | `Systems/` | `HighlightSystem` 구독: 호버한 무기의 유닛 강조, 빙고 완성 시 모든 유닛 버프 효과, 스폰·스탯 갱신 때 공격력 버프 플래그(`FinalStats.Attack > BaseStats.Attack`) |
| `BattleSystem` | `Systems/` | `SquadSystem.Units`를 읽어 전투 진행, 웨이브 시작 시 `squad.ResetUnits()` 호출 |

## 씬
`--- SYSTEMS ---` › `SquadSystem`(`InventorySystem`·`--- WORLD ---` 참조, 바닥선 −4.6, 시작 x −6, 간격 0.5), `BattleSystem`의 `Squad` 참조. 월드 배치 수치(`groundY`·`unitStartX`·`unitSpacing`)는 `BattleSystem`에서 `SquadSystem`으로 옮겼다.

## 검증 결과 (F08)
- EditMode 테스트 28개 추가(재구성 11, `SquadSystem` 11, `CombatActor` 3, 뷰 2, 배치 변경 반영 1), 전체 200개 통과.
- Play 모드(웨이브 1 진행 중): 활의 −1 표식을 주던 유물을 멀리 옮기자 같은 웨이브에서 유닛이 2 → 3명이 되고(궁수 생성, 발광 카운트 증가, 웨이브 번호 그대로), 유물을 되돌리자 3 → 2명으로 즉시 줄었다.

## 미결·후속
- F09: 부대 패널(`SquadPanelUI`)에 인원·빙고 줄 수 표시, 창 열림 시 일시정지.
- (F12에서 완료) `SourceWeaponId` 기반 격자↔유닛↔패널 3자 강조.
