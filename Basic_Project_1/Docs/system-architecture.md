# 시스템 설계 (system-architecture.md)

> 근거: Claude Docs 「인벤토리 퍼즐 × 자동전투 — 시스템 기획서 (프로토타입)」(rev 41)를 시스템 단위로 재구성한 설계안이다. 기획서와 어긋나면 기획서가 우선이다.
> 프로토타입 목표: **배치 → 유닛 생성·시너지 → 허수아비 공격 → 드랍 → 회수(인벤토리 배치) → 다시 전투** 한 바퀴 검증.
> 규약: ActionSystem 미사용, 순수 로직은 접미사 없이 `Logic/` 폴더로 구분. 코드 규칙은 [convention.md](convention.md), 폴더는 [Folder.md](Folder.md).

---

## 1. 계층 구조

의존은 위 → 아래로만 흐른다. 아래 계층은 위를 모른다(순환 금지).

| 계층 | 내용 | 규칙 |
|---|---|---|
| Presentation | `~UI`: Canvas 하위 시각 요소 / `~View`: 월드의 게임 오브젝트 시각 요소 | 표시·입력만. 계산 금지 |
| Orchestration | `~System` (Singleton MonoBehaviour) | 상태 보유, 흐름 조율, 이벤트 발행 |
| Creation | `~Creator` (Singleton MonoBehaviour) | View·UI 프리팹 생성·풀링만. System을 모르고 이벤트 없음 |
| Logic | 순수 C# 클래스 | MonoBehaviour 무의존, 단위 테스트 대상 |
| Data | ScriptableObject | 정의만. 런타임 변경 금지 |

`~UI` / `~View` 판별: **Canvas 안이면 `~UI`, 아니면 `~View`.**

## 2. 구성 요소

### 2-1. Data (SO)
| SO | 역할 |
|---|---|
| `UnitClassSO` | 직업 기본 스탯(공격력·체력·방어력·공속·사거리·이속·치명타·세대 공격력 배율), 색·스프라이트 |
| `AttackModeSO` | 공격 방식: 대상 수·피해 배율·공속 배율(형태 구분 없음, 이름은 연출용) |
| `ItemDataSO` → `WeaponItemSO` / `RelicItemSO` / `SupportItemSO` | 모양 / 무기: 직업·방향별 공격 방식·방향 고정·인원 상한·등급 추가 줄·세대별 외형 / 유물: 표식 / 지원: 버프·등급 가산 |
| `GenerationSO`, `RarityTableSO` | 세대(레벨 범위·성장 곡선·경험치 표), 등급(열리는 줄 수·색·강화 재료 보너스·유물/지원 판매가). [12장](feature-spec/12_item_generation_rarity.md) |
| `StageSO`(+ `WaveSpec`) | 스테이지 한 행: 드랍 세대·드랍 테이블·웨이브 보상(골드·경험치)·웨이브 구성(적·마리 수·체력·방어력). [13장](feature-spec/13_stage.md) |
| `EnemyDataSO`, `DropTableSO` | 허수아비(등급·이름·스프라이트), 스테이지 구간별 드랍 테이블(기본 확률·미드랍 증가분) |
| `BingoRuleSO`, `GameBalanceSO` | 빙고 단계 효과, 전역 수치(격자 크기·창고 18칸·천장 15·웨이브 대기·제한 시간 30초·최소 피해 10) |

### 2-2. Logic (순수 클래스, `Logic/`)
| 클래스 | 역할 |
|---|---|
| `ItemShape` | 회전·정규화, 표식 좌표 회전 |
| `GridModel` | 8×8 셀 상태, `CanPlace/Place/Remove/Replace`, **스냅샷 복제** |
| `ItemInstance`, `ItemSpec` | 아이템 개체(ID·SO·세대·등급·레벨·경험치, 격자↔대기에서 유지) / 획득 요청(ID 없음, `InventorySystem`이 발급) |
| `PlacedItem` | 아이템 개체(`Item`) + 위치 + 회전, `InstanceId` = 개체 ID |
| `ItemStatCalculator`, `ItemLevelCurve`, `ItemLeveling` | 개체 기본 스탯(곡선 공격력·등급 줄), 성장 곡선, 경험치·레벨업 |
| `AutoPlacer` | 빈칸에만 배치(회전 0→270°, 왼쪽 아래부터 행 우선). 유물은 자동 배치하지 않는다 |
| `RelicRules` | 유물 조건(맨 아래 줄·벽 필수·벽 금지·주변 8칸 고립: 어기면 표식 무효. 회전 불가는 `DragSession.Rotate`가 입력을 막음), 빙고 제외 칸 판정 (F18) |
| `SynergyResolver` | 격자 → 무기별 `SynergyResult`(인원, 최종 스탯, 효과 목록(출처·스탯·값)) |
| `BingoEvaluator` | 18줄 판정, 완성 줄 수 → 전체 버프 |
| `LayoutCalculator` | 배치 계산 단일 진입점: 격자 → `BingoEvaluator` → `SynergyResolver`(빙고 버프·희귀도 포함) → `LayoutSnapshot`. 실제 격자(`InventorySystem`)와 드래그 미리보기(`DragSession`)가 같이 쓴다 |
| `DamageCalculator` | `max(최소 피해 10, 공격력×배율×치명타 배율 − 방어력)` |
| `DropRoller` | 드랍 여부(연속 미드랍만큼 확률 상승) → 종류 → 아이템 → 등급 굴림 + 천장·종류 보정·연속 방지 (난수 주입), 결과는 `ItemSpec` |

