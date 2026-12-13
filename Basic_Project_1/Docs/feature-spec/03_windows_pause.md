# 03. 창 계층 (F09)

> 기획서 1.1, 4.3, 4.5, 11.1 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — [대기] 버튼·대기 패널(표시만)은 F10a에서 추가([04_acquire_tray.md](04_acquire_tray.md)). 처음에는 창이 열리면 일시정지했으나 이후 결정으로 **일시정지를 제거**했다(파일명은 링크 보존을 위해 유지).

## 범위
기본 **전투 창** 위에 **인벤토리 창**(1차)을 열고, 인벤토리 창 왼쪽에 **부대 패널**(2차)을 연다. 인벤토리 창을 열어도 전투는 멈추지 않고 계속 진행된다(`Time.timeScale`을 건드리지 않음). 창이 열린 채 바꾼 배치는 유닛 수·부대 패널에 즉시 반영된다.

## 규칙
- **창 계층**: 전투 창(항상 열림, 2026-12-06 변경: 인벤토리 버튼·창고 배지는 스테이지 HUD 바로 옮겼다) → 인벤토리 창(`I` 키 또는 HUD 바의 인벤토리 버튼) → 부속 패널(인벤토리 창의 [부대]·[대기] 버튼). 부속 패널은 인벤토리 창이 열려 있을 때만 열 수 있다.
- **패널 상태 복원**: `WindowSystem`이 `SquadOpen`·`TrayOpen`을 따로 저장한다. 창을 닫을 때 값은 그대로 두고 패널만 숨기며, 다시 열 때 그 값대로 복원한다. 패널 버튼으로 닫을 때만 false가 된다. 첫 실행 기본값은 둘 다 열림.
- **닫기 입력**: `I` = 토글(드래그 중이면 드래그 취소 후 닫기, 기획서 11.1). `Esc` = 드래그 중이면 **드래그만 취소하고 창 유지**, 드래그가 없으면 창 닫기, 창이 닫혀 있으면 무시.
- **일시정지 없음**: 창을 열고 닫아도 시간은 그대로 흐른다. 창이 열린 동안에도 웨이브 종료 회수(`Acquire`)·경험치 지급이 일어날 수 있으며, **드래그 중 격자가 바뀌면** `DragDropSystem`이 `OnLayoutChanged`를 받아 잡은 셀·회전을 유지한 채 새 격자로 미리보기를 다시 낸다(`DragSession.Rebase`, 드래그는 유지). 잡은 아이템이 사라지면 드래그를 취소한다. 발광·UI 연출은 unscaled time을 그대로 쓴다.
- **드래그 입력**: 창이 열려 있을 때만 `DragDropSystem`이 마우스·키보드를 읽는다(`SetInputEnabled`). 창이 닫히면 진행 중인 드래그는 취소된다. 공개 메서드(`BeginDrag` 등)는 입력 사용 여부와 무관하다.
- **부대 패널 내용**: 무기(직업)별 줄(직업 색 칸 + `직업명 ×인원`), `지원: 지원 아이템 이름들`(없으면 `없음`), `빙고 n줄`. 드래그 중에는 변화가 있는 줄에 `→ ×N (±d)`를 증가 초록·감소 빨강으로 표시한다(불가 위치·드래그 종료 시 없음). 인원 0 무기도 `×0`으로 표시한다.
- 인벤토리 버튼 "인벤토리"와 창고 배지(F10a)는 (2026-12-06) 전투 창(화면 오른쪽 위)에서 스테이지 HUD 바(`StageHudUI`)로 옮겼다. `BattleWindowUI` 컴포넌트는 이제 `StageHudUI` 프리팹 루트에 있으며, 씬의 옛 `BattleWindow` 인스턴스는 사용자가 지운다.

## HUD 자동 숨김 (F21, 2026-12-06)
- (2026-12-06) 인벤토리 창이 **열려 있으면** HUD 바는 화면 위쪽에 있고 **항상 보인다**. **닫혀 있으면** 바가 `StageHud/ClosedSlot`(전투 영역 바로 위, 1080 기준 아래에서 약 290px 기본값. 사용자가 프리팹에서 ClosedSlot을 옮겨 조정)으로 이동하고, OS 커서가 **게임 창 안**이면서 그 영역(+20px 여유) 안에 있을 때만 보인다.
- 영역은 `HudRevealSystem.closedRevealArea`(ClosedSlot의 `RectTransform`), 여유는 `revealMargin` 20px(1080 높이 기준, 실제 화면 높이에 비례 환산). 보일 이유가 사라진 뒤 숨기기까지 지연 0.3초(`hideDelay`). 슬라이드 0.2초, 숨김 오프셋은 `SlideHideUI.hiddenOffsetY`. 숨은 동안 `CanvasGroup`의 알파·레이캐스트를 끈다.
- 숨은 동안에도 `I` 키로 인벤토리를 열 수 있다(열면 HUD가 나타난다).
- Windows 빌드는 `NativeWindow.TryGetCursorPosition`으로 OS 커서를 읽어 창에 포커스가 없어도 동작하고, 커서가 창을 벗어나면 숨긴다. 에디터·다른 플랫폼은 Input System 마우스를 쓴다.
- 토스트와 통계 오버레이는 숨기지 않는다.

