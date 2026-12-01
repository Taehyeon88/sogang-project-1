# 02. 격자 화면·드래그 (F05 범위, F06에서 이어서 작성)

> 기획서 1.1, 3장, 5장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(일부 구현됨: F05 범위)** — 드래그·미리보기(F06)는 미구현.

## F05 범위: 격자 표시
Canvas에 8×8 격자와 아이템을 그리는 읽기 전용 화면. 입력·드래그·표식 표시는 포함하지 않는다.

### 구성
| 타입 | 위치 | 역할 |
|---|---|---|
| `InventorySystem` | `Systems/` | 격자 소유, 시작 배치 적용, 빙고→시너지 계산, `OnLayoutChanged(LayoutSnapshot)` 발행(읽기 전용 버전, 배치·교체는 F06) |
| `LayoutSnapshot` | `Logic/` | `Grid`(`GridModel.Clone()`), `Synergy`, `Bingo` — 구독자는 복제본만 읽는다 |
| `StartingLayoutSO`, `StartingPlacement` | `Data/` | 잠긴 칸 목록과 시작 배치 목록 |
| `GridUI` | `UI/` | 스냅샷을 받아 셀 색과 이름 라벨을 그린다. 계산 없음 |

### 표시 규칙
- 좌표 (0,0)은 왼쪽 아래, x는 오른쪽, y는 위로 증가한다. `GridUI.CellToAnchoredPosition(cell)`은 셀의 **왼쪽 아래 모서리** 위치를 돌려준다(F06 드래그에서 재사용).
- 셀 색: 빈칸 / 잠긴 칸 / 아이템 칸(아이템 SO의 `TintColor`, 없으면 기본 흰색).
- 아이템당 라벨 1개를 점유 셀 중 가장 아래, 같다면 가장 왼쪽 셀에 붙인다. 문구는 `DisplayName`, 비어 있으면 `Id`. 폰트는 내장 `Text`(한글 표시 확인됨). 긴 이름은 최소 글자 크기까지 줄여 셀 안에 맞춘다.
- 격자 크기가 바뀐 스냅샷이 오면 셀을 다시 만든다. 다시 그릴 때 라벨이 중복되지 않는다.
- `GridUI`는 `OnEnable`에서 `OnLayoutChanged`를 구독하고 `OnDisable`에서 해제한다. 이미 `Current`가 있으면 즉시 그린다.
- `InventorySystem`은 `[DefaultExecutionOrder(-100)]`로 다른 오브젝트보다 먼저 `Awake`가 실행되고, `Initialize()`는 `Start()`에서 호출한다(구독자의 `OnEnable` 이후에 첫 이벤트 발행).

### 씬 구성
`--- SYSTEMS ---`(빈 오브젝트) › `InventorySystem` / `--- UI ---`(빈 오브젝트) › `Canvas`(Overlay, Scale With Screen Size 1920×1080, Match 0.5) › `GridPanel` › `GridUI`. 카메라·EventSystem은 건드리지 않았다(EventSystem은 F06에서 `InputSystemUIInputModule`과 함께 추가).

### 임시 시작 배치 (`Assets/Datas/StartingLayout.asset`)
검 (0,0) 세로 / 활 (2,0) / 유물 양육 (4,0) / 기수 (2,2) / 검 (0,5) 가로(회전 1) / 잠긴 칸 (7,7), (0,7). 화면 확인용 수치이며 잠긴 칸은 빙고에 영향을 주므로 기획서 11.2 확정 후 비울 수 있다.

## 미구현 (F06)
- 집기·놓기·회전·취소, 미리보기 색(초록/빨강/주황 외곽선), 드래그 중 표식·인원 표시(기획서 5장)
- 아이템 배치·교체·버리기 메서드(`InventorySystem`)
- 회전 시 잡은 셀 축 보정(기획서 5.2)