### 2-3. Orchestration (`~System`)
| System | 역할 / 소유 상태 | 부속 |
|---|---|---|
| `DataSystem` | 공용 SO(`GameBalanceSO`·`BingoRuleSO`·`RarityTableSO`·`StartingLayoutSO`)를 한곳에 할당해 읽기 전용으로 제공. 실행 순서 -200(가장 먼저) | — |
| `InventorySystem` | `GridModel`, 대기 슬롯, 획득 큐 소유. 배치·교체·획득·개체 제거(판매·재료) 처리, 개체 ID 발급. 변경 시 `LayoutCalculator` 실행 후 `OnLayoutChanged` 발행. 스스로 초기화하지 않는다(`StartSettingSystem`이 요청) | `AcquisitionQueue`, `TrayModel` |
| `StartSettingSystem` | 게임 시작 시 `InventorySystem.Initialize` → 시작 배치(`TryPlaceNew`) → `Recalculate` 순으로 요청. 실제 배치 처리는 `InventorySystem` 몫. 실행 순서 -90 | — |
| `StageSystem` | 현재 스테이지·판 안의 웨이브 번호·클리어한 최고 스테이지 소유. 웨이브를 `BattleSystem`에 요청하고, 클리어 시 골드·경험치 지급과 드랍 굴림을 요청하고, 클리어부터 `WaveDelay`가 지나고 회수도 끝났으면 다음 웨이브(마지막이면 판 클리어 → 다음 스테이지 자동 시작, 마지막 스테이지는 반복). 제한 시간 초과 시 판 실패로 `FAILED` 상태에서 `FailRestartDelay`(2초) 기다린 뒤 같은 스테이지를 웨이브 1부터 다시 시작한다(실패 UI 없음). 마지막 웨이브 클리어 즉시 `OnStageCleared`, 실패 대기 시작에 `OnStageFailed` 발행(F24). 이전·다음 스테이지 요청을 받는다. 스테이지 고정(F19, `IsStageLocked`)이 켜져 있으면 판 클리어 뒤에도 같은 스테이지를 반복한다. 상태는 `WaveStateType`(`ENGAGE → COLLECT → NEXT`, 실패 시 `FAILED`). 다음 웨이브가 보스(`WaveRules.IsBoss`)이면 간격이 `BossWarningLead` 이하로 남았을 때 `OnBossWarning`을 간격당 한 번 발행(F24) | — |
| `TopmostSystem` | 게임 창 항상 위 상태(`IsTopmost`) 소유. 시작 시 `topmostOnStart`대로 적용하고 `SetTopmost`/`ToggleTopmost` 요청 시 `OnTopmostChanged`(F20) | `NativeWindow`(General, Windows 빌드 전용 Win32) |
| `WindowShapeSystem` | 인벤토리 닫힘 때 창 영역을 보이는 UI 사각형(전투 바닥·HUD 슬롯·통계·토스트·열린 팝업)으로 자르고 열림 때 풀어 투명 빈 곳이 뒤 앱 클릭을 가로채지 않게 한다. 창 크기·렌더 해상도는 그대로. `WindowSystem.OnInventoryWindowToggled` 구독 | `WindowRegionRule`(Logic), `NativeWindow`(`SetWindowRegion`/`ClearWindowRegion`) |
| `HudRevealSystem` | HUD 표시 여부(`IsRevealed`) 소유. 인벤토리 열림(`WindowSystem.IsInventoryOpen`)이거나 OS 커서가 닫힘 자리(`closedRevealArea`, ClosedSlot)+여유 안이면 표시, 아니면 지연 뒤 숨김. 변화 시 `OnRevealChanged(bool)`, 인벤토리 열림/닫힘 변화 시 `OnInventoryModeChanged(bool)`(F21, 2026-12-06) | `WindowSystem`(참조), `NativeWindow`(커서 위치), `HudRevealRule`·`HudRevealState`(Logic) |
| `GoldSystem` | 보유 골드 소유, `Add`·`TrySpend` 시 `OnGoldChanged` | — |
| `LockedCellHoverSystem` | 인벤토리 창이 열려 있고 드래그·아이템 메뉴·확인 팝업·해금 팝업이 없을 때 마우스가 잠긴 칸 위면 `GridUI.SetLockedHover(cell, 해금 가능 여부)` + `LockedCellTooltipUI.Show(rect, 비용, 가능 여부)`(마우스 폴링). 호버 중 클릭하면 `CellUnlockSystem.OpenPopup` 요청. 참조는 `[SerializeField]` | `TooltipPlacer`(Logic) |
| `FragmentSystem` | 보유 유물 조각 소유, `Add`·`TrySpend` 시 `OnFragmentsChanged`(`EnhanceSystem`이 유물 분해 때 지급, `CellUnlockSystem`이 칸 해금 때 차감) | — |
| `CellUnlockSystem` | 해금 팝업 상태(열림·대상 칸)·다음 비용 소유. `OpenPopup`/`ClosePopup`/`ConfirmUnlock`/`TryUnlock`(조각 차감 → `InventorySystem.UnlockCell`). 팝업이 열려 있는 동안 `HighlightSystem.Suppress`. `OnPopupChanged`·`OnCellUnlocked` 발행 (F23, [16장](feature-spec/16_cell_unlock.md)) | `CellUnlockRules`(Logic) |
| `EnhanceSystem` | 강화 창 상태(대상·재료) 소유, 강화(골드·재료 소모 → 판정 → 단계 +1)·판매(확인 → 제거 → 골드) 처리, 개체 강화 단계를 바꾸는 유일한 곳(F17) | `EnhanceCalculator` |
| `GrowthSystem` | `StageSystem` 요청으로 부대원이 있는 격자 무기에 경험치 지급(`ItemLeveling`), 바뀐 무기가 있으면 `InventorySystem.Recalculate` 요청 | — |
| `SquadSystem` | `SynergyResult`와 살아있는 유닛의 차이 반영(스폰·제거·스탯 갱신), 새 유닛에 배치 원 자리 부여 | `SquadReconciler`, `FormationPlanner` |
| `BattleSystem` | 요청받은 웨이브(`WaveSpec`) 한 개의 전투. `ENGAGE` → 전멸 시 `NEXT`(`OnWaveCleared`) / 제한 시간 초과 시 `FAILED`(`OnWaveFailed`). 다음 웨이브는 스스로 시작하지 않는다(F16) | `TargetSelector`, `CombatActor` |
| `LootSystem` | `StageSystem` 요청(`DropWave`)으로 웨이브 클리어 드랍을 한 번 굴림(미드랍 횟수·천장·직전 아이템 유지) → 아이콘을 `DropShowDuration` 동안 표시 → `Acquire`(반환값으로 도착지 확정) 후 `OnCollectStarted(CollectFlight 목록)` → `CollectDuration` 후 `OnCollectFinished`. `Clear`로 획득 전 드랍은 획득 없이 정리 | `DropRoller`, `DropView` |
| `WindowSystem` | 창 계층, 부속 패널 상태 복원(창을 열어도 전투는 멈추지 않음), 강화 창이 열려 있는 동안 부대 패널 숨김 | — |
| `DragDropSystem` | 입력 상태 머신(대기/드래그/놓기 판정/반영), 회전, 취소. 강화 창 칸에 놓으면 `EnhanceSystem`에 대상·재료 지정만 요청(F17) | — |
| `VfxSystem` | 전투 이펙트 재생(F24, `Feedback` 그룹). `SquadSystem.OnUnitSpawned`·`BattleSystem.OnEnemyHit`·`OnEnemyKilled`·`StageSystem.OnStageCleared`/`OnStageFailed`를 받아 `VfxLibrarySO`의 컷을 `VfxCreator`로 재생(소환=새 유닛 위치, 피격=맞은 적 몸통 가운데(치명타는 별도 컷), 처치=적 위치, 클리어=`battleCenter`, 실패=선두 유닛 위치·없으면 `battleCenter`). 계산 없음. 구현됨: 씬 연결은 사용자, Play 확인 전 | `VfxLibrarySO`, `VfxCreator` |
| `SfxSystem` | 효과음 재생(F22, `Feedback` 그룹). 드래그·창 토글·판매·강화·빙고 알림과 씬의 모든 Button 클릭에 소리를 낸다. 볼륨(`Volume`)·백그라운드 재생(`IsBackgroundOn`)을 소유하고 `AudioListener.volume`으로 반영(저장 안 함). 빙고는 직접 놓을 때만 울림 | `SfxLibrarySO`, `SfxRules` |
| `ItemMenuSystem` | 격자·대기 아이템 우클릭 메뉴(강화·판매) 열기·닫기, 선택을 `EnhanceSystem`에 요청(F17) | — |
| `HighlightSystem` | 호버 판정의 단일 발행자(F12): 부대 줄 → 대기 슬롯 → 격자 아이템 → 유닛 우선순위로 `HoverTarget`을 판정해 격자·전투·부대 패널 3자 강조(`InstanceId` 기반)를 동기화하고, 새로 완성된 빙고 줄을 알림 | `HoverTarget`, `BingoDiff` |
| `StatsSystem` | 웨이브 클리어·실패마다 통계 기록(스테이지-웨이브 번호 포함, 최근 N개, 직전 대비 증감, 배치 변경 표시)과 F2 오버레이 토글(F13) | `WaveStatsLog`, `WaveStatsFormatter` |
| `CheatSystem` | **임시 디버그 도구**: C 키로 유물 목록에서 임의 유물 4개를 `InventorySystem.Acquire`로 획득(항상 켜짐, 시연 빌드 전에 오브젝트 제거). 이벤트 없음 | — |
| `PopupSystem`, `ToastSystem` | 아이템 팝업(효과 출처 줄 단위, F12 구현: 0.3초 지연. 우클릭 고정은 F17에서 제거), 토스트(`ToastSystem`은 F10a 구현: `OnItemAcquired` → `ToastUI`) | `PopupContentBuilder`, `PopupPlacer` |

