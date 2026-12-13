# 02. 격자 화면·드래그 (F05·F06)

> 기획서 1.1, 3장, 5장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨: F05·F06)** — 교체·창고(대기 슬롯) 드롭은 F10b에서 추가(휴지통은 2026-12-05 제거)([04_acquire_tray.md](04_acquire_tray.md)).

## F05 범위: 격자 표시
Canvas에 8×8 격자와 아이템을 그리는 읽기 전용 화면. 입력·드래그·표식 표시는 포함하지 않는다.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `InventorySystem` | `Systems/` | 격자 소유, 시작 배치 적용, 빙고→시너지 계산, `OnLayoutChanged(LayoutSnapshot)` 발행(F05는 읽기 전용, F06에서 `TryMove` 추가, F10a에서 `Acquire`·대기 슬롯 추가, 교체는 F10b) |
| `LayoutSnapshot` | `Logic/` | `Grid`(`GridModel.Clone()`), `Synergy`, `Bingo` — 구독자는 복제본만 읽는다 |
| `StartingLayoutSO`, `StartingPlacement` | `Data/` | 시작 배치 목록 |
| `GridUI` | `UI/` | 스냅샷을 받아 셀 색과 이름 라벨(아이콘이 있는 아이템은 아이콘 한 장)을 그린다. 계산 없음 |

