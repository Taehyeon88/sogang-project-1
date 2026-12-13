# 08. 전투 (F07 범위)

> 기획서 8장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(일부 구현됨: F07 범위 + F11 회수 상태 + F13 통계 오버레이)** — 공격 방식 5종(F14)은 이후. 드랍·회수는 [09_loot.md](09_loot.md).

## 범위
한 줄 횡스크롤 자동 전투 최소판. 아군 유닛이 가장 가까운 허수아비를 향해 사거리까지 이동 → 멈춰서 공격 → 허수아비 전멸 시 웨이브 클리어(총 피해량·처치 시간 로그) → 대기 후 다음 웨이브.

## 규칙
- **타깃**: 살아 있는 적 중 x축 거리가 가장 가까운 적. 죽으면 즉시 다시 고른다. 동거리는 먼저 만든 적. 공격 방식의 대상 수가 2 이상이면 가까운 순으로 그 수만큼 고른다(`TargetSelector.FindNearest(from, candidates, count, results)`). 이동·사거리 판정은 첫 대상 기준이다.
- **이동**(배치 원 도입 후 기준은 사거리 대신 유닛별 정지 거리, [07_squad_unit.md](07_squad_unit.md) "배치 원"): 거리 > 사거리면 이동 속도로 접근(한 프레임에 목표를 넘지 않음), 사거리 이하이면 정지.
- **공격**: 사거리 안에 들어온 순간 첫 공격, 이후 `1 ÷ 공격 속도`초마다 반복. 배율은 해당 `AttackModeSO.DamageMultiplier`를 쓴다.
  - **타격 시점**(2026-12-12): 공격을 시작하면(쿨다운·치명타 굴림은 이 시점) 유닛 공격 연출이 재생되고, 피해(투사체는 발사)는 `AttackModeSO.HitTimeRatio` × 이번 연출 시간 뒤에 들어간다(0 = 즉시). 그 순간 가장 가까운 적을 다시 골라 때리며, 그 사이 유닛이 부대에서 빠졌으면 취소된다. 웨이브 시작·정지·클리어·실패 때 예약은 버린다. 비율은 Spine 애니메이션의 타격 순간(검 0.43·0.40, 창 0.49·0.39, 활 0.63, 갈고리 0.38·0.45)에 맞춘 추정값이다.
  - **타격 이벤트**(2026-12-12): 공격 방식의 `HitEvents`가 애니메이션에 있으면 비율 대신 그 이벤트 시점에 타격한다(검사2·창병2 `hit`, 궁수2 `shoot` = 화살 발사). 이벤트가 2개 이상이면(쌍도끼 번갈아 던지기 `throw_back`·`throw_front`) 한 공격이 여러 번 때린다: 첫 타격 때 가까운 적을 대상 수만큼 고르고 타격 순서대로 하나씩 나눠 때리며(마지막 타격이 남은 대상까지). 대상이 타격 수보다 적으면 처음부터 다시 맡아 **적이 1명이면 두 타격 모두 그 적**을 때리고, 맡은 대상이 그 사이 쓰러졌으면 지금 가장 가까운 적을 때린다(2026-12-13, 이전에는 헛쳤다 — 그때 쌍도끼는 투사체 없이 애니메이션 속 도끼만 날아갔다). 피해 배율·치명타는 공격 하나와 같다. 두 타격의 간격이 공격 간격 ÷ 타격 수로 일정하도록(같은 공속으로 보이도록) 애니메이션을 구간별 속도로 재생한다 — 첫 타격 전과 마지막 타격 뒤 구간은 같은 속도. 일정한 간격을 연출 시간(공격 간격 × 0.9) 안에 담을 수 없으면 일정한 속도 재생 기준으로 돌아간다.