### 2-3a. Creation (`~Creator`)
| Creator | 역할 | 사용처 |
|---|---|---|
| `UnitCreator` | `UnitView`·`EnemyView` 프리팹을 `ObjectPool<T>`에서 꺼내(`GetUnit/GetEnemy`) 활성 루트(`VIEWS/Units`·`Enemies`)에 두고, 반납(`ReleaseUnit/ReleaseEnemy`) 시 `ResetForReuse` 후 비활성으로 `VIEWS/Pool`에 보관 | `SquadSystem`(유닛 스폰·제거), `BattleSystem`(웨이브 적 생성·정리) |
| `DropCreator` | `DropView` 프리팹을 같은 방식으로 관리(`GetDrop/ReleaseDrop`, 활성 루트 `VIEWS/Drops`) | `LootSystem` |
| `VfxCreator` | `VfxView` 프리팹을 풀링하는 전투 이펙트 생성기(`Play(VfxCue, 위치)`, 컷·클립이 비면 무시, 끝난 View는 스스로 `poolRoot`에 반납, `ActiveViews` 조회). 2026-12-13 F24 구현됨: 프리팹·씬 연결은 사용자, Play 확인 전 | `VfxSystem` |
| `CollectDotCreator` | 회수 점(Image) 프리팹을 풀링(`GetDot(부모)/ReleaseDot`, 2026-12-13). 구현됨: 프리팹·씬 연결은 사용자, Play 확인 전 | `CollectFlightUI` |
| `ToastCreator` | `ToastMessageUI` 프리팹을 `GetToast(부모)`로 꺼내 `ToastUI` 아래에 붙이고, `ReleaseToast`로 받으면 꺼서 `Canvas/ToastPool`에 보관 | `ToastUI` |
| `ProjectileCreator` | `ProjectileView` 프리팹(기본 화살, 공격 방식이 정하면 그 프리팹 — 프리팹마다 풀을 따로 둠)을 `ObjectPool<T>`에서 꺼내(`GetProjectile(prefab = null)`) 활성 루트(`VIEWS/Projectiles`)에 두고, 반납(`ReleaseProjectile`) 시 `ResetForReuse` 후 비활성으로 `VIEWS/Pool`에 보관 | `ProjectileSystem` |
| `DamageTextCreator` | `DamageTextView` 프리팹을 `Show(위치, 숫자, 색)`으로 띄우고, 연출이 끝나면 스스로 `VIEWS/Pool`에 반납(활성 루트 `VIEWS/DamageTexts`) | `BattleSystem`(피격 시) |

