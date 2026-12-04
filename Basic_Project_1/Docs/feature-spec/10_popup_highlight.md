# 10. 팝업·강조 (F12)

> 기획서 4.4(동기화 규칙), 5.6(아이템 팝업), 6.4(빙고 완성·버프 피해) 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — task-list의 F12 범위(팝업·강조)에 빙고 완성 연출과 버프 피해 색을 사용자 결정으로 함께 넣었다. 토스트는 F10a에서 구현([04_acquire_tray.md](04_acquire_tray.md)).

## 범위
"왜 이 숫자가 나왔는지"를 볼 수 있게 한다: 마우스를 올린 대상을 격자·전투 창·부대 패널에서 함께 강조하고, 아이템 팝업에 효과 출처 줄을 보여 주며, 빙고 완성과 시너지로 오른 피해를 눈에 띄게 한다. 팝업 숫자는 `SynergyResolver` 결과를 그대로 쓴다(팝업 숫자 = 전투 숫자).

## 규칙
### 호버 판정 (`HighlightSystem`)
- **인벤토리 창이 열려 있을 때만** 판정한다. 드래그 중이거나 확인 팝업이 열려 있으면 "대상 없음". 창을 닫거나 드래그를 시작하면 대상이 즉시 해제된다.
- 우선순위: 부대 패널 줄 → 대기 슬롯 칸(아이템이 있는 칸) → 격자 칸(아이템이 있는 셀) → 전투 창의 유닛(월드 좌표, 보이는 유닛만).
- `HoverTarget`: 종류(`NONE/GRID_ITEM/TRAY_ITEM/UNIT/SQUAD_ROW`), `InstanceId`(격자 아이템·유닛의 원본 무기·부대 줄), `SlotIndex`(대기), 화면 사각형(팝업 위치용). `HighlightId`는 대기 슬롯·없음에서 −1이다.
- 대상이 바뀔 때만 `OnHoverTargetChanged(HoverTarget)`를 발행한다(같은 대상의 화면 사각형 변화는 이벤트 없음).

### 3자 강조
- 격자의 아이템에 올리면 그 아이템 칸이 강조된다. 무기면 그 무기에서 나온 **유닛**과 **부대 패널의 줄**도 강조된다.
- 전투 창의 유닛에 올리면 원본 무기(격자)와 부대 줄이, 부대 줄에 올리면 격자의 무기와 같은 무기의 유닛이 강조된다.
- 유물·지원 아이템은 그 아이템 칸만 강조된다(유닛·줄 없음). 대기 슬롯 아이템은 강조 없이 팝업만. 인원 0인 무기는 강조할 유닛이 없다.
- 임시 표현: 격자=노랑 반투명 칸(`GridHighlightUI`), 유닛=몸체 뒤 노랑 외곽 사각형(`UnitView.SetHighlighted`), 부대 줄=노랑 바(`SquadPanelUI`). 아트 교체 시 스프라이트만 바꾼다.

### 아이템 팝업
- **열기**: 같은 대상 위에 `GameBalanceSO.PopupDelay`(0.3초, unscaled time) 머물면 표시, 벗어나면 닫힘. **우클릭**하면 그 팝업을 **고정**(고정은 하나, 새로 고정하면 대체)하고 호버 팝업은 사라진다. 이후 다른 아이템을 호버하면 호버 팝업과 고정 팝업이 동시에 떠 두 아이템을 비교할 수 있다. 호버 팝업이 없을 때 우클릭하면 고정이 해제된다. 드래그를 시작하면 호버 팝업은 숨기고 고정은 유지하며, 창을 닫으면 둘 다 닫힌다.
- **대상**: 격자 아이템, 대기 슬롯 아이템, 전투 유닛과 부대 줄(원본 무기의 팝업).
- **위치**(`PopupPlacer`): 대상 사각형의 오른쪽 위. 오른쪽이 넘치면 왼쪽으로 뒤집고, 아래가 넘치면 위로 올리며, 화면 가장자리에서 클램프한다.
- **내용**(`PopupContentBuilder`). 줄마다 종류(`PopupLineType`, 색: 제목 흰색·등급 이름은 등급 색(`RarityTableSO`) / 기본 / +초록 / −빨강 / 비활성·효과 없음 회색 / 설명)와 모양(`PopupLineStyle`, 글자 크기·배치: 제목 / 부제 / 큰 이름표 / 큰 숫자 / 구역 / 스탯 / 본문 / 빈 줄 / 설명)을 가진다. 숫자만 따로 칠할 때는 `Value`·`ValueType`·`Suffix`를 쓴다.
  - 무기(F15 기획 이미지 기준, [12장](12_item_generation_rarity.md)): 제목 `이름 Lv.N` | 등급 / 부제 `N세대 - 무기` | `최대 레벨 - NLv`(세대 없으면 `무기`만) / 빈 줄 / `무기 공격력` + 큰 숫자 / 빈 줄 / 열린 등급 추가 줄(잠긴 줄 숨김) / 빈 줄 / `스탯` + 공격력·공격 속도·치명타 확률·치명타 피해·사거리(값 열, 배치 중이면 `최종(기본)`이고 최종 값만 초록/빨강, `%` 없음) / 빈 줄 / `가로 - 방식`·`세로 - 방식`(배치 중이면 현재 방향만 활성) / 빈 줄 / `부대원 N명 활성화`(숫자만 초록, 0명은 빨강) / 빈 줄 / 설명.
  - **F12 원안과의 차이(사용자 결정, 기획 이미지 "버프 원인 표기 x, 수치로만 표시")**: 무기 팝업의 효과 출처 줄(`인원 +2 · 유물 '양육' 표식 ×2`, `공격력 +15% · '기수' 인접`, `공격력 +10% · 빙고 2줄`)과 `적용 중인 효과 없음`, `직업:` 줄을 없앴다. 버프는 스탯 값의 색과 `(기본)` 차이로만 보인다. 유물·지원 팝업의 대상 줄은 유지한다.
  - 유물: 제목 / 부제 `유물` / `표식 n개 (+a / −b)` / 표식별 대상(`표식 +1 → 활 인원 +1`, 닿은 무기가 없으면 회색 `표식 +1 → 효과 없음`) / 설명.
  - 지원: 제목 / 부제 `지원` / `범위: 인접|전체 · 버프` / 버프를 받는 무기 목록(`→ 활 버프 적용`, 없으면 회색 `버프를 받는 무기 없음`) / 설명.
  - 대기 슬롯: 무기는 기본 스탯만, 방향 2줄 모두 회색, 부대원 줄 없음. 유물·지원은 `대기 중 — 격자에 놓으면 효과가 계산됩니다`를 붙인다.