## 창 영역 자르기 (2026-12-09)
- 문제: 창은 항상 전체 크기라 인벤토리가 닫혀도 투명한 빈 곳이 OS 창으로 남아 뒤의 파일·앱 클릭을 막았다.
- 규칙: 인벤토리 **열림 = 창 전체**, **닫힘 = 보이는 UI 사각형의 합**만 창 영역으로 남긴다(`SetWindowRgn`). 창 크기·렌더 해상도·카메라·캔버스 스케일은 바꾸지 않는다. 영역 밖은 그려지지도 클릭을 받지도 않는다.
- 남기는 영역: 전투 영역(씬에 직접 둔 월드 공간 RectTransform `battleClipArea`가 있으면 그 범위 그대로, 없으면 전투 바닥 + 여유 `groundMargin`), HUD `ClosedSlot`(+`uiMargin`, HUD 자동 숨김의 revealMargin보다 크게), 통계 오버레이, 토스트(켜진 자식 각각), 켜진 설정 창·확인 팝업·아이템 팝업. 켜진(`activeInHierarchy`) 것만 포함하고, 매 프레임 사각형을 구해 **바뀔 때만** 다시 적용한다. 남길 게 하나도 없으면 창 전체를 쓴다.
- 해상도 전환·창 스타일 재적용 뒤에는 `Reapply()`로 다시 적용한다. 계산은 `Logic/WindowRegionRule`, 흐름은 `WindowShapeSystem`, Win32는 `NativeWindow`(Windows 빌드 전용, 에디터 no-op).
- (결정 필요) 영역은 직사각형 합이라 바닥이 비사각형이면 모서리 바깥이 클릭을 가로챈다. DWM 투명 + flip model 끔 조합에서의 그리기 문제 여부는 빌드에서 확인 필요(문제 시 대안: 픽셀 단위 클릭 통과).
- 계산은 `Logic/HudRevealRule.IsInArea`(영역 판정)·`HudRevealState`(지연 타이머), 흐름은 `HudRevealSystem`(이벤트 `OnRevealChanged(bool)`·`OnInventoryModeChanged(bool)`, 모드 이벤트가 먼저)이 맡는다.

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `WindowSystem` | `Systems/` | 열림 상태·패널 상태 저장·`I`/`Esc` 처리. 이벤트 `OnInventoryWindowToggled(bool)` |
| `DragDropSystem.SetInputEnabled`, `InputEnabled` | `Systems/` | 창 열림에 맞춘 입력 게이팅. `Esc` 처리는 `WindowSystem`으로 이전 |
| `BattleWindowUI` | `UI/` | 인벤토리 버튼, 대기 배지(F10a). 2026-12-06부터 `StageHudUI` 프리팹 루트에 붙는다 |
| `InventoryWindowUI` | `UI/` | 인벤토리 창 루트(`SetVisible`), [부대]·[대기] 버튼 |
| `TrayPanelUI` | `UI/` | 대기 패널(F10a). 자세한 내용은 [04_acquire_tray.md](04_acquire_tray.md) |
| `SquadPanelUI` | `UI/` | 부대 패널. `InventorySystem.OnLayoutChanged`·`DragDropSystem.OnPreviewChanged` 구독 |

- 통신: 버튼(`Button.onClick`)은 `WindowSystem`의 공개 메서드를 호출하고(UI→System), `WindowSystem`은 `DragDropSystem`(`SetInputEnabled`·`Cancel`·`IsDragging`)과 UI(`SetVisible`)를 직접 호출하며(System→아래), 이벤트는 `WindowSystem`이 단일 발행자다. UI의 `OnEnable`/`OnDisable`에서 리스너·이벤트를 대칭 등록·해제한다.
- 인원 변화량은 F06의 정보 문구에서 부대 패널로 옮겼다(`PlacementPreviewUI`의 정보 문구는 무기 요약·공격 방식·불가 사유만 유지).