흐름: System이 `Get~()` 요청 → Creator가 풀에서 꺼내거나 새로 생성 → View 반환 → System이 `Initialize(...)`. 제거는 `Destroy` 대신 `Release~()`.

View 프리팹(`Assets/Prefabs/Views/`)은 **종류당 1개 공용**이고 자식(몸체·체력 바·이름·강조 등)을 미리 구성해 두며, View는 `[SerializeField]`로 참조만 한다(런타임에 자식을 만들지 않음). 직업·적별 외형은 각 SO의 `Sprite`(`Assets/Art/Units|Enemies/`)가 담당하고, 초기화 때 몸체 `SpriteRenderer`에 넣는다. 색·크기는 이미지 자체에 담는다.

### 2-4. Presentation
- **`~UI`**: `CollectFlightUI`(최상단 오버레이 캔버스, `LootSystem.OnCollectStarted` 구독, 회수 점 연출·도착지 아이템 숨김 `GridUI.SetItemHidden`/`TrayPanelUI.SetSlotHidden`; 2026-12-13 구현됨: 프리팹·씬 연결은 사용자, Play 확인 전), `BattleWindowUI`(2026-12-06부터 `StageHudUI` 프리팹 루트에 붙음), `BossWarningUI`(오버레이 Canvas, `StageSystem.OnBossWarning` 구독, 화면 가장자리 붉은 빛·WARNING 문구 깜빡임, `OnProgressChanged`가 `ENGAGE`면 숨김; 2026-12-13 F24 구현됨: 씬 연결은 사용자, Play 확인 전), `SlideHideUI`(`HudRevealSystem.OnRevealChanged` 구독, HUD 슬라이드 숨김, F21), `StageHudUI`(스테이지·웨이브·남은 시간, 이전/다음), `GoldUI`, `InventoryWindowUI`, `GridUI`, `SquadPanelUI`, `TrayPanelUI`, `ItemPopupUI`, `PlacementPreviewUI`, `ToastUI`, `StatsOverlayUI`, `BingoEffectUI`(F24: `GridUI` 형제 오버레이, `HighlightSystem.OnBingoCompleted` → 줄 칸마다 happy-sparkles 반짝임, `OnHoverTargetChanged`가 `BINGO_LABEL`이면 완성된 줄마다 `BorderGlowUI` 테두리를 보여 줌), `BorderGlowUI`(`Custom/UIBorderGlow` 머티리얼 복제본 소유, `Travel`/`Flash`, unscaled), `UIFrameAnimator`(`VfxClipSO`를 UI Image로 재생), `EnhanceFlashUI`(`EnhanceSystem.OnEnhanced` → 강화 창 대상 칸 `BorderGlowUI` 번쩍임. 구현됨: 씬 연결 전)
- **`~View`**: `UnitView`, `EnemyView`, `ProjectileView`(투사체, 회전 도끼는 상속한 `SpinProjectileView`), `DropView`(F24: 등급 빛기둥은 자식 `SpriteFrameAnimator`가 `VfxClipSO`를 재생), `DamageTextView`, `VfxView`(F24: 전투 이펙트 한 개, 컷 위치·크기 적용 후 자식 `SpriteFrameAnimator`로 재생, 끝나면 완료 콜백), `GroundView`(전투 바닥, `StageSystem.OnProgressChanged` 구독)

## 3. 참조 관계

```
DragDropSystem ──요청──▶ InventorySystem ──소유──▶ GridModel / TrayModel
                              │ OnLayoutChanged(Grid + SynergyResult + Bingo)
        ┌─────────────────────┼─────────────────┬──────────────┐
        ▼                     ▼                 ▼              ▼
   SquadSystem          SquadPanelUI     HighlightSystem   PopupSystem
        │
   StageSystem ──StartWave(WaveSpec)──▶ BattleSystem ──▶ UnitView / EnemyView
        ▲  │                                │ OnWaveCleared / OnWaveFailed
        │  └─ 클리어 시: GoldSystem.Add · GrowthSystem.GrantExp · LootSystem.DropWave
        └──── OnCollectFinished ── LootSystem ──획득 큐──▶ InventorySystem (AutoPlacer → 실패 시 Tray)
```