- **투사체 공격**(2026-12-05): 공격 방식의 `AttackModeSO.UseProjectile`이 켜져 있으면(지금은 활의 관통 화살·저격, 쌍도끼 던지기 2026-12-13) 공격하는 순간 피해를 주지 않고, **대상마다 화살 한 발**을 쏜다. 화살은 유닛 몸통(Spine 유닛은 화살 뼈 `arrow` 위치, 2026-12-12)에서 적 몸통까지 `GameBalanceSO.ProjectileFlightTime`(0.35초, scaled time) 동안 포물선으로 날아가고, **닿을 때** 피해·피격 연출·피해 숫자·처치가 처리된다. 공격 주기(쿨다운)와 치명타 굴림은 공격 시작 시점 기준이다. 발사한 뒤에는 Spine 애니메이션 속 화살(slot `arrow`)을 숨겨 화살이 하나만 보이게 한다 — 애니메이션이 그 슬롯을 스스로 비우면 숨김을 풀고, 비우지 않으면 다음 공격까지 숨긴다(2026-12-13).
  - **던지는 도끼**(2026-12-13): 쌍도끼(`AxeCleave`)는 원거리 투사체 공격이다. 두 타격 이벤트(`throw_back`·`throw_front`)마다 — 두 손의 던지는 모션은 다르지만 공격 속도(두 타격 간격 = 공격 간격 ÷ 2)와 투사체(`AxeProjectileView`)는 같다 — 그 손의 도끼 뼈(`back-axe`·`front-axe`, `AttackModeSO.ProjectileBones`)에서 도끼 한 자루를 던지고, 그 손의 무기 슬롯(`backWeapon`·`frontWeapon`, `ProjectileSlots`)을 숨긴다. 애니메이션은 던진 도끼를 스스로 앞으로 날린 뒤 비우고(0.6·0.92초) 다시 쥐므로(0.92·1.18초), 숨김은 애니메이션이 비울 때 풀려 다시 쥐는 장면은 보인다. 투사체 모양은 `AttackModeSO.ProjectilePrefab`(비우면 기본 화살)이고, 도끼는 진행 방향으로 기우는 대신 일정한 속도로 도는 `SpinProjectileView`(`ProjectileView` 상속, 오른쪽으로 던지면 시계 방향)다. 포물선 높이·비행 시간은 화살과 같고, 적 몸통에 닿는 순간 피해가 들어가며 도끼는 사라진다(풀 반납). 투사체를 하나도 쏘지 못한 타격은 무기를 숨기지 않는다.
  - 날아가는 동안 대상이 쓰러지면 화살은 끝까지 날아가 사라지고 피해가 없다. 대상 선정은 지금 체력만 보므로, 곧 쓰러질 적에게 화살이 더 나갈 수 있다(초과 공격).
  - 쏜 유닛이 배치 변경으로 사라져도 이미 쏜 화살은 맞는다. 피해는 닿는 시점의 그 유닛 스탯으로 계산하고, 피해 숫자 색(버프 여부)은 발사 시점 값을 쓴다 `(결정 필요: 피해도 발사 시점 스탯으로 고정할지)`.
  - 웨이브 클리어·실패·`Stop`·새 `StartWave` 때 날아가던 화살은 모두 사라지고 피해를 주지 않는다. 제한 시간은 지금처럼 경과 시간으로만 판정하므로, 마지막 화살이 닿기 전에 시간이 끝나면 실패다.
  - 첫 타격이 비행 시간만큼 늦어진다(지속 화력은 같다).
  - `BattleSystem`에 `ProjectileSystem` 참조가 없으면 투사체 공격도 즉시 피해로 처리한다.