## 씬
`EventSystem`(`InputSystemUIInputModule`, 이번에 처음 추가) / `Canvas` › `BattleWindow`(`BattleWindowUI`, 화면 오른쪽 위: 인벤토리 `Button`(처음엔 하단 막대였으나 유닛을 가려 옮김). `PausedText`는 일시정지 제거와 함께 삭제), `InventoryWindow`(`InventoryWindowUI`, 자식: `GridPanel`·`PreviewInfoText`·`SquadButton`, 시작 시 비활성), `SquadPanel`(`SquadPanelUI`, 인벤토리 창 왼쪽, 시작 시 비활성 — 2026-12-13 아트 교체: 배경은 두루마리 `ui_script`(9-slice 테두리 L60·B70·R60·T110), 크기 510×550, 위치 y 190(줄 너비 400을 종이 안에 담으려고 440×500에서 키우되, 높이는 위 `TopBar`(y 472~)와 아래 통계 패널(y −92~) 사이에 맞춤), 테두리는 `Pixels Per Unit Multiplier` 1.5로 0.67배로 얇게 그림, `padding 58`·`titleHeight 66`(제목은 찢어진 윗단 아래 (58, −74), 무기 줄 5개까지 종이 안에 들어감). 안쪽 얼룩은 그림에서 종이색으로 칠해 지웠다, 종이 위에서 읽히게 글자를 거의 검은 갈색 + 나눔명조 Bold로(줄 28, 본문 24, 제목 32)) / `--- SYSTEMS ---` › `WindowSystem`(세 참조 연결).

## 검증 결과 (F09)
- EditMode 테스트 36개 추가·갱신(`WindowSystem` 17, `SquadPanelUI` 12, 창 UI 6, 드래그 입력 게이팅 2, 미리보기 정보 문구 변경 반영), 전체 236개 통과.
- Play 모드: 창 열기 → `timeScale 0`·인벤토리 창·부대 패널(검사 ×1 / 궁수 ×0 / 검사 ×1, 지원: 기수, 빙고 0줄)·"일시정지됨" 표시. 창이 열린 채 유물을 옮기자 유닛이 2 → 3명으로 늘고(궁수 생성) 패널이 `궁수 ×1`로 갱신, 시간은 멈춘 채. 드래그 중에는 패널에 `궁수 ×1 → ×0 (-1)`이 빨강으로 표시. `Esc`(드래그 중)=드래그만 취소, `Esc`=창 닫기·`timeScale 1` 복원, 패널을 닫은 상태가 다시 열 때 유지됨.
- (이후 변경) 위 Play 기록의 `timeScale 0`·"일시정지됨"은 일시정지 제거로 더 이상 해당하지 않는다.
- 실제 키 입력(`I`/`Esc`)·버튼 클릭은 자동 입력 주입이 불가해 코드 호출로 대체했다. 사용자가 직접 확인하는 것을 권장한다.

