# 01. 격자 모델 (F01)

> 기획서 3장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — EditMode 테스트 24개(ItemShape 7, GridModel 17) 통과

## 범위
순수 C# Logic(`Assets/Scripts/Logic/`). 격자·아이템 모양·회전·배치 판정·복제. 화면, 입력, SO 연결, 이벤트는 포함하지 않는다.

## 규칙
- 좌표 (x, y): 왼쪽 아래 (0,0), x는 오른쪽, y는 위쪽으로 증가.
- 셀 상태: 빈칸 / 점유, 그리고 칸마다 **열림/잠김**(2026-12-12 사용자 요청으로 복귀. 2026-12-05에는 잠김 상태·`LOCKED` 판정·`StartingLayoutSO.LockedCells`를 제거했었다). 잠긴 칸에는 아이템을 놓을 수 없다. `StartingLayoutSO.LockedCells`는 되살리지 않고, 초기 잠금은 `GameBalanceSO`(`GridWidth/Height` 10, `LockedBorder` 1 → 바깥 한 줄 36칸 잠김, 열린 칸 8×8)로 정한다. 해금(1칸씩 열기)은 `GridModel.Unlock(cell)`(F23, [16장](16_cell_unlock.md))으로 연다. 격자 변경은 `InventorySystem.UnlockCell`만 호출한다.
- **해금 비용**(2026-12-12 사용자 제안): 유물 조각 = `UnlockFirstCost` + `UnlockCostStep` × 지금까지 해금한 횟수 n(`GameBalanceSO`, 값 50 / 70 → 50, 120, 190, …). 첫 해금은 n = 0. 계산은 `UnlockCostCalculator.GetCost`(순수 함수). 해금 횟수를 세는 곳·툴팁 비용 줄·해금 팝업은 해금 기능에서 연결한다(`(결정 필요)`: 열린 칸이 아니라 해금한 횟수로 센다는 해석을 확인).
- 모양(`ItemShape`) = 상대 좌표 목록. 회전 0일 때 세로로 정의한다.
- 회전은 시계 방향 90° 단위의 횟수(0~3). 범위 밖 값은 `((r % 4) + 4) % 4`로 정규화한다. 회전 변환은 `(x, y) → (y, −x)`.
- 회전 후 최소 x, y가 0이 되도록 이동(정규화)한다. 회전 0도 같은 방식으로 정규화한다.
- 모양은 비어 있거나 중복 셀이 있으면 생성할 수 없다(`ArgumentException`).

## 배치 판정 `Check(shape, position, rotation, data = null)`
우선순위 순서:

| 순서 | 조건 | 결과 |
|---|---|---|
| 1 | 점유 셀 중 격자 밖이 있음 | `OUT_OF_BOUNDS` |
| 2 | 점유 셀 중 잠긴 칸이 있음 | `LOCKED` |
| 3 | 서로 다른 아이템 2개 이상과 겹침 | `OVERLAP` |
| 4 | 정확히 아이템 1개와 겹침 | `REPLACE` (겹친 아이템 반환) |
| 5 | 전부 빈칸 | `VALID` |

`GridModel(width, height, Func<Vector2Int,bool> isUnlocked)`가 칸별 열림 마스크를 받고(생성자 `GridModel(w,h)`는 모두 열림), `IsUnlocked`(밖이면 false)·`IsLocked`(안이면서 잠김)·`UnlockedCount`가 있다. `Clone()`은 마스크를 복사한다. `AutoPlacer`·`DragSession`·`InventorySystem`은 `Check`를 거치므로 잠긴 칸을 자동으로 피한다.

- `CanPlace` = `VALID`, `CanReplace` = `REPLACE`. 유물의 조건(맨 아래 줄·벽·고립)은 배치를 막지 않는다. 회전 불가 유물은 회전 입력만 막는다([05장](05_synergy.md)). 2026-12-05에 `RULE_BLOCKED` 판정과 선택 인자 `data`를 제거했다.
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