- **여러 대상**(기획 「아이템 설계」 6장): 공격 방식은 (대상 수, 피해 배율, 공속 배율) 세 값이다. 형태(부채꼴·관통 등) 구분은 없고 이름은 연출용이다. 첫 대상이 사거리 안이면 나머지 대상은 **거리와 상관없이** 같은 공격으로 함께 맞는다(`CombatActor.HitExtra`). 피해는 대상마다 자기 방어력으로 계산하고, 피해 숫자·피격 연출·처치 이벤트·`OnUnitDamaged`도 대상마다 낸다. 치명타는 공격 1회에 한 번 굴려 모든 대상에 같이 적용한다. (결정 필요: 대상별로 따로 굴릴지 — 기획에 명시 없음)
- **피해**: `max(최소 피해, 공격력 × 배율 × 치명타 배율 − 방어력)` — 배율·치명타는 방어력 감산 **전에** 곱한다. 최소 피해는 `GameBalanceSO.MinDamage`(기획 「스테이지 설계」 6장: 10). 같은 값을 체력에서 빼고 피해 숫자에 쓴다.
- **허수아비**: 체력·방어력만 있고 이동·공격하지 않는다. F11부터 등급(`NORMAL/ELITE/BOSS`)과 드랍 테이블을 가진다(일반·정예·보스 3종, [09_loot.md](09_loot.md)).
- **유닛 공급(F08에서 교체됨)**: 유닛은 `SquadSystem`이 소유하고 레이아웃이 바뀔 때마다 즉시 맞춘다([07_squad_unit.md](07_squad_unit.md)). `BattleSystem`은 `SquadSystem.Units`를 읽고 웨이브 시작 시 `squad.ResetUnits()`만 호출한다. (F07 시점에는 웨이브 시작 때마다 스냅샷으로 유닛을 새로 만들었다.)
- **웨이브 흐름 (F16에서 변경)**: `BattleSystem`은 `StageSystem`이 `StartWave(WaveSpec)`로 요청한 웨이브 하나만 싸운다. 적 전멸 → `NEXT` + `OnWaveCleared`, 제한 시간(`GameBalanceSO.WaveTimeLimit` 30초) 초과 → `FAILED` + `OnWaveFailed`. 다음 웨이브·회수 대기·스테이지 진행은 [13_stage.md](13_stage.md). 아래는 F16 이전 흐름: `ENGAGE`(전투) → 적 전멸 → 로그·이벤트 → `COLLECT`(드랍 회수, F11) → `NEXT`(`GameBalanceSO.WaveDelay` 대기) → 다음 웨이브(유닛 재구성, 체력·위치 초기화). `BattleSystem.loot`가 비어 있으면 `COLLECT`를 건너뛴다. 새 웨이브 시작 시 `OnWaveStarted(int)` 발행. `SPAWN`/`CLEAR`는 즉시 지나가는 순간이라 상태로 만들지 않았다.
- **집계**: 총 피해량 = 실제로 깎인 체력의 합(초과 피해 제외), 처치 시간 = 웨이브 시작~전멸(scaled time). 로그: `[Battle] 웨이브 n 클리어 — 총 피해량 …, 처치 시간 …초, 유닛 …명`.
- **버프 받은 피해 숫자(F12)**: 시너지로 공격력이 기본보다 오른 유닛(`UnitView.IsAttackBuffed`)이 낸 피해 숫자는 기본 노랑과 다른 주황으로 표시한다(`ShowDamage(damage, buffed)`, 색은 `CombatantView.GetDamageColor`). 치명타 피해 숫자는 빨강이며 버프 색보다 우선하고, 굵은 글씨에 어두운 외곽선(8방향 복제 텍스트, `DamageTextView.outlineWidth`)을 두른다(2026-12-06). 자세한 내용은 [10_popup_highlight.md](10_popup_highlight.md).
- 시간은 scaled time이다. 인벤토리 창을 열어도 전투는 멈추지 않는다.
- 유닛이 없거나 적이 없으면 웨이브는 끝나지 않는다. 유닛이 0명이던 웨이브도 배치 변경으로 유닛이 생기면 그때부터 진행된다(F08).

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `DamageCalculator` | `Logic/` | 피해 계산 |
| `CombatActor`, `CombatTickResult` | `Logic/` | 전투 한 개체의 순수 상태·한 틱 처리(이동·공격) |
| `TargetSelector` | `Logic/` | 가장 가까운 살아 있는 적 선택 |
| `WaveResult` | `Logic/` | 웨이브 결과(웨이브 번호·총 피해량·처치 시간·유닛 수) |
| `BattleSystem` | `Systems/` | 웨이브 상태·집계·적 생성(유닛은 `SquadSystem`). 이벤트 `OnWaveCleared(WaveResult)`·`OnEnemyKilled(EnemyView)`·`OnEnemyHit(EnemyView, bool)`·`OnUnitDamaged(float)` |
| `ProjectileSystem` | `Systems/` | `Launch(from, to, onArrived, prefab = null)`로 투사체를 포물선으로 날리고, 닿으면 풀에 반납한 뒤 콜백을 부른다. `Clear()`는 콜백 없이 모두 반납. 피해 계산은 하지 않는다. 포물선 높이는 `arcHeight`(`[SerializeField]`, 연출) |
| `ProjectileCreator` | `Creators/` | `ProjectileView` 풀링(`GetProjectile` / `ReleaseProjectile`) |
| `ProjectileView` | `Views/` | 화살 표시. `Launch(from, to, height, seconds)`·`Tick(dt)`로 포물선 이동(직선 보간 + `4·h·t·(1−t)`)과 진행 방향 기울기, `IsArrived` |
| `CombatantView`(추상), `UnitView`, `EnemyView` | `Views/` | 임시 픽셀아트 몸체(아군 64×64px 프레임, 프리팹 Body 스케일 3 = 1.92×1.92 단위 / 허수아비 프리팹 Body 스케일 2)·이름·체력 바(2026-12-06 아군은 프리팹에서 이름·체력 바를 꺼 적만 표시, 같은 날 적 이름도 꺼 적은 체력 바만 표시)·피해 숫자(피격 깜빡임은 2026-12-13 삭제) |
| `PlaceholderSprites` | `Views/` | 임시 흰색 스프라이트·글꼴 헬퍼(아트 교체 시 한 곳만 바꾸면 됨) |
| `EnemyDataSO`, `WaveSpec` | `Data/` | 허수아비 외형·등급, 웨이브 구성(F16에서 `WaveDataSO`를 `StageSO` 안의 `WaveSpec`으로 대체) |