## 게임 창 항상 위 (F20) (2026-12-06)
- `TopmostSystem`(`OnTopmostChanged`, `IsTopmost`)이 `NativeWindow.SetTopmost`(Win32 `SetWindowPos`, `HWND_TOPMOST`/`HWND_NOTOPMOST`)로 게임 창을 항상 위로 올리고 내린다. **Windows 빌드에서만 동작**하고 에디터·다른 플랫폼은 아무 일도 하지 않는다.
- 기본값은 켜짐(`topmostOnStart`, 인스펙터). 설정 창의 "항상 위" 토글(`SettingsWindowUI` → `TopmostSystem.ToggleTopmost`, 2026-12-06 HUD에서 옮김)로 끄고 켠다. 저장하지 않는다.
- Player Settings(사용자가 에디터에서 적용): Windowed, 1280×720, Resizable off, Allow Fullscreen Switch off, Run In Background on.
- **테두리 없는 창**(2026-12-06, 사용자 확정): 시작 시 `TopmostSystem`(`borderlessOnStart`, 기본 켜짐)이 `NativeWindow.SetBorderless`(Win32 `SetWindowLong`으로 제목 표시줄·테두리 제거, 게임 화면 위치·크기 유지)를 부른다. Windows 빌드에서만 동작한다. 닫기 버튼이 없어 닫기는 Alt+F4다.
- **바닥 잡고 창 옮기기**(2026-12-06, 사용자 확정): `WindowDragSystem`(`--- INTERACTIONS ---`)이 전투 바닥(`BattleGround/Fill`) 영역을 왼쪽 버튼으로 누른 채 끌면 창을 커서를 따라 옮긴다(`NativeWindow.TryGetCursorScreenPosition`·`TryGetWindowPosition`·`MoveWindow`). UI 위이거나 아이템 드래그 중이면 시작하지 않는다. 바닥은 작업 표시줄 위에 겹쳐 올라갈 수 있고(태스크바 위에서 싸우는 형태, 사용자 확정), 바닥 아래 변이 그 모니터 화면 아래 변까지만 내려간다. 위·좌우는 제한하지 않는다. 버튼 놓기는 OS 버튼 상태(`NativeWindow.IsLeftButtonHeld`)로 판정해 창 밖에서 놓아도 끌기가 끝난다. Windows 빌드에서만 동작한다.
- **설정 창**(2026-12-06, 사용자 확정): HUD의 [설정] 버튼(옛 [항상 위] 자리)이 `SettingsWindowUI`(Canvas, 시작 시 비활성)를 열고 닫는다. 화면을 가리는 막 없이 패널만 뜬다. (2026-12-13) 열려 있는 동안 격자 입력(아이템 드래그·호버 팝업·잠긴 칸 호버/해금)은 막힌다. 행: "해상도 : [1280*720] [960*540]" 선택(고른 쪽 라벨이 켜짐 색) / "창 : [항상 위]" 토글 / "사운드 [슬라이더]"(0~1, `SfxSystem.SetVolume`) / "백그라운드 [토글]"(켜짐/꺼짐 라벨 색, `SfxSystem.ToggleBackground`, 2026-12-06 F22) / [닫기]. 해상도 선택은 `ResolutionSystem`(`Core`)이 창 크기를 바꾼다(`NativeWindow.ResizeWindow`, 테두리 없음·투명 유지). 2026-12-06: 작은 해상도는 640*360에서 글자가 읽히지 않아 960*540(배율 0.75)으로 변경. 렌더 버퍼가 옛 크기로 남아 화면이 뭉개지지 않게 `Screen.SetResolution`도 함께 부르고, 2프레임 뒤 테두리 없음·투명·창 크기·항상 위(켜져 있을 때)를 다시 적용한다(SetResolution이 항상 위를 풀어 작업표시줄 뒤로 들어가던 문제). 커진 창의 바닥이 화면 아래로 벗어나면 위로 올린다. 저장하지 않지만 Unity가 지난 창 크기를 되살리므로 시작 시 현재 창 가로로 절반 여부를 판정한다. [고정]은 HUD에 남는다. Windows 빌드에서만 동작한다.
- **투명 창 배경**(2026-12-06, 사용자 확정): `TopmostSystem`(`transparentOnStart`, 기본 켜짐)이 `NativeWindow.SetTransparent`(DWM `DwmExtendFrameIntoClientArea`)를 불러, 카메라 배경(알파 0) 부분은 뒤가 비쳐 보이고 바닥·유닛·적·UI만 보인다. 클릭은 통과하지 않는다(사용자 결정: 보이기만 투명). 필요 설정: Main Camera 배경 `(0,0,0,0)`(DWM은 premultiplied 합성이라 RGB가 0이 아니면 뿌옇게 더해진다), Windows 그래픽 API D3D11 고정·DXGI flip model 끔, `PC_RPAsset` HDR 64비트·Post-process alpha output 켬. Windows 빌드에서만 동작한다. **Windows 11의 "창 모드 게임 최적화"가 켜져 있으면 투명이 무시되고 배경이 검게 나온다**(2026-12-06 확인). 그래서 시작 시 `TopmostSystem`이 `WindowedOptimizationGuard.IsOptOutNeeded`로 이 exe 경로의 `HKCU\Software\Microsoft\DirectX\UserGpuPreferences` 값에 `SwapEffectUpgradeEnable=0;`이 있는지 보고, 없으면 카메라 배경을 불투명(`fallbackBackground`)으로 바꾼 뒤 `ConfirmPopupUI`로 **허용을 묻는다**(사용자 확정: 강제로 바꾸지 않는다). 확인하면 `ApplyAndRestart`가 값을 써 넣고(다른 항목은 유지) 게임을 다시 실행하고, 취소하면 이번 실행은 불투명으로 진행하며 다음 실행에서 다시 묻는다(거절은 저장하지 않음, 사용자 결정).

## 미결·후속
- F10a에서 [대기] 버튼·대기 패널·대기 배지를 추가했다. 교체 드롭은 F10b. 2026-12-05부터 화면 이름은 [창고]·창고 패널·창고 배지이고 휴지통은 없다.
- (F12에서 완료) 격자↔유닛↔패널 3자 강조(`SourceWeaponId`)와 팝업. 호버는 EventSystem 이벤트가 아니라 `Mouse.current` 폴링으로 판정한다([10_popup_highlight.md](10_popup_highlight.md)).
