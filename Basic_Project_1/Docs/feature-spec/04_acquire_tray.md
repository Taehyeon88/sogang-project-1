# 04. 획득·자동 배치·창고(대기 슬롯) (F10a·F10b)

> 기획서 4장, 11.1 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨: F10a·F10b)**
> **2026-12-05 변경(기획 「인벤토리 설계」 3~5장)**: 화면 이름이 "대기 슬롯" → **"창고"**(코드 식별자 `Tray`는 그대로), 7칸 → **18칸·페이지**, **휴지통(버리기) 제거**(처분은 판매만), 교체 미리보기는 초록 + 주황 외곽선. 아래 본문은 새 규칙으로 고쳤고, "검증 결과" 절은 당시 기록이라 옛 수치(7칸·휴지통)가 남아 있다. 맨 아래 "2026-12-05 변경" 절 참고.

## 범위
- **F10a(완료)**: 획득 큐 → 자동 배치 → 실패 시 대기 슬롯 → 가득 차면 버림, 토스트, 전투 창 대기 배지, [대기] 버튼과 대기 패널, F11 전까지 쓰는 임시 테스트 지급.
- **F10b(완료)**: 창고 ↔ 격자 드래그, 교체 드롭(밀려난 아이템은 창고로, 창고가 가득 차면 불가). 휴지통 버리기와 확인 팝업은 2026-12-05에 제거했다. 규칙·구성은 아래 "F10b" 절.
- 제외: 드랍 굴림·회수 연출(F11), 아이템 팝업·강조(F12), 자동 배치 점수제(F14).