### 표시 규칙
- 좌표 (0,0)은 왼쪽 아래, x는 오른쪽, y는 위로 증가한다. `GridUI.CellToAnchoredPosition(cell)`은 셀의 **왼쪽 아래 모서리** 위치를 돌려준다(F06 드래그에서 재사용).
- 셀 색: 빈칸(`GridUI.emptyColor` #0B0A09 (2026-12-06 다크 UI 리스킨)) / 아이템 칸(아이콘이 있으면 칸은 빈칸 색 그대로 두고 아이콘 한 장, 없으면 등급 색 `RarityTableSO.TileColor`). `TintColor`는 F15에서 제거됐다. **칸 타일(2026-12-13)**: `GridUI.cellSkin`(`GridCellSkinSO`)을 지정하면 열린 칸 아래에 아트 타일 층(`Tiles`)을 깔고 빈칸 색은 투명이 된다(열린 칸의 외곽선도 끈다). 타일은 전체 10×10 격자 기준으로 고른다 — 왼쪽 위부터 체스판 무늬(밝음/어두움), 왼쪽 열 = 왼쪽 선 타일, 윗줄 = 왼쪽 선 타일을 시계 방향 90° 돌린 것, 왼쪽 위 = 모서리 타일. 바깥 줄 타일은 그 줄의 잠긴 칸이 열렸을 때만 보인다. 비우면 예전처럼 빈칸 색으로 칠한다.
- 아이템당 라벨 1개를 점유 셀 중 가장 아래, 같다면 가장 왼쪽 셀에 붙인다. 문구는 `DisplayName`, 비어 있으면 `Id`. 폰트는 내장 `Text`(한글 표시 확인됨). 긴 이름은 최소 글자 크기까지 줄여 셀 안에 맞춘다.
- **격자용 / 한 칸용 아이콘(2026-12-06)**: 아이콘은 두 종류다. 격자용(`ItemVisuals.GetIcon(data, generation, rarity)`)은 회전 0 블록 사각 영역 비율의 그림으로 격자·드래그 미리보기가 쓰고, 한 칸용(`ItemVisuals.GetSlotIcon`)은 정사각형 한 칸 그림으로 창고·강화 칸·필드 드랍이 쓴다. 격자용 조회 순서: 세대 외형(`GenerationVariant`)의 같은 등급 `GridIcon` → 그 외형의 `Icon` → `ItemDataSO.RarityIcons`의 같은 등급 `GridIcon` → `ItemDataSO.Icon`(null은 건너뜀). 한 칸용: 세대 외형의 같은 등급 `SlotIcon` → 그 외형의 같은 등급 `GridIcon` → 그 외형의 `Icon` → 아이템의 같은 등급 `SlotIcon` → 없으면 격자용 결과(세대 외형이 있으면 다른 세대 그림보다 먼저 쓴다). 등급은 개체(`PlacedItem.Item.Rarity`, 개체가 없으면 일반)의 값이다.
- **아이콘 표시(2026-12-05)**: `ItemVisuals.GetIcon`이 스프라이트를 돌려주는 아이템(현재 유물 15종)은 칸 색과 라벨을 그리지 않고(칸은 빈칸 색) **아이콘 한 장**을 모양 위에 올린다. 배치 계산은 `GridUI.PlaceItemIcon(rect, shape, position, rotation)` 한 곳에서 한다.
  - 크기 = 회전 0 기준 모양의 가로×세로 칸 수 × (칸 크기 + 간격). 아이콘은 1칸 = 96px로 구워져 있어(`RelicTileBaker`) 아이콘 1칸이 격자 1칸에 대응하고, 모양의 빈 칸은 투명하다. 석판 가장자리는 간격의 절반(2px)만큼 칸 밖으로 나온다. 칸 크기는 10×10 격자(2026-12-12)에서도 격자 한 변이 예전 8×8(604px)과 비슷하도록 57px(간격 4 → 606px)로 줄였고, 아이콘은 이 크기에 맞춰 줄어든다.
  - 위치 = 회전한 모양이 차지하는 사각 영역의 중심. 회전 = z축 `−90° × 회전 수`(시계 방향, `ItemShape`의 회전과 같음). 룬도 석판과 함께 돈다.
  - 아이콘은 `Icons` 루트 아래에 두고 재사용하며 `raycastTarget`을 끈다. 효과가 꺼진 유물은 칸 대신 아이콘이 깜빡이고, 인원 0명인 무기는 `zeroHeadcountIconTint`로 어둡게 물들인다.
  - (2026-12-06 정리) 무기·깃발에도 등급별 아이콘(`RarityIcons`, Normal/Rare/Epic)이 들어와 격자의 등급은 **아이콘 그림으로 구분**한다. 칸 색 테두리 등 별도 표시는 두지 않는다.
- 격자 크기가 바뀐 스냅샷이 오면 셀을 다시 만든다. 다시 그릴 때 라벨이 중복되지 않는다.
- `GridUI`는 `OnEnable`에서 `OnLayoutChanged`를 구독하고 `OnDisable`에서 해제한다. 이미 `Current`가 있으면 즉시 그린다.
- `InventorySystem`은 `[DefaultExecutionOrder(-100)]`로 다른 오브젝트보다 먼저 `Awake`가 실행되고, `Initialize()`는 `Start()`에서 호출한다(구독자의 `OnEnable` 이후에 첫 이벤트 발행).

### 씬 구성
`--- SYSTEMS ---`(빈 오브젝트) › `InventorySystem` / `--- UI ---`(빈 오브젝트) › `Canvas`(Overlay, Scale With Screen Size 1920×1080, Match 0.5) › `GridPanel` › `GridUI`. 카메라·EventSystem은 건드리지 않았다(F06도 입력을 직접 읽으므로 EventSystem이 필요 없다).

### 시작 배치 (`Assets/Datas/StartingLayout.asset`)
F15에서 기획(스테이지 설계 5장 "시작 장비: 1세대 일반 검·활·창 각 1개", 1스테이지 진입 기준 부대 "무기 3 · 부대원 3 · 공격력 100")에 맞춰 **검 (0,0) / 활 (2,1) / 창 (5,1), 모두 세로·1세대·일반**으로 바꿨다. **디버그용**(2026-12-06, 사용자 요청): 유물 불씨를 (7,0) 회전 0에 추가했다. 표식이 무기에 닿지 않아 부대원 3명 기준은 그대로다. 시연·제출 전에 뺀다. 유물 양육·기수는 시작 장비에서 뺐다(부대원 3명 기준). 잠긴 칸 (7,7), (0,7)은 2026-12-05에 제거했다(기획 「인벤토리 설계」 2장). 아래는 이전 배치 기록이다.

검 (0,0) 세로 / 활 (2,1) / 유물 양육 (4,0) / 기수 (4,2) / 검 (0,5) 가로(회전 1) / 잠긴 칸 (7,7), (0,7). 검(7칸 十자)·활(7칸 C자)·기수(6칸)의 모양이 바뀌면서 원래 좌표(활 (2,0), 기수 (2,2))가 충돌해 활을 `(2,1)`, 기수를 활 `(3,2)`와 맞닿는 `(4,2)`로 옮겼다. 이 배치에서 유물 표식 `(3,1)`이 활에 닿아 활이 유닛 2명이 된다. 화면 확인용 수치이며 잠긴 칸은 빙고에 영향을 주므로 기획서 11.2 확정 후 비울 수 있다.

## F06 범위: 드래그 앤 드롭 (격자 위 아이템 이동)

### 조작
- 좌클릭 누른 채 이동 = 집기·드래그, 좌클릭 떼기 = 놓기(유효하면 이동, 아니면 원위치)
- `R` 또는 드래그 중 우클릭 = 시계 방향 90° 회전(회전 불가 유물은 무시, [05장](05_synergy.md)), `Esc` = 드래그 취소(F09부터 `Esc` 입력은 `WindowSystem`이 읽어 `Cancel()`을 요청, [03_windows_pause.md](03_windows_pause.md))
- 입력은 `Mouse.current`/`Keyboard.current`를 `DragDropSystem.Update`에서 읽으며, F09부터 **인벤토리 창이 열려 있을 때만**(`SetInputEnabled`) 읽는다. uGUI 이벤트 핸들러를 쓰지 않아 EventSystem은 필요 없다(셀 좌표는 `GridUI.ScreenPointToCell`로 계산).

### 규칙
- **집기 기준**: 클릭한 셀이 "잡은 셀". 아이템 위치 = 커서 셀 − (회전된 모양에서 잡은 셀의 로컬 좌표). 회전해도 같은 식이라 잡은 셀을 축으로 돈다(`DragSession`).
- **실제 상태는 놓을 때까지 불변**: 드래그 중에는 미리보기만 바뀌고 격자·유닛은 그대로. 원래 자리는 어둡게 표시.
- **판정**: `GridModel.Clone()`에서 드래그 아이템을 뺀 복제본에 `Check`. 모든 칸이 빈칸(또는 자기 자리)이면 초록, 격자 밖·아이템 겹침은 빨강.
- **교체(F10b에서 활성화)**: F06 시점에는 아이템 1개와 겹치는 위치(`REPLACE`)를 불가로 처리했다. F10b부터는 대기 슬롯에 자리가 있으면 교체하고 밀려난 아이템은 대기 슬롯으로 간다(가득 차면 불가, "대기 슬롯이 가득 참"). 규칙은 [04_acquire_tray.md](04_acquire_tray.md).
- **표시**: 초록/빨강 청크(격자 안 셀만), 반투명 고스트(격자 밖 포함. 아이콘이 있는 아이템은 칸별 사각형 대신 `ghostAlpha`의 아이콘 한 장을 후보 위치·회전에 맞춰 그리고, 놓을 수 없으면 빨갛게 물들인다. 고스트만 중첩 Canvas(`ghostSortingOrder` 100)로 강화 창·패널·팝업·토스트를 포함한 모든 UI 위에 그린다, 2026-12-06), 원래 자리 어두운 표시, 유물 표식 글자(무기에 닿으면 +초록/−빨강, 닿지 않으면 회색, 격자 밖은 숨김), 정보 문구(무기 → 직업 ×인원, 공격 방식 이름, 불가 사유). **모든 무기의 인원 변화량(`궁수 ×3 → ×1 (-2)`)은 F09부터 부대 패널이 표시**한다.
- **인원 변화량**은 `SynergyResolver`를 후보 배치로 다시 돌려 구한다(팝업·전투와 같은 계산 출처).
- **확정**: `InventorySystem.TryMove(instanceId, position, rotation)`가 이동 후 `Recalculate()` → `OnLayoutChanged` 발행. 같은 위치·회전이면 이벤트 없음.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `DragSession` | `Logic/` | 잡은 셀 기준 후보 위치·회전, 드래그 아이템 제외 판정, 변화량·표식 계산 |
| `PlacementPreview`, `HeadcountChange`, `MarkerPreview` | `Logic/` | 미리보기 결과(읽기 전용) |
| `DragDropSystem` | `Systems/` | 입력 → `BeginDrag/MoveCursor/Rotate/Confirm/Cancel`, 이벤트 `OnDragStateChanged(bool)`·`OnPreviewChanged(PlacementPreview)` |
| `InventorySystem.TryMove` | `Systems/` | 이동 요청 처리 |
| `PlacementPreviewUI` | `UI/` | 미리보기 그리기. `GridUI`의 형제로 두고 실행 중 같은 위치·크기로 맞춘다 |
| `GridUI.ScreenPointToCell`, `TryGetCellAtScreenPoint`, `IsInside` | `UI/` | 화면 → 셀 좌표 변환(격자 밖이면 범위 밖 셀 좌표) |

### 씬
`--- SYSTEMS ---` › `DragDropSystem`(`InventorySystem`·`GridUI` 참조) / `Canvas` › `GridPanel` › `PreviewOverlay`(`PlacementPreviewUI`, `GridUI`·정보 텍스트 참조) / `Canvas` › `PreviewInfoText`(격자 오른쪽 임시 문구, F09 부대 패널이 생기면 옮김).

## 미구현
- (F12에서 완료) 아이템 팝업·강조 — [10_popup_highlight.md](10_popup_highlight.md)
- (F10b에서 완료) 교체, 창고(대기 슬롯) 드롭. 휴지통 드롭은 2026-12-05에 제거, 교체 표시는 초록 + 주황 외곽선으로 변경([04_acquire_tray.md](04_acquire_tray.md))
- (F09에서 완료) 창 열림/닫힘과의 드래그 취소 연동