규칙
1. `SynergyResolver`가 유일한 계산 출처다. 미리보기·팝업·부대 패널·전투 스탯이 모두 같은 `SynergyResult`를 읽는다(팝업 숫자 = 전투 숫자).
2. `GridModel`은 `InventorySystem`만 변경한다. 나머지는 이벤트와 읽기 전용 스냅샷만 쓴다.
3. 드래그 미리보기는 격자 복제본에 `LayoutCalculator`를 돌려 계산한다(실제 격자와 같은 빙고·희귀도 규칙). 실제 격자는 드롭 확정 때만 바뀐다.
4. 격자와 유닛은 `PlacedItem.InstanceId` ↔ `UnitView.SourceWeaponId`로 서로 강조한다.
5. 인원·스탯은 `PlacedItem`에 저장하지 않고 `SynergyResult`로만 보관한다(파생값 중복 방지).
6. SO의 `dps`는 읽기 전용 표시값이다. 버프가 적용된 런타임 스탯은 별도 `UnitStats` 구조체에 둔다.

## 4. 통신 규칙 (`.Instance` 직접 호출 vs `Action` 이벤트)

기준: **요청**("~해줘", 결과를 받아야 함)은 위 → 아래 방향 `.Instance` 직접 호출, **알림**("~됐다", 발행자는 구독자를 모름)은 C# `Action` 이벤트. 구독은 `OnEnable`, 해제는 `OnDisable`에 대칭.

### 4-1. 직접 호출 (위 → 아래 요청)
| 호출자 | 대상 | 호출 내용 | 이유 |
|---|---|---|---|
| `DragDropSystem` | `InventorySystem.Instance` | `TryMove / TryReplace / PlaceFromTray / MoveToTray` (F10b 구현명) | 성공·실패·교체 결과를 반환값으로 받아야 함 |
| `DragDropSystem` | `ConfirmPopupUI` | `IsOpen / Cancel` | 열려 있는 확인 팝업(판매 확인) 동안 입력 차단·취소 |
| `LootSystem` | `InventorySystem.Instance` | `Acquire(items)` (F10a 구현명. 초안은 `Enqueue`) | 웨이브 종료 시 획득 큐 전달 요청 |
| `StartSettingSystem` | `InventorySystem` | `Initialize / TryPlaceNew / Recalculate` | 시작 배치 실행 요청(참조는 `[SerializeField]`) |
| `GrowthSystem` | `InventorySystem` | `Recalculate()` | 무기 레벨·경험치를 바꾼 뒤 재계산 요청 |
| `StageSystem` | `BattleSystem` / `GoldSystem` / `GrowthSystem` / `LootSystem` | `StartWave(WaveSpec)` / `Add(WaveGold)` / `GrantExp(WaveExp)` / `DropWave(DropTable, DropGeneration, 위치)`·`Clear()` | 판 진행과 웨이브 클리어 보상을 순서대로 요청(F16). 참조는 `[SerializeField]` |
| `StageHudUI` | `StageSystem` | `GoPrevious / GoNext` | 버튼 입력 전달 |
| `LockedCellHoverSystem` | `CellUnlockSystem` | `OpenPopup` / `Cost`·`CanAfford`(읽기) | 호버 중인 잠긴 칸 클릭 → 해금 팝업 요청, 호버 색·툴팁에 비용·가능 여부 표시 (F23). 참조는 `[SerializeField]` |
| `CellUnlockPopupUI` | `CellUnlockSystem` | `ConfirmUnlock / ClosePopup` | 예·아니요·X·바깥 클릭 입력 전달 (F23) |
| `CellUnlockSystem` | `FragmentSystem` / `InventorySystem` / `HighlightSystem` | `TrySpend` / `UnlockCell` / `Suppress` | 조각 차감 → 칸 열기 요청, 팝업 열림 동안 호버 억제 (F23) |
| `DragDropSystem`·`WindowSystem` | `CellUnlockSystem` | `IsPopupOpen` 조회 / `ClosePopup` | 팝업 열림 중 드래그 입력 차단, ESC·창 닫힘 때 팝업 닫기 (F23) |
| `DragDropSystem`·`HighlightSystem`·`LockedCellHoverSystem` | `SettingsWindowUI` | `IsOpen` 조회 | 설정 창이 열려 있는 동안 격자 입력(드래그·호버·잠긴 칸 해금) 차단 (2026-12-13) |
| `StageHudUI` | `StageSystem` | `ToggleStageLock` | "고정" 토글 입력 전달 (F19) |
| `SettingsWindowUI` | `TopmostSystem` | `ToggleTopmost` | "항상 위" 토글 입력 전달 (F20, 2026-12-06 HUD에서 설정 창으로 옮김) |
| `StageHudUI` | `SettingsWindowUI` | `Toggle` | [설정] 버튼으로 설정 창 열고 닫기 |
| `SettingsWindowUI` | `SfxSystem` | `SetVolume / ToggleBackground` | "사운드" 슬라이더·"백그라운드" 토글 입력 전달 (F22) |
| `SettingsWindowUI` | `ResolutionSystem` | `SetHalf` | 해상도 선택(1280×720 / 960×540) 입력 전달 |
| `ResolutionSystem` | `WindowDragSystem.Instance` | `KeepOnScreen` | 창 크기 변경 뒤 바닥이 화면 아래로 벗어나지 않게 위치 보정 |
| `ResolutionSystem` | `TopmostSystem.Instance` | `IsTopmost` (읽기) | 창 크기 변경 뒤 항상 위가 켜져 있으면 다시 적용 |
| `ResolutionSystem`·`TopmostSystem` | `WindowShapeSystem.Instance` | `Reapply` | 창 스타일·크기를 바꾼 뒤 창 영역 자르기를 다시 적용 |
| `HudRevealSystem` | `WindowSystem` | `IsInventoryOpen` 조회 | 인벤토리가 열려 있으면 HUD 항상 표시 (F21). 참조는 `[SerializeField]` |
| `InventorySystem`, `DragDropSystem` | Logic (`LayoutCalculator` 등) | 계산 함수 호출 | Logic은 아래 계층 |
| `SquadSystem`, `BattleSystem` | `UnitCreator` | `GetUnit / ReleaseUnit / GetEnemy / ReleaseEnemy` | View 생성·반납 요청(반환값으로 View를 받음). 참조는 `[SerializeField]` |
| `BattleSystem` | `ProjectileSystem` | `Launch(from, to, onArrived, prefab) / Clear()` | 투사체 공격의 발사 요청. 닿으면 콜백에서 피해를 적용한다. 웨이브가 끝나면 날아가던 투사체 정리. 참조는 `[SerializeField]` |
| `ProjectileSystem` | `ProjectileCreator` | `GetProjectile / ReleaseProjectile` | 투사체 View 생성·반납 요청 |
| `BattleSystem` | `DamageTextCreator` | `Show(EnemyView.DamageTextPosition, 피해, 색)` | 피해 숫자 표시 요청 |
| `LootSystem` | `DropCreator` | `GetDrop / ReleaseDrop` | 위와 같음 |
| `ToastUI` | `ToastCreator` | `GetToast(부모) / ReleaseToast` | 토스트 꺼내기·수명이 끝난 토스트 반납(최대 개수 초과 시 가장 오래된 것부터). 참조는 `[SerializeField]` |
| 모든 System·UI | `DataSystem.Instance` | `Balance / BingoRule / RarityTable / EnhanceRule / StartingLayout` 읽기 전용 조회 | 공용 SO는 `DataSystem`에만 할당한다. 시스템마다 다른 SO(`StageSystem`의 스테이지 목록, 치트용 `GenerationSO`)는 각 System의 `[SerializeField]` |
| System | `~UI` / `~View` | `Show / Refresh / Highlight` | 표시 갱신 요청 |