## 규칙
- **획득 큐**: 들어온 아이템을 모두 큐에 넣고 하나씩 처리한다. 순서는 **희귀도 높은 순 → 같은 희귀도는 들어온 순**(좋은 아이템이 먼저 빈칸을 차지). 한 아이템이 실패해도 다음 아이템을 계속 처리한다(큰 아이템이 못 들어가도 작은 아이템은 빈칸에 들어갈 수 있다).
- **자동 배치**: 회전 0° → 90° → 180° → 270° 순(기본 방향 우선), 각 회전에서 왼쪽 아래 (0,0)부터 **행 우선**(→, ↑)으로 훑어 `CanPlace`가 참인 첫 위치. 기존 아이템을 옮기거나 교체하지 않고 빈칸에만 놓는다. **유물은 자동 배치하지 않고 무조건 대기 슬롯으로 보낸다**(기획 「인벤토리 설계」 3장, 2026-12-05).
- **레이아웃 이벤트**: `Acquire` 호출 한 번당 `OnLayoutChanged`는 최대 한 번(큐 전체를 처리한 뒤, 배치가 하나라도 있을 때만). 전부 대기·버림이면 발행하지 않는다.
- **창고(대기 슬롯)**: `GameBalanceSO.TrayCapacity`(18)칸, 한 칸에 아이템 하나(모양 크기와 무관). 새로 얻은 유물(항상)과 자동 배치에 실패한 무기·지원이 첫 빈 칸에 들어간다. 가득 차 있으면 새 아이템은 **들어오지 않고 사라진다**(자동 판매 없음).
- **알림(토스트)**: 배치·창고 둘 다 `검 획득!`, 가득 참 `창고가 가득 차 활을 얻지 못했습니다`(받침에 따라 을/를, 한글이 아니면 `을(를)`, 조사는 색 태그 밖). 이름은 `RarityTableSO` 등급 색의 `<color>` 태그로 감싼다(표가 없으면 흰색, 2026-12-06). 인벤토리 창은 자동으로 열리지 않는다. 최대 4개, 약 2.5초, unscaled time.
- **창고 배지**: 전투 창 인벤토리 버튼 옆에 `창고 N`(0이면 숨김). `GameBalanceSO.TrayWarningCount`(5) 이상이면 경고색(`BattleWindowUI.warningBadgeColor` #C07A22, 평소 #B8B0A2 (2026-12-06 다크 UI 리스킨)).
- **창고 패널**: 인벤토리 창의 [창고] 버튼으로 열고 닫는다(부속 패널 규칙은 [03_windows_pause.md](03_windows_pause.md)). `WindowSystem.TrayOpen`(기본 열림)에 상태를 저장하고, 창을 닫았다 열면 복원한다. 내용은 창고 칸(아이템 색·이름)이며, 한 화면 칸 수(`TrayPanelUI.slotsPerPage`, 기본 6 = 2열×3행, 칸은 96×96 정사각형, 패널 311×434 — 2026-12-13 창고 판 그림 `ui_stock` 기준)만큼 **페이지**로 나눈다(18칸이면 6 / 6 / 6칸의 3페이지, 2026-12-06 사용자 결정). 이전·다음 버튼과 `1 / 3` 표시는 `prevButton`·`nextButton`·`pageText`(인스펙터 연결, 비어 있으면 첫 페이지만 보인다). 슬롯 번호는 페이지와 무관하게 전체 기준이다.
- 획득은 어떤 경우에도 전투를 멈추지 않는다.

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `AcquireOutcomeType` | `Enums/` | `PLACED / TRAY / DISCARDED` |
| `TrayModel` | `Logic/` | 용량 고정 슬롯 목록(빈 칸 null). `TryAdd`(첫 빈 칸), `Count`, `IsFull`, `Slots` |
| `AutoPlacer`, `AutoPlacement` | `Logic/` | 빈칸 탐색(회전 0→3, 행 우선). `TryFind(grid, shape, out placement)` |
| `AcquisitionQueue` | `Logic/` | 희귀도 높은 순·들어온 순으로 꺼내는 큐 |
| `AcquireResult` | `Logic/` | 아이템 하나의 결과(`Item`, `Outcome`, `InstanceId`, `Position`, `Rotation`, `SlotIndex`) |
| `ToastMessages` | `Logic/` | 결과 → 한글 문구 |
| `InventorySystem` (확장) | `Systems/` | `Acquire(items)`, `TrayItems`, `TrayCount`, `TrayWarningCount`. 이벤트 `OnItemAcquired(AcquireResult)`, `OnTrayChanged(IReadOnlyList<ItemDataSO>)` |
| `ToastSystem` | `Systems/` | `OnItemAcquired` 구독 → 문구를 `ToastUI`에 전달 |
| ~~`TestSupplySystem`~~ | `Systems/` | (F11에서 제거됨) F10 시점의 임시 지급 도구(`G` 키). 지금은 `LootSystem`이 `Acquire`를 호출한다([09_loot.md](09_loot.md)) |
| `TrayPanelUI` | `UI/` | 창고 패널. `OnTrayChanged` 구독, `SetVisible`, 페이지(`Page`, `PageCount`, `NextPage`, `PrevPage`, `SetPage`) |
| `ToastUI` | `UI/` | 토스트 쌓기·수명 관리(`Show`, `Tick`) |
| `BattleWindowUI`, `InventoryWindowUI` (확장) | `UI/` | 대기 배지, [대기] 버튼 |

- 통신: `InventorySystem`이 `OnItemAcquired`/`OnTrayChanged`의 단일 발행자다. 창고가 가득 차 들어오지 못한 아이템은 별도 이벤트 없이 `OnItemAcquired`의 `DISCARDED` 결과로 알린다. 구독은 `OnEnable`/`OnDisable` 대칭.
- 명칭: system-architecture의 `Enqueue(items)`는 구현에서 `Acquire(items)`가 됐다(큐 적재와 처리를 한 번에 요청).

## 씬
`Canvas` › `TrayPanel`(`TrayPanelUI`, 인벤토리 창 오른쪽, 시작 시 비활성) · `ToastUI`(전체 화면, 맨 위) · `InventoryWindow` › `TrayButton` · `BattleWindow` › `TrayBadge` / `--- SYSTEMS ---` › `ToastSystem`·`TestSupplySystem`(풀: 검·활·양육 유물·기수). `PreviewInfoText`는 대기 패널과 겹치지 않게 오른쪽 열 위쪽으로 옮겼다.

## 검증 결과 (F10a)
- EditMode 테스트 58개 추가(`TrayModel`·`AutoPlacer`·`AcquisitionQueue`·`ToastMessages`·`InventorySystem` 획득·`WindowSystem` 대기 패널·`TrayPanelUI`·`ToastUI`·`ToastSystem`·`TestSupplySystem`·대기 배지·[대기] 버튼), 전체 294개 통과, Console 에러 0.
- Play 모드(코드 호출): 2개 지급 → 모두 자동 배치(검·활). 40개 추가 지급 → 배치 23 / 대기 7(가득 참) / 버림 10, 토스트 4개로 제한, 배지 `대기 7`(주황), 대기 패널 7칸에 아이템 이름·색 표시, 창이 열린 상태에서도 동작.
- **시각 확인은 못 했다**: 에디터에 포커스가 없어 Game 뷰가 다시 그려지지 않아 스크린샷이 갱신되지 않았다. 위치·겹침·토스트 연출은 사용자가 Play 모드에서 `G` 키와 [대기] 버튼으로 확인하는 것을 권장한다.

## F10b: 창고 드래그, 교체 드롭

### 규칙
- **조작**: 대기 슬롯의 아이템을 좌클릭으로 집으면 드래그가 시작된다(격자와 같은 방식: 놓을 때까지 실제 상태 불변, `R`/우클릭 회전, `Esc` 취소). 놓을 수 있는 곳은 격자 칸 / 창고 칸(강화 창 칸은 [14_enhance_gold.md](14_enhance_gold.md)). **버리기(휴지통)는 없다** — 처분은 판매로만 한다. 입력은 `DragDropSystem`이 `TrayPanelUI.TryGetTargetAtScreenPoint`로 어느 칸 위인지 판정한다. 새 입력 장치·키는 없다.
- **집기 기준(대기 슬롯 출신)**: 모양의 첫 기본 셀(`BaseCells[0]`)이 커서 아래에 오고, 회전은 그 셀을 축으로 한다. 가상 `InstanceId`는 `DragSession.NewItemInstanceId`(0).
- **격자에 놓기**: 빈칸이면 배치(대기 출신은 새 `InstanceId`). 아이템 1개와 겹치면 **교체**.
- **교체**: 밀려난 아이템은 대기 슬롯으로 간다. 대기 출신 드래그는 슬롯이 하나 비므로 항상 가능. **격자 출신은 창고가 가득 차 있으면 교체 불가**(빨강, "창고가 가득 참"). 가능하면 놓을 칸은 초록, 밀려날 아이템에는 **주황 외곽선**, 정보 문구 `교체: {밀려날 아이템} → 창고`. 인원 변화량에 밀려난 무기의 `→ ×0`도 포함한다.
- **격자 → 대기 슬롯 칸**: 대기가 가득 차지 않았으면 이동(첫 빈 칸, 유닛은 사라졌다가 새 `InstanceId`로 다시 놓을 때 생긴다). 가득 차면 불가. **대기 → 대기 슬롯 칸**은 아무 일 없이 취소.
- **확인 팝업**(`ConfirmPopupUI`)은 이제 판매 확인에만 쓴다. 팝업이 열려 있는 동안 드래그 입력을 막고, `Esc`는 팝업만 취소한다. 창을 닫으면 드래그와 팝업이 모두 취소된다.
- **이벤트**: 한 동작당 `OnLayoutChanged`·`OnTrayChanged` 최대 1회. 교체·대기 이동으로 밀려난 아이템은 `OnItemAcquired(DISPLACED)`(토스트 `활 → 창고`, 이름은 등급 색). 새로 얻은 아이템(`PLACED`·`TRAY`)만 `활 획득!`.
- **표시**: 창고 칸 위에서는 격자 오버레이를 숨기고(원래 자리 어둡게 표시도 숨김), 그 칸을 가능=초록 / 불가=빨강으로 강조한다. 집은 창고 칸은 어둡게 표시한다. 교체 외곽선은 스프라이트 없이 `PlacementPreviewUI`가 밀려날 아이템의 바깥 변마다 가는 띠(`outlineThickness`, 색 `replaceColor`)를 그려 만든다.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `DragSourceType`, `DropTargetType` | `Enums/` | 드래그 출처(`GRID/TRAY`), 놓을 곳(`NONE/GRID/TRAY_SLOT/ENHANCE_TARGET/ENHANCE_MATERIAL`) |
| `DropTarget` | `Logic/` | 놓을 곳(종류 + 셀 또는 슬롯 번호) |
| `TrayModel` (확장) | `Logic/` | `Remove(slot)`, `HasRoom` |
| `DragSession` (확장) | `Logic/` | 대기 출신 생성자, `Source/SlotIndex`, `Preview(cursor, maxUnits, trayHasRoom)`의 교체 판정 |
| `PlacementPreview` (확장) | `Logic/` | `Displaced`, `ReplaceAllowed`, `IsReplace`, `FromTray`. `CanDrop`은 교체 허용 포함 |
| `InventorySystem` (확장) | `Systems/` | `TryReplace`, `PlaceFromTray`, `MoveToTray`, `TrayHasRoom` |
| `DragDropSystem` (확장) | `Systems/` | `BeginDragFromTray`, `MoveToTraySlot/MoveToNone`, 대상별 `Confirm`, `IsConfirmOpen/CancelConfirm`, 이벤트 `OnDropTargetChanged(DropTarget, valid)` |
| `WindowSystem` (확장) | `Systems/` | `Esc`: 팝업이 열려 있으면 팝업만 취소 |
| `ConfirmPopupUI` | `UI/` | 전체 화면 막 + 메시지 + 버튼. `Show/Confirm/Cancel/IsOpen` |
| `TrayPanelUI`, `PlacementPreviewUI` (확장) | `UI/` | 칸 판정·강조, 교체 주황 외곽선 |

- 씬: `Canvas` › `ConfirmPopup`(맨 위, 시작 시 비활성; `Panel`·`Message`·`ConfirmButton`·`CancelButton`) / `DragDropSystem`에 `trayPanel`·`popup` 참조, `TrayPanelUI`에 `dragDrop` 참조.

### 검증 결과 (F10b)
- EditMode 테스트 52개 추가·수정(`TrayModel`·`DragSession`·`InventorySystem` 교체/대기/버림·`DragDropSystem`·`TrayPanelUI`·`ConfirmPopupUI`·`PlacementPreviewUI`·토스트·`WindowSystem` Esc/팝업), 기존 "교체 불가" 테스트 2개를 새 규칙으로 수정, 전체 346개 통과, Console 에러 0.
- Play 모드(코드 호출): 유물을 대기 슬롯으로 옮기자 유닛 인원이 갱신, 대기 → 빈칸 배치, 기수로 활을 교체(활이 대기 슬롯으로, 인원 갱신), 일반 아이템 휴지통(즉시 버림), 희귀 아이템 휴지통(`전설검을 버릴까요?` 팝업이 열리고 확인 전까지 아이템 유지, 확인하면 버림), 토스트 4종 표시.
- **실제 마우스 드래그, 팝업 버튼 클릭, 초록/주황/빨강 강조는 확인하지 못했다**(자동 입력 주입 불가, 에디터에 포커스가 없으면 Game 뷰가 갱신되지 않는다). 사용자가 Play 모드에서 `G` 키로 지급한 뒤 직접 드래그해 보는 것을 권장한다. 특히 대기 칸 위 판정과 팝업 버튼 위치를 확인해 주세요.

## 치트: C 키로 임의 유물 획득 (임시 디버그 도구)

시스템·아이템 모양을 바꿀 때마다 아이템을 손으로 모으는 번거로움을 줄이기 위한 치트다. F번호 기능이 아니라 `TestSupplySystem`(G 키, F11에서 제거)을 대신하는 디버그 도구이다.

> **2026-12-05 변경**: "지정 7종 중 없는 것만 지급"에서 **"임의 유물 4개 지급"**으로 바꿨다(사용자 요청, 유물 아이콘 표시 확인용).

### 규칙
- **C 키**를 누르면 유물 목록(`relics`, 씬에 15종 연결)에서 **서로 다른 유물 `relicCount`(4)개**를 임의로 골라 `InventorySystem.Acquire`에 한 번에 넘긴다. 이후는 기존 획득 규칙 그대로다. **유물은 자동 배치되지 않고 창고로 들어가므로**(창고가 가득 차면 사라짐) 격자는 바뀌지 않고 `OnTrayChanged`가 한 번 나간다. 창고에서 끌어다 격자에 놓는다.
- 이미 가진 유물인지는 보지 않는다. 누를 때마다 4개씩 더 들어온다(한 번의 지급 안에서만 겹치지 않는다).
- 목록이 4개보다 적으면 있는 만큼만 준다. 목록의 중복·빈 칸은 한 번만 센다. 목록이 비었거나 인벤토리 참조가 없으면 아무 일도 하지 않는다.
- 인벤토리 창이 열려 있어도 동작한다.
- **항상 켜져 있다**(빌드 종류로 막지 않음, 사용자 결정). **시연·제출용 빌드를 만들기 전에 씬의 `CheatSystem` 오브젝트를 비활성화하거나 제거해야 한다.** 오브젝트(또는 컴포넌트)를 끄면 `Update`가 멈춰 키를 읽지 않는다.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `CheatSystem` | `Systems/` | `Singleton`. 직렬화 `inventory`, `relics`(유물 15종), `relicCount`(4). `Update`에서 `C` 폴링 → `GiveRandomRelics()`(공개) |
| `CheatItemFilter` | `Logic/` | 순수 함수 `FilterMissing(wanted, owned)`. 2026-12-05 변경 뒤로 **쓰는 곳이 없다**(테스트만 남음) `(결정 필요: 삭제 여부)` |

- 씬: `--- SYSTEMS ---` › `CheatSystem`. 이벤트·구독은 없고 `InventorySystem.Acquire`를 직접 호출한다(아래 방향 요청).

### 검증 결과
- EditMode 테스트 14개 추가(`CheatItemFilter` 7, `CheatSystem` 7), 전체 526개 통과, Console 에러 0.
- Play 모드(`GiveMissingItems()` 직접 호출): 첫 호출에서 톱·창이 격자에, 쌍도끼가 대기 슬롯에 들어갔고(이미 있던 검·활·기수·양육은 건너뜀), 다시 호출하면 지급 없이 로그 한 줄만 남았다. 격자의 창을 버린 뒤 호출하면 창만 다시 지급됐다.
- **실제 `C` 키 입력은 확인하지 못했다**(자동 입력 주입 불가). 사용자가 Play 모드에서 인벤토리 창을 열고/닫은 상태 모두 `C`를 눌러 확인하는 것을 권장한다.

## 2026-12-05 변경: 창고 18칸·페이지, 휴지통 제거, 표시

- **제거**: `DropTargetType.TRASH`, `DropTarget.Trash`, `DragDropSystem.MoveToTrash`, `InventorySystem.DiscardFromGrid/DiscardFromTray/OnItemDiscarded`, `ToastMessages.Discarded/DiscardConfirm`, `GameBalanceSO.DiscardConfirmRarity`, `TrayPanelUI`의 휴지통 칸, `OnDropTargetChanged`의 `needsConfirm` 인자. 격자·창고에서 개체를 빼는 경로는 `InventorySystem.Remove`(판매·강화 재료)만 남는다. 열거형 멤버 삭제는 convention §8(확장만)과 어긋나지만 기획에서 기능 자체가 없어져 사용자 결정으로 지웠다.
- **남긴 것**: `Prefabs/UI/Elements/TrashSlotUI.prefab`도 삭제했다. `AcquireOutcomeType.DISCARDED`는 "창고가 가득 차 사라짐"의 뜻으로 계속 쓴다. `TrayWarningCount`(5)는 기획에 새 값이 없어 그대로 두었다 `(결정 필요: 18칸 기준 경고 개수)`.
- **격자 표시**(`GridUI`): 인원 0명인 무기는 등급 색에서 색을 뺀 **흑백**으로 그린다. 조건을 어겨 효과가 꺼진 유물(`RelicRules.IsActive` 거짓)은 `blinkInterval`(0.5초, unscaled)마다 밝기를 번갈아 **깜빡인다**(`blinkDim`만큼 빈칸 색 쪽으로).
- **창고 칸 아이콘(2026-12-05)**: `TrayPanelUI`가 `ItemVisuals.GetSlotIcon`(한 칸용, 2026-12-06 — 이전에는 `GetIcon`) 결과를 `TraySlotUI.SetContent`에 넘긴다. 아이콘이 있으면 비율을 유지한 아이콘만 보이고(`preserveAspect`) 배경은 빈 칸 색, 이름은 숨긴다. 칸 프리팹의 `icon`이 비어 있으면 아이콘이 있어도 색과 이름으로 표시한다. 격자 쪽 규칙은 [02_drag_drop.md](02_drag_drop.md) 표시 규칙 참고.
- **페이지 버튼**: `TrayPanelUI.prefab`의 제목 줄 오른쪽에 `PrevButton`(<)·`PageText`(`1 / 3`)·`NextButton`(>)을 두고 `TrayPanelUI`에 연결했다(패널 아래 여백이 20px뿐이라 제목 줄에 배치, 임시 모양). **2026-12-13 아트 교체**: 패널 배경은 창고 판 그림 `ui_stock`(칸 구멍 2×3이 그려져 있음, 원본 크기 311×434)이고, 칸은 그림의 구멍에 맞춰 `padding 55`·`titleHeight 0`·`cellSize 96`·`cellGap 20`으로 놓는다. 빈 칸 색(`emptySlotColor`)은 투명이라 그림의 검은 구멍이 그대로 보인다. 프레임 색은 그림을 흑백(밝기)으로 바꿔 두고 자식 `Board`의 `Image.color`(녹슨 갈색 (0.735, 0.392, 0.22), 2026-12-13 사용자 선택)로 입힌다 — 색을 바꿀 땐 이 값만 고친다. 밝은 전투 배경 위에서 제목·페이지 글자가 읽히도록 그 뒤에 격자 창과 같은 공통 프레임(`UiPanel`, 9-slice)을 받침 `Backing`으로 깐다(패널보다 사방 12px, 위로는 제목 줄까지 62px 크게, 2026-12-13). 제목·페이지 버튼은 그림 위쪽 바깥에 두고, 버튼은 `ui_buttonArrow`(왼쪽 화살표)를 쓰며 다음 버튼은 좌우 반전(scale x -1)한다.
- 검증: EditMode 724개 통과, Console 에러 0. **Play 모드 확인은 하지 않았다**(페이지 넘김, 외곽선·흑백·깜빡임 모양).

## 미결·후속
- (F11에서 완료) `LootSystem`이 `InventorySystem.Acquire`를 호출하고 `TestSupplySystem`은 제거됐다. 이제 아이템은 웨이브를 돌리거나 위 치트(C 키)로 얻는다.
- 창고 안에서의 순서 바꾸기는 지원하지 않는다(창고 → 창고 드롭은 취소). 드래그 중 페이지 넘김도 없다.