- 레이아웃·대기가 바뀌면(`OnLayoutChanged`·`OnTrayChanged`) 열려 있는 팝업의 내용을 다시 만들고, 대상 아이템이 사라지면 닫는다.

### 빙고 완성 연출
- 이전 스냅샷에 없던 줄이 새로 완성되면(`BingoDiff`): 격자에서 그 줄의 칸이 0.8초 동안 밝게 빛나고(알파가 옅어짐), 전투 창의 **모든 유닛**에 연두색 버프 후광(`UnitView.PlayBuffEffect`)이 뜬다. unscaled time이라 일시정지 중에도 보인다. 시스템을 켤 때의 첫 스냅샷은 기준값이라 연출하지 않고, 줄이 줄어드는 경우에도 없다. 한 번에 여러 줄이 완성되면 이벤트는 한 번이고 겹치는 칸은 한 번만 센다. 이벤트 시점에 이미 있던 유닛만 효과를 받는다(같은 동작으로 새로 생기는 유닛은 대신 발광한다).

### 버프 받은 피해 숫자 색
- 시너지로 **공격력이 기본보다 오른** 유닛(`FinalStats.Attack > BaseStats.Attack`)이 낸 피해 숫자는 기본(노랑)과 다른 주황으로 표시한다. 지원 버프뿐 아니라 빙고 전체 버프로 오른 경우도 포함한다. 체력·방어력·공격 속도 버프는 색을 바꾸지 않는다. `SquadSystem`이 스폰·스탯 갱신 때 `UnitView.IsAttackBuffed`를 맞추고 `BattleSystem`이 `ShowDamage(damage, buffed)`로 넘긴다.

## 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `HoverTargetType`, `PopupLineType`, `PopupLineStyle` | `Enums/` | 호버 대상 종류, 팝업 줄 종류(색), 팝업 줄 모양(크기·배치) |
| `HoverTarget` | `Logic/` | 호버 대상(종류·ID·슬롯·화면 사각형), `IsSameTarget`, `HighlightId` |
| `PopupLine`, `PopupContent` | `Logic/` | 팝업 줄(문장·값·값 색·뒷글·평문)과 줄 목록(+ 등급과 등급 색) |
| `PopupContentBuilder` | `Logic/` | `ForPlaced(snapshot, instanceId)`, `ForTray(item)` — 순수 함수 |
| `PopupPlacer` | `Logic/` | 팝업 왼쪽 위 좌표 계산(순수 함수) |
| `BingoDiff` | `Logic/` | 새로 완성된 빙고 줄 계산 |
| `HighlightSystem` | `Systems/` | 호버 판정의 단일 발행자. `OnHoverTargetChanged(HoverTarget)`, `OnBingoCompleted(IReadOnlyList<BingoLine>)`, `CanHover`, `Resolve(screenPoint)`, 테스트용 `SetHover`·`Suppress` |
| `PopupSystem` | `Systems/` | `OnHoverTargetChanged` 구독, 지연·고정·갱신. `Tick(dt)`, `OnRightClick()` |
| `SquadSystem` (확장) | `Systems/` | 호버 강조 전달, 빙고 버프 효과, 공격력 버프 플래그 |
| `BattleSystem` (확장) | `Systems/` | `ShowDamage(damage, unit.IsAttackBuffed)` |
| `ItemPopupUI` | `UI/` | 팝업 화면. 줄마다 Text(왼쪽 + 오른쪽 정렬 값/스탯 값 열)를 씬의 `Body` Text를 템플릿으로 복제해 위에서부터 쌓고 재사용한다(템플릿은 숨김). 글자 크기·간격·값 열 위치·설명 투명도는 인스펙터 값. 호버용·고정용 2개 |
| `GridHighlightUI` | `UI/` | `GridUI` 형제 오버레이: 호버 칸 강조, 빙고 줄 빛남 |
| `GridUI`, `TrayPanelUI`, `SquadPanelUI` (확장) | `UI/` | 화면 사각형(`GetItemScreenRect`·`GetSlotScreenRect`), 부대 줄 판정(`TryGetWeaponAtScreenPoint`)·강조 바 |
| `UnitView`, `CombatantView` (확장) | `Views/` | 강조, 버프 플래그·효과, 월드 좌표 판정, 버프 피해 색 |