## 월드 좌표·씬
- 카메라는 직교(크기 5.4 → 1920×1080 기준 1px = 0.01 단위), 단색 배경. 바닥선 `groundY`와 아군 위치(`unitStartX`, `unitSpacing`)는 `SquadSystem`, 허수아비 위치(`enemyStartX`, 씬 값 3)는 `BattleSystem`에 있다. 허수아비는 일렬이 아니라 "/" 대각선으로 선다(2026-12-13): 오른쪽으로 `SpawnSpacing`(0.6)씩, 위로 `SpawnStepY`(0.25)씩, 줄 가운데가 바닥선(`CombatActor.SetFormation`의 dy로 표시·그리기 순서만 바뀐다). 아군은 왼쪽, 허수아비는 오른쪽. 전투 바닥(`BattleGround`)은 가로 12(x −6~6)·세로 1.2(y −5.2~−4.0)로 화면보다 좁다(2026-12-06, 투명 창에 맞춰 맵을 줄임). **스테이지별 바닥**(2026-12-13, 사용자 확정): `StageSO.GroundSprite`를 `GroundView`(BattleGround)가 `StageSystem.OnProgressChanged`마다 Fill에 넣는다(비우면 프리팹 기본 바닥). 1·2스테이지(1세대 드랍)는 풀 바닥, 2세대가 나오는 3스테이지부터는 눈 바닥. 그림에 윗단이 포함돼 Edge는 꺼 두었고, 프리팹 Fill 기본 스프라이트는 1스테이지와 같은 GrassGround라 에디터에서도 풀 바닥이 보인다. 원본 그림은 지평선부터 아래 일부만 잘라 12×1.2에 맞췄다(세로 약 17% 눌림).
- 씬: `--- WORLD ---`(뷰 부모), `--- SYSTEMS ---` › `BattleSystem`.

## 검증 결과 (F07)
- EditMode 테스트 37개 추가(`DamageCalculator` 6, `CombatActor`·`TargetSelector` 17, `BattleSystem` 9, 뷰 5), 전체 172개 통과.
- Play 모드: 허수아비 3개(체력 200·방어력 8) 웨이브가 반복 클리어되며 `[Battle] 웨이브 n 클리어 — 총 피해량 600.0, 처치 시간 …초, 유닛 …명` 로그가 찍힌다.
- **핵심 가설 1차 확인**: 격자에서 유물을 옮겨 활의 인원이 0 → 1이 되자 유닛이 2명 → 3명이 되었고 처치 시간이 약 57초 → 36초로 줄었다(배치가 전투력을 바꾼다).
- (F16에서 해소: 허수아비 체력·방어력은 스테이지 표 값, 최소 피해 10) 임시 수치(허수아비 체력 200 등)는 밸런스 미확정이다. 검의 피해가 최소 피해(5)에 걸려 있어 기획서 8.4 권고대로 허수아비 방어력·직업 공격력을 다시 맞춰야 한다.

## F13: 웨이브 통계 오버레이 (검증 지표)

배치를 바꿀 때마다 Console 로그를 뒤지지 않고 "시너지가 실제로 얼마나 달라지는지"를 화면에서 바로 비교하는 테스트 편의 기능이다(기획서 8장·11.3).

