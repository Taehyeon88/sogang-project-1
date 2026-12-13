# 09. 드랍·회수 루프 (F11)

> 기획서 10장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — 아이템 팝업·강조는 F12에서 구현([10_popup_highlight.md](10_popup_highlight.md)), 통계 오버레이는 F13.

## 범위
> **F16에서 변경**: 드랍은 적 처치마다가 아니라 **웨이브 클리어 때 1회** `StageSystem`이 `LootSystem.DropWave(table, generation, position)`로 요청한다. 테이블·세대는 `StageSO`, 확률은 연속 미드랍마다 `ChanceIncrease`만큼 오른다. 웨이브 보장은 삭제, `LootSystem`은 이벤트를 구독하지 않는다. 자세한 내용은 [13_stage.md](13_stage.md). 아래는 F11 당시 규칙이며 굴림 4단계·보정·천장·회수 연출은 그대로다.

적 처치 → 드랍 굴림 → 웨이브 끝에 회수 연출 → 획득 큐(`InventorySystem.Acquire`) → 다음 웨이브. 프로토타입 목표 "배치 → 전투 → 드랍 → 회수 → 다시 전투"의 마지막 조각이며, 이로써 임시 `TestSupplySystem`(G 키)은 제거됐다.

## 규칙
- **굴림 4단계**: 드랍 여부(적 등급별 확률) → 종류(무기/유물/지원) → 아이템 → 아이템 등급(F15: 추가 수치가 있는 무기·지원만, 그 외 일반). **유물은 순서가 종류 → 등급 → 아이템**이다(2026-12-06): 테이블 `RarityWeights`로 등급을 먼저 굴리고 그 등급의 유물 중에서 고르며(없으면 유물 전체), 결과 등급은 유물 SO 고정 등급이다. 종류~등급은 `Rolls`(드랍 개수)만큼 반복한다. 결과는 `ItemSpec`이며 무기에는 스테이지의 `DropGeneration`을 붙인다(F16).
- **등급별 수치(기획서 10.2 초안, `Assets/Datas/Drops/`)**: 일반 — 드랍 30%, 1개, 등급(일반·희귀·에픽)은 F15에서 세 테이블 모두 70/25/5(기획 「아이템 세대·등급 설계」, 에셋 수정은 사용자) / 정예 — 100%, 1개 / 보스 — 100%, 2개. 종류 가중치는 세 테이블 모두 무기 45 / 유물 35 / 지원 20.
- **종류 보정(10.3)**: 격자 무기가 `WeaponBoostMaxCount`(2) 이하면 무기 ×`WeaponBoostMultiplier`(2). 격자 유물이 무기 수 이상이면 유물 ×`RelicOverWeaponMultiplier`(0.5). 격자 개수는 `InventorySystem.Current.Grid` 기준.
- **천장**: 희귀(`RARE`) 이상이 `PityThreshold`(15)번 연속 안 나오면 다음 드랍은 희귀 이상 확정(등급 단계에서 일반 제외). 희귀 이상이 나오면 카운터 0. 유물은 실제로 나온 SO 등급으로 센다(천장이 켜지면 유물도 희귀 이상을 굴리고, 그 등급 유물이 없어 일반 유물이 나오면 카운터는 계속 오른다). 웨이브를 넘어 유지한다.
- **연속 방지**: 직전에 나온 아이템은 가중치 ×`RepeatItemMultiplier`(0.5). 웨이브를 넘어 유지하며, 한 적의 여러 굴림 사이에도 적용된다.
- **풀 대체(구현 시 정한 기본값)**: 고른 종류에 아이템이 없으면 풀 전체에서 고른다. 풀이 아예 비면 드랍 없음 + `Debug.LogError`. (F15에서 등급이 아이템과 독립이 되어 희귀도별 대체는 없어졌다)
- **웨이브 보장(10.4)** — F16에서 삭제(스테이지 기획의 오르는 확률과 충돌): 정상 굴림에서도 웨이브 전체에 드랍이 하나도 없으면, **마지막 적**이 1개를 확정 드랍한다(드랍 확률 판정 생략, 그 적의 테이블). 정상 굴림 결과가 있으면 추가하지 않는다. (구현 중 발견한 버그: 보장을 "마지막 적이면 항상 1회 굴림"으로 처리하면 보스의 2개 드랍이 1개로 줄어든다. 정상 굴림을 먼저 하고 결과가 비었을 때만 보장하도록 고쳤다.)
- **회수 흐름(10.5)**: 적이 죽으면 굴림 결과가 있을 때 그 자리에 등급 색(`RarityTableSO`) **드랍 아이콘**(정사각형, 등급 색만. F24: `RarityEntry.DropBeam`이 지정돼 있고 `DropView`에 빛기둥 자식이 연결돼 있으면 네모 대신 등급별 반복 빛기둥을 보인다, [17_vfx.md](17_vfx.md). 무슨 아이템인지는 회수 뒤 인벤토리에서 보인다 — 2026-12-13 사용자 결정)이 생긴다. 웨이브가 끝나면(`OnWaveCleared`) 아이콘은 `DropShowDuration`(3초, 2026-12-13 변경) 동안 **그 자리에 머문다**(아직 획득 전). 표시가 끝나면 보관한 아이템을 **한 번에 `Acquire`**(희귀도순 → 자동 배치 → 대기 → 버림, [04_acquire_tray.md](04_acquire_tray.md))해 도착지를 확정하고, 아이콘을 치우며 `OnCollectStarted(IReadOnlyList<CollectFlight>)`를 알린다(아이템마다 드랍의 월드 시작 위치·`AcquireResult`·등급 색; 획득 결과는 희귀도순이라 드랍 순서와 다르므로 같은 아이템의 드랍과 짝지음). `CollectFlightUI`가 등급 색 **점**을 드랍 화면 위치에서 도착지까지 `CollectDuration`(0.5초) 동안 가속 이동시킨다(도착지: 인벤토리 창이 열려 있으면 격자 아이템 영역·창고 칸, 닫혀 있으면 인벤토리 버튼; 소멸(DISCARDED)은 제자리에서 위로 뜨며 옅어짐; 날아가는 동안 도착지의 새 아이템은 숨김). `CollectDuration`이 지나면 `OnCollectFinished`. 다음 웨이브는 클리어부터 `WaveDelay`(5초, 표시·회수 포함)가 지난 뒤 시작하며, 표시+회수가 더 길면 회수가 끝나는 즉시 시작한다. (이전: 아이콘이 부대 쪽으로 이동하던 연출은 `DropView.StartCollect`로 코드만 남고 `LootSystem`은 더 부르지 않는다.) 웨이브 도중에는 인벤토리를 바꾸지 않는다. 회수 연출은 scaled time이며, 인벤토리 창이 열려 있어도 진행된다(드래그 중이면 미리보기가 새 격자로 갱신된다, [03_windows_pause.md](03_windows_pause.md)). 드랍이 없으면 회수 연출 없이 즉시 끝난다(다음 웨이브는 그래도 클리어부터 `WaveDelay`가 지나야 시작). 표시 중 `Clear()`는 획득 없이 정리하고, 회수 연출 중 `Clear()`는 이미 획득한 뒤라 타이머만 멈춘다(완료 알림 없음). `InventorySystem.Acquire`는 처리한 순서대로 `IReadOnlyList<AcquireResult>`를 돌려준다.
- **웨이브 상태**: `ENGAGE → COLLECT → NEXT(WaveDelay) → ENGAGE`. `BattleSystem.loot`가 비어 있으면 기존처럼 `ENGAGE → NEXT`. 새 웨이브가 시작되면(`OnWaveStarted`) 회수하지 못한 잔여 드랍은 정리한다.
- **기획서와의 차이**: architecture 초안의 `SPAWN`/`CLEAR`는 만들지 않았다(현재 코드에서 즉시 지나가는 순간이라 상태로 둘 이유가 없다). 기획서 10.5는 "큐 처리가 끝나면 바로 다음 웨이브"인데 `WaveDelay`(5초, 2026-12-13 1초→5초: 드랍 등급 확인·보스 경고 시간)를 그대로 두어 COLLECT 뒤에 NEXT 대기를 둔다(`WaveDelay`를 0으로 두면 기획서대로).

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `EnemyTierType`, `ItemCategoryType` | `Enums/` | 적 등급(`NORMAL/ELITE/BOSS`), 아이템 종류(`WEAPON/RELIC/SUPPORT`) |
| `WaveStateType` (확장) | `Enums/` | `COLLECT` 추가 |
| `DropTableSO`, `DropPoolEntry` | `Data/` | 드랍 확률·개수, 종류·희귀도 가중치 목록, 풀(아이템+가중치) |
| `EnemyDataSO` (확장) | `Data/` | `Tier` (`DropTable`은 F16에서 `StageSO`로 이동) |
| `GameBalanceSO` (확장) | `Data/` | `DropShowDuration`(2026-12-13), `CollectDuration`, `WeaponBoostMaxCount`, `WeaponBoostMultiplier`, `RelicOverWeaponMultiplier`, `RepeatItemMultiplier` (`PityThreshold`는 기존) |
| `WeightedPicker` | `Logic/` | 가중치 선택(0 이하 제외) |
| `DropContext`, `DropRules`, `DropRollResult` | `Logic/` | 굴림 입력 상태 / 보정 수치(`DropRules.From(GameBalanceSO)`) / 결과 |
| `DropRoller` | `Logic/` | 순수 함수 `Roll(table, context, rules, forceDrop, rng)`. 난수는 `Func<float>`로 주입. F16: 드랍 여부는 `GetDropChance(table, context.MissCount)`, `forceDrop`은 게임에서 쓰지 않음 |
| `LootSystem` | `Systems/` | `OnEnemyKilled`로 굴림·아이콘 생성, `OnWaveCleared`로 회수, `OnWaveStarted`로 정리. 이벤트 `OnCollectFinished`. 테스트용 `SetRandom`. 드랍 아이콘 색은 `InventorySystem.RarityTable`의 등급 색, 아이콘은 프리팹 기본 정사각형(아이템 외형·이름은 보이지 않음, 2026-12-13) |
| `BattleSystem` (확장) | `Systems/` | 선택 참조 `loot`. 이벤트 `OnWaveStarted(int)`. `COLLECT` 상태와 `OnCollectFinished` 대기 |
| `DropView` | `Views/` | 등급 색 아이콘 표시(이름 칸은 비움), `StartCollect(target, seconds)`·`Tick(dt)` 이동. 아트 교체 시 스프라이트만 바꾸면 된다 |
| `EnemyView` (확장) | `Views/` | `Data`(드랍 테이블을 읽기 위해) |

