# 03. 창 계층 (F09)

> 기획서 1.1, 4.3, 4.5, 11.1 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — [대기] 버튼·대기 패널(표시만)은 F10a에서 추가([04_acquire_tray.md](04_acquire_tray.md)). 처음에는 창이 열리면 일시정지했으나 이후 결정으로 **일시정지를 제거**했다(파일명은 링크 보존을 위해 유지).

## 범위
기본 **전투 창** 위에 **인벤토리 창**(1차)을 열고, 인벤토리 창 왼쪽에 **부대 패널**(2차)을 연다. 인벤토리 창을 열어도 전투는 멈추지 않고 계속 진행된다(`Time.timeScale`을 건드리지 않음). 창이 열린 채 바꾼 배치는 유닛 수·부대 패널에 즉시 반영된다.

## 규칙
- **창 계층**: 전투 창(항상 열림) → 인벤토리 창(`I` 키 또는 전투 창의 인벤토리 버튼) → 부속 패널(인벤토리 창의 [부대]·[대기] 버튼). 부속 패널은 인벤토리 창이 열려 있을 때만 열 수 있다.
- **패널 상태 복원**: `WindowSystem`이 `SquadOpen`·`TrayOpen`을 따로 저장한다. 창을 닫을 때 값은 그대로 두고 패널만 숨기며, 다시 열 때 그 값대로 복원한다. 패널 버튼으로 닫을 때만 false가 된다. 첫 실행 기본값은 둘 다 열림.
- **닫기 입력**: `I` = 토글(드래그 중이면 드래그 취소 후 닫기, 기획서 11.1). `Esc` = 드래그 중이면 **드래그만 취소하고 창 유지**, 드래그가 없으면 창 닫기, 창이 닫혀 있으면 무시.
- **일시정지 없음**: 창을 열고 닫아도 시간은 그대로 흐른다. 창이 열린 동안에도 웨이브 종료 회수(`Acquire`)·경험치 지급이 일어날 수 있으며, **드래그 중 격자가 바뀌면** `DragDropSystem`이 `OnLayoutChanged`를 받아 잡은 셀·회전을 유지한 채 새 격자로 미리보기를 다시 낸다(`DragSession.Rebase`, 드래그는 유지). 잡은 아이템이 사라지면 드래그를 취소한다. 발광·UI 연출은 unscaled time을 그대로 쓴다.
- **드래그 입력**: 창이 열려 있을 때만 `DragDropSystem`이 마우스·키보드를 읽는다(`SetInputEnabled`). 창이 닫히면 진행 중인 드래그는 취소된다. 공개 메서드(`BeginDrag` 등)는 입력 사용 여부와 무관하다.
- **부대 패널 내용**: 무기(직업)별 줄(직업 색 칸 + `직업명 ×인원`), `지원: 지원 아이템 이름들`(없으면 `없음`), `빙고 n줄`. 드래그 중에는 변화가 있는 줄에 `→ ×N (±d)`를 증가 초록·감소 빨강으로 표시한다(불가 위치·드래그 종료 시 없음). 인원 0 무기도 `×0`으로 표시한다.
- 전투 창은 인벤토리 버튼, 대기 배지(F10a)를 가진다. 스테이지·남은 시간은 해당 개념이 생길 때 추가한다.

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `WindowSystem` | `Systems/` | 열림 상태·패널 상태 저장·`I`/`Esc` 처리. 이벤트 `OnInventoryWindowToggled(bool)` |
| `DragDropSystem.SetInputEnabled`, `InputEnabled` | `Systems/` | 창 열림에 맞춘 입력 게이팅. `Esc` 처리는 `WindowSystem`으로 이전 |
| `BattleWindowUI` | `UI/` | 인벤토리 버튼, 대기 배지(F10a) |
| `InventoryWindowUI` | `UI/` | 인벤토리 창 루트(`SetVisible`), [부대]·[대기] 버튼 |
| `TrayPanelUI` | `UI/` | 대기 패널(F10a). 자세한 내용은 [04_acquire_tray.md](04_acquire_tray.md) |
| `SquadPanelUI` | `UI/` | 부대 패널. `InventorySystem.OnLayoutChanged`·`DragDropSystem.OnPreviewChanged` 구독 |