### 규칙
- **기록 단위**: 웨이브가 클리어될 때(`OnWaveCleared`) 한 줄을 추가한다. 항목은 웨이브 번호, **처치 시간**, **총 피해량**, **DPS**(총 피해량 ÷ 처치 시간, 처치 시간 0이면 0), 유닛 수, **배치 변경 표시(`*`)**.
- **직전 대비 증감**: 직전 기록이 있으면 처치 시간 증감(`WaveRecord.ClearTimeDelta`)과 총 피해량 증감(`DamageDelta`)을 계산한다. 화면에는 처치 시간 증감만 표시하며, **줄어들수록 좋으므로** 감소=초록 `-21.0초`, 증가=빨강 `+15.5초`, ±0.05초 이내=회색 `±0초`. 첫 기록은 증감 없음.
- **배치 변경 표시(`*`)**: 직전 기록이 만들어진 뒤(그 웨이브가 클리어된 뒤) `InventorySystem.OnLayoutChanged`가 한 번이라도 있었으면 그 줄에 `*`를 붙인다. 드래그 이동·교체뿐 아니라 **드랍 회수로 새 아이템이 배치되는 것도 포함**하므로, 드랍 루프가 도는 동안은 대부분의 줄에 `*`가 붙는다. 첫 웨이브 시작 전의 초기 배치는 변경으로 치지 않는다(기록이 없을 때의 `OnWaveStarted`에서 플래그를 초기화).
- **개수**: 최근 `GameBalanceSO.StatsHistoryCount`(5)개만 보관하고 오래된 것부터 버린다. 세션 중에만 유지(저장·초기화 키 없음).
- **진행 중 줄**: 현재 웨이브의 경과 시간(`BattleSystem.WaveElapsed`)과 누적 피해량(`WaveDamage`)을 매 프레임 갱신(scaled time). 웨이브 사이(`COLLECT`/`NEXT`)와 첫 웨이브 전에는 `다음 웨이브 준비 중`.
- **표시·토글**: 항상 표시하고 `F2`로 켜고 끈다(`StatsSystem`이 폴링). 최신 기록이 위. 문구 예(2026-12-06 형식): `1-3  22.2초 (-47.8초)  피해 800  DPS 36 *`, 실패는 `1-3  실패 30.0초  피해 420  DPS 14`.
- 빙고 효과 "전투 시간"은 웨이브 제한 시간이 생겨야 의미가 있어 보류 상태를 유지한다.

### 변경 (2026-12-06)
- **실패 기록**: 제한 시간 초과로 실패한 웨이브도 기록한다. `BattleSystem.OnWaveFailed`는 `Action<int>`에서 `Action<WaveResult>`로 바뀌었다(실패 시점의 총 피해·경과 시간·유닛 수). `StageSystem`이 실패 즉시 새 웨이브를 시작해 `WaveElapsed`·`WaveDamage`가 초기화되므로 결과를 이벤트에 담아 보낸다. 실패 기록은 증감 없음(`HasPrevious=false`)이고 DPS는 `피해/경과 시간`이다. 보관 개수는 실패도 1개로 센다.
- **스테이지-웨이브 번호**: 기록에 `StageNumber`·`StageWave`(스테이지 안 1부터)·`Failed`가 붙는다. `StatsSystem`이 `OnWaveStarted`에서 `StageSystem`의 번호를 누적 웨이브 번호(`WaveResult.WaveIndex`)를 키로 저장해 두고, 클리어·실패 때 그 키로 찾는다(실패 처리 중 새 웨이브 시작이 먼저 끼어들어도 실패한 웨이브의 번호가 들어간다). `StatsSystem.stage`가 없으면 0-0이다.
- **증감은 클리어끼리만**: 직전 **클리어** 기록과 비교하고 사이의 실패 기록은 건너뛴다.
- **줄 형식**(좁은 폭용, 유닛 수 표기 없음): 클리어 `1-2  36.2초 (-21.0초)  피해 600  DPS 17 *`, 실패 `1-3  <빨강>실패</빨강> 30.0초  피해 420  DPS 14 *`, 진행 중 `진행 1-2 · 12.3초 · 피해 240`. 스테이지 번호가 0이면 `#누적번호`로 대신한다. DPS·피해는 정수. 머리말은 그대로. 진행 중 번호는 `StatsSystem.CurrentStageNumber`·`CurrentStageWave`를 `StatsOverlayUI`가 읽는다.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `WaveRecord` | `Logic/` | 기록 한 줄(결과·배치 변경·DPS·직전 클리어 대비 증감·스테이지-웨이브 번호·실패 여부) |
| `WaveStatsLog` | `Logic/` | 최근 N개 보관, `Add(result, layoutChanged, stageNumber, stageWave, failed)`로 증감·DPS 계산, 가득 차면 오래된 것 제거, `Clear` |
| `WaveStatsFormatter` | `Logic/` | 기록 줄·진행 중 줄·대기 줄 문구(리치 텍스트 색 태그) |
| `StatsSystem` | `Systems/` | `OnWaveStarted`·`OnWaveCleared`·`OnLayoutChanged` 구독(`OnEnable`/`OnDisable` 대칭), 기록·배치 변경 플래그, `F2` 토글, 이벤트 `OnRecordsChanged`·`OnVisibilityChanged(bool)`, `Records`, `OverlayVisible` |
| `BattleSystem` (확장) | `Systems/` | 읽기 전용 `WaveElapsed`·`WaveDamage` (동작 변경 없음) |
| `StatsOverlayUI` | `UI/` | 배경 + 본문 `Text`. 이벤트와 `Update`로 본문을 갱신(글이 같으면 건드리지 않음). 컴포넌트는 항상 켜진 루트에 두고 `Panel`만 켜고 꺼서 토글 중에도 구독이 유지된다 |