### 4-2. 이벤트 (아래 → 위 알림)
| 발행자 | 이벤트 | 구독자 → 반응 |
|---|---|---|
| `InventorySystem` | `OnLayoutChanged(LayoutSnapshot)` | `SquadSystem` → 유닛 스폰·제거·스탯 갱신 / `SquadPanelUI` → 인원·빙고 표시 / `HighlightSystem` → 새 빙고 줄 판정 / `GridHighlightUI` → 강조 칸 위치 갱신 / `PopupSystem` → 열린 팝업 갱신 / `DragDropSystem` → 드래그 중이면 잡은 셀·회전을 유지한 채 새 격자로 미리보기 재발행(`DragSession.Rebase`) |
| `InventorySystem` | `OnItemAcquired(AcquireResult) / OnTrayChanged(슬롯 목록)` (F10a·F10b 구현. 창고가 가득 차 들어오지 못한 신규 아이템은 `OnItemAcquired`의 `DISCARDED`) | `ToastSystem`(획득 결과) / `TrayPanelUI`, `BattleWindowUI` 대기 배지(대기 슬롯) |
| `BattleSystem` | `OnWaveCleared(WaveResult)`, `OnWaveFailed(WaveResult)` (실패 시점의 피해·경과·유닛 수를 담음) | `StageSystem` → 보상 지급·드랍 요청 후 `COLLECT` / 판 실패 → 같은 스테이지 즉시 재시작 (F16). `StatsSystem` → 클리어·실패 모두 기록 (F13) |
| `BattleSystem` | `OnEnemyKilled(enemy)` | 현재 구독자 없음(드랍 위치는 `LastKillPosition` 읽기 프로퍼티) |
| `LootSystem` | `OnCollectFinished` | `StageSystem` → `COLLECT`에서 `NEXT`(웨이브 대기)로 전이 |
| `LootSystem` | `OnCollectStarted(IReadOnlyList<CollectFlight>)` | `CollectFlightUI` → 드랍 위치에서 도착지까지 등급 색 점을 날림(구현됨: 프리팹·씬 연결은 사용자, Play 확인 전) |
| `StageSystem` | `OnBossWarning` | `BossWarningUI` → 경고 연출 시작(F24, 시간은 `BossWarningLead`) |
| `StageSystem` | `OnProgressChanged` | `StageHudUI` → 스테이지·웨이브·버튼·고정 상태 갱신 (남은 시간은 `RemainingTime`을 `Update`에서 읽음) |
| `GoldSystem` | `OnGoldChanged(int)` | `GoldUI` → 골드 표시 / `EnhanceSystem` → 비용 색·버튼 갱신 |
| `FragmentSystem` | `OnFragmentsChanged(int)` | `FragmentUI` → 조각 표시 / `CellUnlockPopupUI` → 열린 동안 보유 숫자·예 버튼 갱신 |
| `CellUnlockSystem` | `OnPopupChanged(bool, Vector2Int)`, `OnCellUnlocked(Vector2Int)` (F23) | `CellUnlockPopupUI` → 팝업 표시·숨김(페이드아웃). `OnCellUnlocked`는 현재 구독자 없음(연출은 `GridUI`가 `OnLayoutChanged`로 잠김→열림을 감지해 재생) |
| `BattleSystem` | `OnUnitDamaged(damage)` | 피해 숫자 View(구현은 `BattleSystem`이 `EnemyView.ShowDamage`를 직접 호출). 통계 오버레이는 이 이벤트 대신 `WaveElapsed`·`WaveDamage` 읽기 프로퍼티를 `Update`에서 읽는다 |
| `BattleSystem` | `OnWaveStarted(int)`, `OnWaveCleared(WaveResult)`, `OnWaveFailed(WaveResult)` | `StatsSystem` → 기록 추가(클리어·실패)·배치 변경 플래그 초기화 (F13). 기록에 붙일 스테이지-웨이브 번호는 `StatsSystem`이 `StageSystem.CurrentStage.Number`·`WaveNumber`를 읽어(읽기 전용 참조) 웨이브 시작 때 저장한다 |
| `StatsSystem` | `OnRecordsChanged`, `OnVisibilityChanged(bool)` (F13) | `StatsOverlayUI` → 본문 갱신 / 표시·숨김 |
| `InventorySystem` | `OnLayoutChanged` | `StatsSystem` → 배치 변경 플래그 (F13) |
| `HudRevealSystem` | `OnRevealChanged(bool)`, `OnInventoryModeChanged(bool)` (F21) | `SlideHideUI` → HUD 슬라이드·위쪽/닫힘 자리 이동 |
| `WindowSystem` | `OnInventoryWindowToggled(bool)` | `HighlightSystem` → 호버 해제 / `PopupSystem` → 호버 팝업 닫기 / `DragDropSystem` → 드래그 취소 / `EnhanceSystem` → 강화 창 닫기 / `ItemMenuSystem` → 메뉴 닫기 / `ToastSystem` → 토스트 시작 위치(열림·닫힘) |
| `EnhanceSystem` | `OnStateChanged`, `OnEnhanced(item, success)`, `OnSold(item, price)` (F17) | `EnhanceWindowUI` → 다시 그리기 / `WindowSystem` → 부대 패널 표시 갱신 / `ToastSystem` → 강화 결과·판매 토스트 |
| `DragDropSystem` | `OnDragStateChanged`, `OnPreviewChanged`, `OnDropTargetChanged(DropTarget, valid)` | `PopupSystem` → 팝업 숨김 / `HighlightSystem`, `SquadPanelUI` → 미리보기 강조·변화량 / `TrayPanelUI` → 놓을 창고 칸 강조, 집은 슬롯 어둡게(F10b) |
| `HighlightSystem` | `OnHoverTargetChanged(HoverTarget)` (F12 구현. 초안의 `instanceId`를 팝업 위치·종류까지 전하려고 `HoverTarget`으로 확장) | `GridHighlightUI`, `SquadSystem`(→ `UnitView`), `SquadPanelUI` → 동시 강조 / `PopupSystem` → 지연 후 팝업 |
| `HighlightSystem` | `OnBingoCompleted(IReadOnlyList<BingoLine>)` (새로 완성된 줄만, F12) | `GridHighlightUI` → 줄 칸 0.8초 빛남 / `BingoEffectUI` → 줄 칸 반짝임(F24) |
| `DragDropSystem` | `OnPickedUp(ItemInstance)`, `OnRotated`, `OnDropped(ItemInstance, DropOutcomeType)` (F22) | `SfxSystem` → 집기·회전·놓기 결과별 효과음 |
| `StageSystem` | `OnStageCleared`(마지막 웨이브 클리어 즉시), `OnStageFailed`(판 실패 대기 시작) (F24) | `VfxSystem` → 클리어·실패 이펙트 |
| `SquadSystem` | `OnUnitSpawned(UnitView)`(새로 생긴 유닛만, 초기화·배치 뒤) (F24) | `VfxSystem` → 소환 이펙트 |
| `BattleSystem` | `OnEnemyKilled(EnemyView)` | `VfxSystem` → 처치 이펙트 (F24) |
| `BattleSystem` | `OnEnemyHit(EnemyView, bool isCrit)`(적이 맞을 때마다, 처치 타격 포함) | `VfxSystem` → 피격·치명타 이펙트 |
| `SfxSystem` | `OnVolumeChanged(float)`, `OnBackgroundChanged(bool)` (F22) | `SettingsWindowUI` → 슬라이더 값·백그라운드 라벨 색 동기화 |
| `WindowSystem`·`EnhanceSystem`·`HighlightSystem` | `OnInventoryWindowToggled` / `OnEnhanced`·`OnSold` / `OnBingoCompleted` | `SfxSystem` → 창 토글·강화(성공/실패음)·판매·빙고(직접 놓을 때만, 줄 수 피치) 효과음 (F22) |