- 통신: 버튼(`Button.onClick`)은 `WindowSystem`의 공개 메서드를 호출하고(UI→System), `WindowSystem`은 `DragDropSystem`(`SetInputEnabled`·`Cancel`·`IsDragging`)과 UI(`SetVisible`)를 직접 호출하며(System→아래), 이벤트는 `WindowSystem`이 단일 발행자다. UI의 `OnEnable`/`OnDisable`에서 리스너·이벤트를 대칭 등록·해제한다.
- 인원 변화량은 F06의 정보 문구에서 부대 패널로 옮겼다(`PlacementPreviewUI`의 정보 문구는 무기 요약·공격 방식·불가 사유만 유지).

## 씬
`EventSystem`(`InputSystemUIInputModule`, 이번에 처음 추가) / `Canvas` › `BattleWindow`(`BattleWindowUI`, 화면 오른쪽 위: 인벤토리 `Button`(처음엔 하단 막대였으나 유닛을 가려 옮김). `PausedText`는 일시정지 제거와 함께 삭제), `InventoryWindow`(`InventoryWindowUI`, 자식: `GridPanel`·`PreviewInfoText`·`SquadButton`, 시작 시 비활성), `SquadPanel`(`SquadPanelUI`, 인벤토리 창 왼쪽, 시작 시 비활성) / `--- SYSTEMS ---` › `WindowSystem`(세 참조 연결).

## 검증 결과 (F09)
- EditMode 테스트 36개 추가·갱신(`WindowSystem` 17, `SquadPanelUI` 12, 창 UI 6, 드래그 입력 게이팅 2, 미리보기 정보 문구 변경 반영), 전체 236개 통과.
- Play 모드: 창 열기 → `timeScale 0`·인벤토리 창·부대 패널(검사 ×1 / 궁수 ×0 / 검사 ×1, 지원: 기수, 빙고 0줄)·"일시정지됨" 표시. 창이 열린 채 유물을 옮기자 유닛이 2 → 3명으로 늘고(궁수 생성) 패널이 `궁수 ×1`로 갱신, 시간은 멈춘 채. 드래그 중에는 패널에 `궁수 ×1 → ×0 (-1)`이 빨강으로 표시. `Esc`(드래그 중)=드래그만 취소, `Esc`=창 닫기·`timeScale 1` 복원, 패널을 닫은 상태가 다시 열 때 유지됨.
- (이후 변경) 위 Play 기록의 `timeScale 0`·"일시정지됨"은 일시정지 제거로 더 이상 해당하지 않는다.
- 실제 키 입력(`I`/`Esc`)·버튼 클릭은 자동 입력 주입이 불가해 코드 호출로 대체했다. 사용자가 직접 확인하는 것을 권장한다.

## 게임 창 항상 위 (F20) (2026-12-06)
- `TopmostSystem`(`OnTopmostChanged`, `IsTopmost`)이 `NativeWindow.SetTopmost`(Win32 `SetWindowPos`, `HWND_TOPMOST`/`HWND_NOTOPMOST`)로 게임 창을 항상 위로 올리고 내린다. **Windows 빌드에서만 동작**하고 에디터·다른 플랫폼은 아무 일도 하지 않는다.
- 기본값은 켜짐(`topmostOnStart`, 인스펙터). HUD의 "항상 위" 토글(`StageHudUI` → `TopmostSystem.ToggleTopmost`)로 끄고 켠다. 저장하지 않는다.
- Player Settings(사용자가 에디터에서 적용): Windowed, 1280×720, Resizable off, Allow Fullscreen Switch off, Run In Background on.

## 미결·후속
- F10a에서 [대기] 버튼·대기 패널·대기 배지를 추가했다. 교체 드롭은 F10b. 2026-12-05부터 화면 이름은 [창고]·창고 패널·창고 배지이고 휴지통은 없다.
- (F12에서 완료) 격자↔유닛↔패널 3자 강조(`SourceWeaponId`)와 팝업. 호버는 EventSystem 이벤트가 아니라 `Mouse.current` 폴링으로 판정한다([10_popup_highlight.md](10_popup_highlight.md)).