- 통신(F16에서 변경: `StageSystem` → `LootSystem.DropWave`/`Clear` 직접 호출, `OnCollectFinished`는 `StageSystem`이 구독. 아래는 F11 당시): `BattleSystem`이 `OnEnemyKilled`·`OnWaveCleared`·`OnWaveStarted`의 단일 발행자이고 `LootSystem`이 구독한다. `LootSystem`은 `InventorySystem.Acquire`를 직접 호출하고(아래 방향 요청), 회수가 끝나면 `OnCollectFinished`를 발행해 `BattleSystem`이 `NEXT`로 넘어간다(두 시스템은 직렬화 참조를 서로 갖지만 호출은 이벤트로만 오간다). 구독은 `OnEnable`/`OnDisable` 대칭.

## 데이터 에셋 (`Assets/Datas/`, 임시 밸런스)
- `Items/`: 기존 4종(검·활 일반, 양육 유물·기수 고급)에 단검(고급), 장검·장궁(희귀), 성검(전설)(F15에서 등급이 개체 값이 되어 이 네 무기 에셋은 삭제), 불씨(일반)·집중(희귀)·풍요(전설) 유물, 북(일반)·문장(희귀)·황금 깃발(전설) 지원을 더해 **종류×희귀도 12조합**을 모두 채웠다. 단검·장검·성검은 기존 검사, 장궁은 궁수를 재사용한다. 이후 사용자가 일반 무기 톱·쌍도끼·창을 추가했고, 각자 전용 직업(톱잡이·광전사·창병)을 가진다([11_data_so.md](11_data_so.md)).
- `Drops/`: `DropNormal`, `DropElite`, `DropBoss`(풀은 13→14개에서 신규 무기 3종을 더해 17개, 세 테이블이 같은 풀). 일반 무기는 검·활·톱·쌍도끼·창 5종이다.
- `Enemies/`: `Scarecrow`(일반, 체력 200), `ScarecrowElite`(정예, 체력 400, 더 큼), `ScarecrowBoss`(보스, 체력 800, 가장 큼). 방어력은 모두 8.
- `Waves/`: `TestWave` = 일반·일반·정예(현재 씬), `BossWave` = 보스 1(수동 교체용). 웨이브는 하나를 반복하며 순서 시스템은 없다.