### 4-3. 금지·주의
- 아래 계층 → 위 계층 직접 호출 금지 (예: `InventorySystem` → `SquadSystem.Instance.Refresh()`). 이벤트 구독으로 대체한다.
- 웨이브 클리어 보상(골드·경험치·드랍)은 **`StageSystem` 한 곳이 순서대로 요청**한다. `LootSystem`·`GrowthSystem`이 `OnWaveCleared`를 따로 구독하지 않는다(구독자 순서 의존 방지).
- `~UI`가 `GridModel`을 직접 수정하지 않는다. 입력은 System에 요청으로만 전달한다.
- 이벤트 선언은 `public event Action<...> OnXxx;`, 외부에서 `Invoke` 금지. 이벤트 종류마다 발행자는 한 곳.
- 구독자끼리 실행 순서에 의존하지 않는다. 순서가 중요하면 한 System이 순서대로 호출한다.
- `Awake`에서 다른 System의 `.Instance`를 쓰지 않는다(`Start`/`OnEnable` 이후).
- `DataSystem`은 `[DefaultExecutionOrder(-200)]`로 다른 System보다 먼저 Instance가 준비된다. 씬에 반드시 하나 있어야 한다.
- 드래그 중에는 `OnLayoutChanged`를 매 프레임 발행하지 않는다. 미리보기는 `DragDropSystem`이 복제 격자로 계산하고, 실제 이벤트는 드롭 확정 때만 발행한다.