### 씬
`Canvas` › `StatsOverlay`(`StatsOverlayUI`, 2026-12-06부터 **부대 패널 바로 아래·전투 영역 위**(중앙 앵커, 피벗 왼쪽 위, 위치 (-872, -92), 크기 510×160 (2026-12-13 부대 패널 두루마리 교체로 폭 510에 맞춤), 본문 16pt — 부대 패널과 왼쪽 끝·폭을 맞춤), 자식 `Panel`(반투명 배경 `Image`) › `Body`(`Text`), 입력 차단 없음, `ToastUI` 바로 아래) / `--- SYSTEMS ---` › `StatsSystem`(`BattleSystem`·`InventorySystem`·`StageSystem`(2026-12-06)·`GameBalanceSO` 참조). 계획서는 오른쪽 위였으나 인벤토리 창을 열면 오른쪽의 정보 문구(`PreviewInfoText`)와 겹쳐 왼쪽 위로 옮겼다(부대 패널·창·토스트와 겹치지 않음). `GameBalance.asset`에 `StatsHistoryCount` 5 기록.

### 검증 결과 (F13)
- EditMode 테스트 31개 추가(`WaveStatsLog` 8, `WaveStatsFormatter` 6, `StatsSystem` 8, `StatsOverlayUI` 6, `BattleSystem` 진행 중 통계 3), 전체 **507개 통과**, Console 에러 0.
- Play 모드(`battle.Tick`·`loot.Tick`을 반복): 진행 중 줄이 `진행 중 #2 · 2.0초 · 피해 0`처럼 갱신되고, 웨이브 사이에는 `다음 웨이브 준비 중`이 나왔다. 기록 3개가 최신이 위로 쌓였고 처치 시간 증감이 직전 대비로 계산됐다(`#2 70.0초` → `#3 22.2초 (-47.8초) *` → `#4 18.4초 (-3.8초) *`, 드랍 회수로 유닛이 2 → 6 → 8명이 되어 처치 시간이 줄었고 배치 변경이 `*`로 표시됨). `ToggleOverlay`로 숨김·표시가 오갔다.
- **실제 `F2` 키, 오버레이의 위치·글자 겹침·색, 시간 흐름에서의 갱신은 눈으로 확인하지 못했다**(자동 입력 주입 불가, 에디터에 포커스가 없으면 Game 뷰가 갱신되지 않는다). 사용자가 Play 모드에서 직접 확인하는 것을 권장한다. 특히 인벤토리 창·토스트·팝업과 겹치는지 봐 주세요.

## 미결·후속
- (F11에서 완료) 웨이브 `COLLECT` 상태, 적 등급·드랍, 회수 루프.
- (F13에서 완료) 웨이브 통계 오버레이. 기록 초기화 키·파일 저장·그래프는 만들지 않았다. "내가 직접 옮긴 경우만 `*`"처럼 표시 기준을 좁히는 것도 필요하면 후속으로 한다(지금은 드랍 회수 배치도 포함).
- (2026-12-05 완료) 방향별 공격 방식의 대상 수·피해 배율·공속 배율 반영. `AttackModeSO.Radius`·`Angle`·`HitCount`·`HitInterval`은 제거했고, `Type`은 연출용으로 남겼다. `UseProjectile`은 같은 날 투사체 공격에 쓰기 시작했다(위 "투사체 공격").
- 투사체: 화살 이미지는 임시(`Art/Projectiles/Arrow.png`, 48×12px)이고 종류는 1종이다. 직업·무기별 투사체 모양(SO `Sprite`)은 필요해지면 추가한다. EditMode 737개 통과, **Play 모드 확인은 하지 않았다**(포물선 모양·비행 시간·1스테이지 클리어 시간).
