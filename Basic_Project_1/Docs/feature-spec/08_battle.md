# 08. 전투 (F07 범위)

> 기획서 8장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(일부 구현됨: F07 범위 + F11 회수 상태)** — 공격 방식 5종(F14), 통계 오버레이(F13)는 이후. 드랍·회수는 [09_loot.md](09_loot.md).

## 범위
한 줄 횡스크롤 자동 전투 최소판. 아군 유닛이 가장 가까운 허수아비를 향해 사거리까지 이동 → 멈춰서 공격 → 허수아비 전멸 시 웨이브 클리어(총 피해량·처치 시간 로그) → 대기 후 다음 웨이브.

## 규칙
- **타깃**: 살아 있는 적 중 x축 거리가 가장 가까운 적. 죽으면 즉시 다시 고른다. 동거리는 먼저 만든 적.
- **이동**: 거리 > 사거리면 이동 속도로 접근(한 프레임에 목표를 넘지 않음), 사거리 이하이면 정지.
- **공격**: 사거리 안에 들어온 순간 첫 공격, 이후 `1 ÷ 공격 속도`초마다 반복. F07은 공격 방식을 `SINGLE`로만 처리하고 배율은 해당 `AttackModeSO.DamageMultiplier`를 쓴다.
- **피해**: `max(최소 피해, 공격력 × 배율 − 방어력)` — 배율은 방어력 감산 **전에** 곱한다. 최소 피해는 `GameBalanceSO.MinDamage`(5). 같은 값을 체력에서 빼고 피해 숫자에 쓴다.
- **허수아비**: 체력·방어력만 있고 이동·공격하지 않는다. F11부터 등급(`NORMAL/ELITE/BOSS`)과 드랍 테이블을 가진다(일반·정예·보스 3종, [09_loot.md](09_loot.md)).
- **유닛 공급(F08에서 교체됨)**: 유닛은 `SquadSystem`이 소유하고 레이아웃이 바뀔 때마다 즉시 맞춘다([07_squad_unit.md](07_squad_unit.md)). `BattleSystem`은 `SquadSystem.Units`를 읽고 웨이브 시작 시 `squad.ResetUnits()`만 호출한다. (F07 시점에는 웨이브 시작 때마다 스냅샷으로 유닛을 새로 만들었다.)
- **웨이브 흐름**: `ENGAGE`(전투) → 적 전멸 → 로그·이벤트 → `COLLECT`(드랍 회수, F11) → `NEXT`(`GameBalanceSO.WaveDelay` 대기) → 다음 웨이브(유닛 재구성, 체력·위치 초기화). `BattleSystem.loot`가 비어 있으면 `COLLECT`를 건너뛴다. 새 웨이브 시작 시 `OnWaveStarted(int)` 발행. `SPAWN`/`CLEAR`는 즉시 지나가는 순간이라 상태로 만들지 않았다.
- **집계**: 총 피해량 = 실제로 깎인 체력의 합(초과 피해 제외), 처치 시간 = 웨이브 시작~전멸(scaled time). 로그: `[Battle] 웨이브 n 클리어 — 총 피해량 …, 처치 시간 …초, 유닛 …명`.
- **버프 받은 피해 숫자(F12)**: 시너지로 공격력이 기본보다 오른 유닛(`UnitView.IsAttackBuffed`)이 낸 피해 숫자는 기본 노랑과 다른 주황으로 표시한다(`ShowDamage(damage, buffed)`, 색은 `CombatantView.GetDamageColor`). 자세한 내용은 [10_popup_highlight.md](10_popup_highlight.md).
- 시간은 scaled time이라 F09의 일시정지와 연동된다.
- 유닛이 없거나 적이 없으면 웨이브는 끝나지 않는다. 유닛이 0명이던 웨이브도 배치 변경으로 유닛이 생기면 그때부터 진행된다(F08).

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `DamageCalculator` | `Logic/` | 피해 계산 |
| `CombatActor`, `CombatTickResult` | `Logic/` | 전투 한 개체의 순수 상태·한 틱 처리(이동·공격) |
| `TargetSelector` | `Logic/` | 가장 가까운 살아 있는 적 선택 |
| `WaveResult` | `Logic/` | 웨이브 결과(웨이브 번호·총 피해량·처치 시간·유닛 수) |
| `BattleSystem` | `Systems/` | 웨이브 상태·집계·적 생성(유닛은 `SquadSystem`). 이벤트 `OnWaveCleared(WaveResult)`·`OnEnemyKilled(EnemyView)`·`OnUnitDamaged(float)` |
| `CombatantView`(추상), `UnitView`, `EnemyView` | `Views/` | 직업 색 직사각형(세로 2:가로 1, 0.32×0.64 단위)·이름·체력 바·피격 깜빡임·피해 숫자 |
| `PlaceholderSprites` | `Views/` | 임시 흰색 스프라이트·글꼴 헬퍼(아트 교체 시 한 곳만 바꾸면 됨) |
| `EnemyDataSO`, `WaveDataSO` | `Data/` | 허수아비, 웨이브 구성 |

## 월드 좌표·씬
- 카메라는 직교(크기 5.4 → 1920×1080 기준 1px = 0.01 단위), 단색 배경. 바닥선 `groundY`와 아군 위치(`unitStartX`, `unitSpacing`)는 `SquadSystem`, 허수아비 위치(`enemyStartX`)는 `BattleSystem`에 있다. 아군은 왼쪽, 허수아비는 오른쪽.
- 씬: `--- WORLD ---`(뷰 부모), `--- SYSTEMS ---` › `BattleSystem`.

## 검증 결과 (F07)
- EditMode 테스트 37개 추가(`DamageCalculator` 6, `CombatActor`·`TargetSelector` 17, `BattleSystem` 9, 뷰 5), 전체 172개 통과.
- Play 모드: 허수아비 3개(체력 200·방어력 8) 웨이브가 반복 클리어되며 `[Battle] 웨이브 n 클리어 — 총 피해량 600.0, 처치 시간 …초, 유닛 …명` 로그가 찍힌다.
- **핵심 가설 1차 확인**: 격자에서 유물을 옮겨 활의 인원이 0 → 1이 되자 유닛이 2명 → 3명이 되었고 처치 시간이 약 57초 → 36초로 줄었다(배치가 전투력을 바꾼다).
- 임시 수치(허수아비 체력 200 등)는 밸런스 미확정이다. 검의 피해가 최소 피해(5)에 걸려 있어 기획서 8.4 권고대로 허수아비 방어력·직업 공격력을 다시 맞춰야 한다.

## 미결·후속
- (F11에서 완료) 웨이브 `COLLECT` 상태, 적 등급·드랍, 회수 루프.
- F13: 웨이브 통계 오버레이(지금은 Console 로그).
- F14: 공격 방식 5종(관통·부채꼴·원형·다단), 방향별 방식 반영.