- 통신: `HighlightSystem`이 호버·빙고 이벤트의 단일 발행자이고, `PopupSystem`·`SquadSystem`·`GridHighlightUI`·`SquadPanelUI`가 구독한다(`OnEnable`/`OnDisable` 대칭). 초안 architecture의 `OnHoverTargetChanged(instanceId)`는 팝업 위치·종류를 함께 전하려고 `HoverTarget`으로 확장했다. 입력은 `Mouse.current` 폴링이며 EventSystem 호버 이벤트는 쓰지 않는다.
- `HighlightSystem`을 `enabled=false`로 끄면 `OnDisable`이 구독을 해제하므로 폴링만 끄고 싶으면 `Suppress(true)`를 쓴다.

## 씬
`Canvas` › `ItemPopup`·`PinnedPopup`(`ItemPopupUI`, 배경 `Image` + 자식 `Body` `Text`, 시작 시 비활성, `ConfirmPopup` 바로 아래) · `InventoryWindow` › `GridPanel` › `HighlightOverlay`(`GridHighlightUI`, `GridUI`와 `PreviewOverlay` 사이) / `--- SYSTEMS ---` › `HighlightSystem`(인벤토리·드래그·창·격자·대기·부대 패널·`SquadSystem`·카메라 참조)·`PopupSystem`. `SquadSystem.highlight`, `SquadPanelUI.highlightSystem`을 연결했다. `GameBalance.asset`에 `PopupDelay` 0.3 기록.

## 검증 결과 (F12)
- EditMode 테스트 88개 추가(`BingoDiff` 5, `PopupPlacer` 5, `HoverTarget` 4, `PopupContentBuilder` 15, `HighlightSystem` 13, `PopupSystem` 14, `ItemPopupUI` 4, `GridHighlightUI` 7, 화면 좌표 판정·부대 줄 강조 6, 유닛 강조·버프·`SquadSystem` 15), 전체 **476개 통과**, Console 에러 0.
- Play 모드(코드 호출, 실제 캔버스 좌표 변환 포함): 격자 아이템·유닛·부대 줄·대기 슬롯 칸의 화면 사각형 중심을 `Resolve`에 넣으면 모두 알맞은 대상(`GRID_ITEM`/`UNIT`/`SQUAD_ROW`/`TRAY_ITEM`)으로 판정됐다. 유닛에서 호버하면 격자 3칸·유닛 1명·부대 줄이 강조되고 해제하면 모두 꺼진다. 활 팝업은 직업·방향·기본 스탯·`인원 -1 · 유물 '양육' 표식 ×1`·`인원 ×0`·설명을, 유물 팝업은 `표식 3개 (+2 / −1)`과 표식별 대상을 보여 줬고, 팝업은 대상 오른쪽 위(대상 xMax + 12)에 화면 안으로 놓였다. 우클릭 고정 후 다른 아이템 호버 시 두 팝업이 동시에 떴다. 0행을 완성하자 `OnBingoCompleted` 1회·새 줄 `ROW#0`·격자 8칸 빛남(알파 0.90 → 0.45 → 종료)·유닛 2/2 버프 효과가 확인됐고, 전투 중 오류는 없었다.
- **실제 마우스 호버, 0.3초 지연, 우클릭 고정, 화면 가장자리 뒤집힘, 강조 색·팝업 모양·연출은 눈으로 확인하지 못했다**(자동 입력 주입이 불가하고 에디터에 포커스가 없으면 Game 뷰가 갱신되지 않는다). 사용자가 Play 모드에서 인벤토리 창을 열고 아이템·유닛·부대 줄에 마우스를 올려 보고, 우클릭 고정과 빙고 완성 연출, 버프 유닛의 주황 피해 숫자를 직접 확인하는 것을 권장한다.

## 미결·후속
- 임시 표현(노랑 강조, 팝업 패널·글꼴, 연두 후광, 주황 피해 숫자)은 아트 교체 시 다듬는다.
- 호버는 인벤토리 창이 열려 있을 때만 동작한다(전투 중 유닛 위에는 팝업이 뜨지 않는다). 창이 닫힌 전투 화면에서도 팝업을 원하면 별도 결정이 필요하다.
- 팝업 줄 수·고정 팝업 개수(1개)·표식 모양 미니 격자(기획서 5.6의 "표식 모양(미니 격자)")는 텍스트로 대체했다. 미니 격자가 필요하면 F14에서 추가한다.