## 5. 전체 흐름

1. **배치 루프(플레이어)**: 집기 → 복제 격자로 `CanPlace`(초록/빨강) → 놓기 판정(배치/교체/창고/원위치) → `InventorySystem` 반영 → `SynergyResolver` → `OnLayoutChanged` → 유닛·패널·강조 갱신
2. **전투 루프(자동)**: `StageSystem`이 현재 웨이브 요청 → 허수아비 스폰 → 가장 가까운 적 타깃팅·이동·공격(`DamageCalculator`) → 전멸(`OnWaveCleared`) 또는 30초 초과(`OnWaveFailed` → 판 실패, 재시도·이전 스테이지)
3. **보상·회수 루프**: 골드·경험치 지급 → 드랍 1회 굴림(미드랍 시 확률 상승) → 회수 연출 → 획득 큐(등급순) → `AutoPlacer` → 실패 시 창고(유물은 항상 창고, 가득 차면 사라짐+토스트) → 1초 후 다음 웨이브, 3웨이브를 마치면 판 클리어 후 다음 스테이지로 자동 진행(마지막 스테이지는 반복)
4. **창 열림 중 진행**: 인벤토리 창을 열어도 일시정지하지 않는다(전투·회수·성장 계속). 드래그 중 격자가 바뀌면 미리보기를 새 격자로 갱신한다. UI 애니메이션은 unscaled time.
5. **검증 지표**: 웨이브 총 피해량·처치 시간 오버레이로 배치 변경 전후를 비교한다.

## 6. 결정 필요·기획서 보완점

| # | 항목 | 상태 |
|---|---|---|
| 1 | 무기별 인원 상한(창 3·검 4·활 4·갈고리 4·쌍도끼 2, `WeaponItemSO.MaxUnits`), 1인당 스탯 분배 없음 (기획서 11.2) | (확정, F03) |
| 2 | `SynergyResult`에 `damageMultiplier` 필드 필요 (7.1 인원 계산과 8.4 배율→방어력 순서 연결) | (반영됨, F03: `WeaponSynergy.DamageMultiplier`) |
| 3 | 교체 판정을 `CanPlace`와 분리한 `CanReplace`로 함수화 (대기 슬롯 가득 찬 경우의 불가 판단은 `InventorySystem` 몫) | (반영됨, F01) |
| 4 | `GridModel` 복제(스냅샷) 기능 — 기획서에 명시 없음 | (반영됨, F01) |
| 5 | 기획서 4장 도입 문단이 중복되어 있음 | 기획서 정리 대상 |
| 6 | 그 외 기획서 11.2 미결 사항(유닛 비율 2:1, 표식 중복 합산, 교체 드롭 허용, 빙고 "전투 시간") | (결정 필요) — 일시정지는 제거로 결정 |

## 7. 구현 순서

기능(F) 단위로 하나씩 계획 → 개발한다. (`InventorySystem`은 F05에서 읽기 전용(격자 소유·시작 배치·`OnLayoutChanged` 발행)으로 먼저 도입했고, F06에서 `TryMove`(이동)를 추가했다. 교체·획득은 F10. `BattleSystem`은 F07에서 웨이브 시작 시 `InventorySystem` 스냅샷으로 유닛을 만드는 임시 연결로 도입했고, F08에서 `SquadSystem`(`OnLayoutChanged` 구독, 웨이브 도중에도 즉시 반영)으로 대체했다. 유닛 목록은 `SquadSystem`이 소유하고 `BattleSystem`은 읽기만 한다. 이벤트는 `OnWaveCleared(WaveResult)`·`OnEnemyKilled(EnemyView)`·`OnUnitDamaged(float)`로 확정했다. F09에서 `WindowSystem`(창 열림·패널 상태·일시정지(이후 제거)·`I`/`Esc`)과 `EventSystem`(uGUI `Button`용, `InputSystemUIInputModule`)을 추가했다. `WindowSystem`은 `DragDropSystem`(`SetInputEnabled`·`Cancel`)과 UI(`SetVisible`)를 직접 호출하고 `OnInventoryWindowToggled(bool)`를 발행한다. `DragDropSystem`은 입력을 직접 폴링하므로(드래그 자체에는 EventSystem이 필요 없고) 통신은 `OnDragStateChanged`/`OnPreviewChanged` 이벤트로 `PlacementPreviewUI`에 알린다.) 기능 목록, 선행 관계, 권장 순서, 진행 절차는 [task-list.md](task-list.md) 참고.