## 씬
`--- SYSTEMS ---` › `LootSystem`(`BattleSystem`·`InventorySystem`·`SquadSystem`·`GameBalanceSO`·`--- WORLD ---` 참조), `BattleSystem.loot` 연결. `TestSupplySystem` 오브젝트는 제거했다. 드랍 아이콘은 코드가 만들어 `--- WORLD ---` 아래에 둔다(프리팹 없음).

## 검증 결과 (F11)
- EditMode 테스트: `WeightedPicker` 5, `DropRoller` 17, `DropView` 4, `LootSystem`·`BattleSystem` COLLECT 11, 데이터 에셋 8(전체 12조합 포함) 추가, `TestSupplySystem` 테스트 3 삭제, 전체 **388개 통과**, Console 에러 0.
- Play 모드(`battle.Tick`·`loot.Tick`을 반복해 웨이브를 빠르게 진행): 30웨이브 동안 `COLLECT`에 30번 진입, 획득 54건(배치 28 / 대기 7(가득 참) / 버림 19), 천장 카운터가 최대 15까지 올랐다가 초기화. 일반 3마리 웨이브에서 드랍 확률을 모두 탈락시켜도 웨이브 보장으로 1개 드랍. 보스 30웨이브 모두 2개 드랍, 일반 0개(고급/희귀/전설 26/22/12).
- **시각 확인은 못 했다**: 에디터에 포커스가 없으면 Game 뷰가 갱신되지 않는다. 드랍 아이콘 색·크기, 부대로 빨려 들어오는 연출, 토스트 겹침, 실제 시간 흐름에서의 밸런스 체감은 사용자가 Play 모드에서 직접 웨이브를 지켜보며 확인하는 것을 권장한다.

## 미결·후속
- 임시 수치(드랍 확률·가중치·허수아비 체력)는 밸런스 미확정이다. 웨이브를 오래 돌리면 격자가 가득 차 대기·버림이 늘어나므로, 실제 플레이에서 대기 7칸·희귀도 분포가 적절한지 확인이 필요하다(기획서 11.2).
- 웨이브 순서/난이도 상승, 보스 웨이브 등장 규칙은 없다(웨이브 에셋을 수동으로 바꿔 확인).
- F12에서 격자·대기 슬롯·유닛·부대 줄의 아이템 팝업·강조를 구현했다. 드랍 아이콘 자체에는 팝업이 없다(호버는 인벤토리 창이 열려 있을 때만). F13: 웨이브 통계 오버레이.
