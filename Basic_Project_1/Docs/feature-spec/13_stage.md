# 13. 스테이지·판·웨이브 보상 (F16)

> 기획 `기획/스테이지 설계` 기준. 상태: **(구현됨: 코드·테스트·에셋·씬. 밸런스는 F14 미구현 때문에 미달 — 아래 "밸런스 점검")**

## 데이터 — 스테이지 1개 = 에셋 1개
기획서 표의 한 행이 `Datas/Stages/Stage1~5` 하나에 그대로 보이게 한다.

| `StageSO` 필드 | 내용 |
|---|---|
| `Number` | 1~5 |
| `DropGeneration` | 드랍 세대(1~2 → `Gen1`, 3~5 → `Gen2`). **드랍 레벨 = 세대 `StartLevel`**(1 / 10)이라 따로 두지 않는다 |
| `DropTable` | `Drops/DropGen1`(스테이지 1~2) / `DropGen2`(3~5) |
| `WaveGold` / `WaveExp` | 웨이브 클리어 골드 15/25/45/60/75, 무기당 경험치 10/15/30/40/50 |
| `Waves` | `WaveSpec` 3개: 일반 허수아비 3마리 / 3마리 / 보스 1마리 |

- `WaveSpec`(인라인 `[Serializable]`) = `Enemy`(외형·이름), `Count`, `MaxHP`(마리당), `Defense`. 체력·방어력은 스테이지×웨이브마다 달라 적 SO가 아니라 웨이브에 둔다(기획서 5-1 표 그대로).
  - 2026-12-05 기획 갱신 값(일반 방어력 / 보스 방어력 / 1웨이브 / 2웨이브 / 보스 체력): 1스테이지 0 / 20 / 2,500 / 2,800 / 4,750 · 2스테이지 20 / 65 / 7,150 / 7,950 / 10,200 · 3스테이지 35 / 100 / 12,850 / 14,300 / 18,150 · 4스테이지 40 / 110 / 16,900 / 18,750 / 23,900 · 5스테이지 45 / 130 / 22,750 / 25,300 / 32,450 (`StageAssetTests`로 고정).
- `EnemyDataSO`는 `Tier`·`DisplayName`·`Sprite`만 남겼다. `MaxHP`·`Defense`는 `WaveSpec`으로, `DropTable`은 `StageSO`로 옮겼다. `ScarecrowElite`는 기획서에 쓰이는 곳이 없어 2026-12-05에 에셋을 삭제했다(`EnemyTierType.ELITE`는 유지).
- 기존 `WaveDataSO`와 `Waves/TestWave`·`BossWave`, `Drops/DropElite`·`DropBoss`는 삭제했다(`DropNormal`은 `DropGen2`로 이름을 바꿨다).
- `GenerationSO.StageMin/StageMax`는 `StageSO.DropGeneration`과 같은 사실을 두 곳에서 말해 삭제했다(스테이지 ↔ 세대는 `StageSO`만 기준).
- `GameBalanceSO`: `WaveTimeLimit` 30, `SpawnSpacing` 1.2(`WaveDataSO`에서 이동), `MinDamage` **10**(기획 피해 공식. 2026-12-05 기획 갱신으로 50 → 10).
- 공격 방식은 기획 「아이템 설계」 6장 표를 따른다([11장](11_data_so.md) 에셋 표).

## 판 흐름 (`StageSystem`)
```
StartStage(i) → 웨이브 1 요청(BattleSystem.StartWave) ─ ENGAGE
  전멸(OnWaveCleared) → 골드 +WaveGold, 경험치 +WaveExp, 드랍 굴림 ─ COLLECT
  회수 완료(OnCollectFinished, 드랍 없으면 즉시) ─ NEXT (WaveDelay 1초)
  → 다음 웨이브 / 마지막이었으면 판 클리어: 최고 기록 갱신, **다음 스테이지 웨이브 1부터 자동 시작**(마지막 스테이지는 같은 스테이지 반복)
  30초 초과(OnWaveFailed) → 판 실패: 실패 UI 없이 같은 스테이지 웨이브 1부터 바로 다시 시작
```
- 상태는 `WaveStateType`(`ENGAGE/COLLECT/NEXT`)을 `StageSystem.State`로 쓴다. `BattleSystem`은 웨이브 한 개만 싸우고(전멸 → `NEXT`, 초과 → 새 멤버 `FAILED`) 다음 웨이브를 스스로 시작하지 않는다. `StageSystem`은 `OnWaveFailed`를 받는 즉시 재시작하므로 `FAILED`에 머물지 않는다.
- 유닛이 0명인 동안은 전투 시간이 흐르지 않아 제한 시간도 멈춘다(기존 규칙 유지). 인벤토리 창을 열어도 전투는 멈추지 않는다([03장](03_windows_pause.md)).
- 보상은 **웨이브마다** 지급하므로 판에 실패해도 이미 받은 골드·경험치·드랍은 남는다. 실패하면 사용자 입력 없이 **방금 하던 스테이지**를 웨이브 1부터 다시 돈다(이전 스테이지로 내려가지 않음).
- 경험치는 드랍보다 먼저 지급한다(그 웨이브에서 나온 무기는 그 웨이브 경험치를 받지 않는다).
- **스테이지 이동**(2026-12-05 변경, 사용자 결정): 스테이지의 마지막 웨이브를 클리어하면 드랍 회수와 웨이브 대기(`WaveDelay`)가 끝난 뒤 **자동으로 다음 스테이지로 넘어간다**(`StageSystem.AdvanceWave` → `StartStage(다음)`). 마지막 스테이지는 넘어갈 곳이 없어 같은 스테이지를 처음부터 반복한다. 이전 스테이지로 돌아가도 그 스테이지를 클리어하면 다시 다음으로 넘어가므로, 같은 스테이지를 계속 도는 방법은 없다(마지막 스테이지 제외). 한 번이라도 클리어한 스테이지에서 "다음 ▶" 버튼이 열린다. "◀ 이전"은 언제나 가능(첫 스테이지 제외). 이동하면 회수 중이던 드랍은 획득 없이 정리된다.

