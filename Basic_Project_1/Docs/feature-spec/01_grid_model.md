# 01. 격자 모델 (F01)

> 기획서 3장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — EditMode 테스트 24개(ItemShape 7, GridModel 17) 통과

## 범위
순수 C# Logic(`Assets/Scripts/Logic/`). 격자·아이템 모양·회전·배치 판정·복제. 화면, 입력, SO 연결, 이벤트는 포함하지 않는다.

## 규칙
- 좌표 (x, y): 왼쪽 아래 (0,0), x는 오른쪽, y는 위쪽으로 증가.
- 셀 상태: 빈칸 / 점유 두 가지. **잠긴 칸은 없다**(기획 「인벤토리 설계」 2장, 2026-12-05에 잠김 상태·`LOCKED` 판정·`StartingLayoutSO.LockedCells`를 제거).
- 모양(`ItemShape`) = 상대 좌표 목록. 회전 0일 때 세로로 정의한다.
- 회전은 시계 방향 90° 단위의 횟수(0~3). 범위 밖 값은 `((r % 4) + 4) % 4`로 정규화한다. 회전 변환은 `(x, y) → (y, −x)`.
- 회전 후 최소 x, y가 0이 되도록 이동(정규화)한다. 회전 0도 같은 방식으로 정규화한다.
- 모양은 비어 있거나 중복 셀이 있으면 생성할 수 없다(`ArgumentException`).

## 배치 판정 `Check(shape, position, rotation, data = null)`
우선순위 순서:

| 순서 | 조건 | 결과 |
|---|---|---|
| 1 | 점유 셀 중 격자 밖이 있음 | `OUT_OF_BOUNDS` |
| 2 | `data`가 회전 불가 유물이고 회전이 0이 아님 (F18) | `RULE_BLOCKED` |
| 3 | 서로 다른 아이템 2개 이상과 겹침 | `OVERLAP` |
| 4 | 정확히 아이템 1개와 겹침 | `REPLACE` (겹친 아이템 반환) |
| 5 | 전부 빈칸 | `VALID` |

- `CanPlace` = `VALID`, `CanReplace` = `REPLACE`. 둘 다 같은 선택 인자 `data`를 받는다. `Place`/`Replace`는 `item.Data`를 넘긴다. `data`가 없으면 회전 불가를 보지 않는다. 유물의 다른 조건(맨 아래 줄·벽·고립)은 배치를 막지 않는다([05장](05_synergy.md)).
- 대기 슬롯이 가득 찬 경우의 교체 불가는 `InventorySystem`이 판단한다. `GridModel`은 대기 슬롯을 모른다.
- 드래그 중 원래 자리를 비워 두는 처리는 `Clone()` 후 `Remove`한 복제본으로 판정한다.

## API 요약
| 타입 | 멤버 |
|---|---|
| `ItemShape` (불변) | `BaseCells`, `GetCells(rotation)`, `GetSize(rotation)` |
| `PlacedItem` (불변) | `InstanceId`, `Shape`, `Position`, `Rotation`, `GetOccupiedCells()` |
| `PlaceCheckResult` (struct) | `Type`, `Overlapped` |
| `GridModel` | `Width`, `Height`, `Items`, `IsInside`, `IsOccupied`, `GetItemAt`, `Check`, `CanPlace`, `CanReplace`, `Place`, `Replace`, `Remove`, `Clone` |

- `Place(item)`: `VALID`이고 같은 `InstanceId`가 없을 때만 성공(bool).
- `Replace(item)`: `REPLACE`일 때만 성공. 밀려난 `PlacedItem`을 반환하고, 실패하면 `null`.
- `Remove(instanceId)`: 제거된 `PlacedItem` 또는 `null`.
- `Clone()`: 셀 배열·아이템 목록을 복제한다. `PlacedItem`은 불변이라 참조를 공유하고 `InstanceId`는 유지된다.
- 이벤트는 발행하지 않는다. 변경 알림은 소유자(`InventorySystem`, F06)의 몫이다.

## 미결·후속
- `PlacedItem.Data`(아이템 SO 참조, 선택)는 F03에서 추가했다. `ItemShape.TransformCell`(표식 오프셋 변환)도 F03에서 추가했다.
- 회전 시 잡은 셀 축 보정(기획서 5.2)은 F06에서 다룬다.
- (2026-12-05 확정) 잠긴 칸은 쓰지 않는다.