## 드랍 (기존 09장 규칙에서 바뀐 점)
- 적 처치마다 굴리던 것을 **웨이브 클리어 때 1회** 굴린다(`LootSystem.DropWave`). 아이콘은 마지막으로 쓰러진 적 위치(`BattleSystem.LastKillPosition`)에 뜬다.
- 드랍 확률 = `DropChance + ChanceIncrease × 연속 미드랍 횟수`(최대 1, `DropRoller.GetDropChance`). 드랍되면 미드랍 횟수 0. 1~2스테이지 50 → 75 → 100%, 3~5스테이지 20 → 40 → … → 100%.
- 기존 "웨이브 보장(마지막 적 확정 드랍)"은 기획서와 충돌해 없앴다. `DropRoller.Roll`의 `forceDrop` 인자는 남아 있지만 게임에서는 쓰지 않는다.
- 종류 65/25/10, 등급 70/25/5(유물도 이 등급 가중치로 등급을 먼저 굴려 그 등급 유물에서 고른다, 2026-12-06). 무기 풀: `DropGen1` = 검·활·창, `DropGen2` = + 갈고리(`Saw`)·쌍도끼. `DropGen2`의 활·창 가중치는 0이다(2026-12-06, 2세대 활·창 아트가 없어 당분간 드랍 금지, 항목은 남김). 유물 4·지원 4는 두 테이블 공통.
- 기존 보정 규칙(종류 보정·연속 방지·등급 천장 15)은 기획서에 언급이 없어 **유지**했다 `(결정 필요)`.

## 골드
- `GoldSystem`(`Gold`, `Add`, `OnGoldChanged`). 표시는 인벤토리 창 아래 줄 오른쪽([부대]·[대기] 버튼과 같은 줄) `GoldUI`("골드 N"). 소비(강화·판매)는 범위 밖.

## UI
- `StageHudUI`(`Canvas/StageHud`, 인벤토리 창보다 아래 순서): 위쪽 바 "◀ 이전 · 스테이지 N · 웨이브 n/3 · 남은 초 · 다음 ▶". 남은 시간은 전투 중에만 보인다.
- 판 실패 UI는 없다(사용자 결정, 2026-12-05). 웨이브 표시가 `1/3`로 돌아가고 남은 시간이 다시 30초부터 줄어드는 것으로 드러난다. 로그 `[Stage] N스테이지 판 실패 — 처음부터 다시`.

## 파일
| 파일 | 위치 | 내용 |
|---|---|---|
| `StageSO`, `WaveSpec` | `Data/` | 위 데이터 |
| `StageSystem`, `GoldSystem` | `Systems/` (`SYSTEMS/Core`) | 판 진행, 골드 |
| `StageHudUI`, `GoldUI` | `UI/` | 표시·버튼 |
| 변경 | `BattleSystem`(`StartWave(WaveSpec)`, `OnWaveFailed`, `TimeLimit`, `LastKillPosition`, `loot`·`wave` 참조 제거), `LootSystem`(`DropWave`, `Clear`, `MissCount`, 이벤트 구독·`battle`·`dropGeneration` 제거), `GrowthSystem`(`OnWaveCleared` 구독·임시 경험치 제거), `DropContext.MissCount`, `DropTableSO.ChanceIncrease` | |

## 밸런스 점검 (2026-12-05 갱신 후, 계산값)
- 시작 부대(1세대 일반 검·활·창 각 1명, 모두 세로)의 방어력 0 기준 초당 피해: 검 100 × 0.6 × 3마리 = 180, 활 82 × 0.7 × 2마리 × 1.3 = 149, 창 118 × 1.0 × 0.77 = 91 → 합 약 420. 1스테이지 1웨이브(2,500 × 3)는 약 18초로 기획 기준과 맞는다. Play 모드 실측은 아직 하지 않았다.

## 밸런스 점검 (2026-12-05, 기획 갱신 전 수치 기준 — 지금은 해당 없음)
- 시작 부대(1세대 일반 검·활·창, 각 1명, 공격력 100, 세 무기 모두 광역 0.6)로 **1스테이지 1웨이브를 30초 안에 못 깬다**: 30초 피해 4,940 / 필요 7,800.
- 원인: 공격 방식 5종(F14, 보류)이 없어 광역 공격도 **한 마리만** 때리고 배율 0.6만 깎인다. 기획서 체력은 광역이 여러 마리를 맞힌다는 전제다(허수아비 3마리면 광역 실효 피해 ×3).
- 흐름 자체(보상·레벨업·드랍 확률 상승·판 클리어 반복·다음 스테이지·실패 후 재시작)는 적 체력을 코드로 깎아 Play 모드에서 확인했다.

## 범위 밖
강화·판매(골드 소비), 3세대 이후, 공격 방식 5종(F14), 판 클리어 연출.
