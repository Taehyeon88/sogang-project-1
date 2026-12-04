# 05. 시너지 계산 (F03)

> 기획서 6.1~6.3, 7장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — EditMode 테스트 23개(SynergyResolver 21, ItemShape 2) 통과. 빙고 판정은 F04.

## 범위
격자(`GridModel`) → 무기별 **인원, 최종 스탯, 방향별 공격 방식, 효과 목록**을 계산하는 순수 Logic(`SynergyResolver`). 미리보기·팝업·부대 패널·전투 스탯이 모두 이 결과를 읽는다(팝업 숫자 = 전투 숫자).

## 확정 규칙
- **계산 순서 고정**: 기본 스탯(직업 + 세대 곡선 공격력 + 등급 추가 줄, [12장](12_item_generation_rarity.md)) → 방향(공격 방식 선택) → 인원(유물 표식) → 지원 버프(이웃) → 전역 버프(빙고 자리) → 최종 스탯.
- **인원** = 1 + (무기 점유 셀에 떨어진 표식 값의 합). 결과는 0~`maxUnitsPerWeapon`으로 제한하고 원값(`RawHeadcount`)도 보존한다. 같은 유물의 표식이 여러 개 닿으면 각각 합산, 여러 유물도 합산한다.
- 표식이 빈칸·지원 아이템·다른 유물·격자 밖에 떨어지면 효과 없음.
- **표식 회전**: 마커 오프셋은 `ShapeCells`와 같은 로컬 좌표. 회전 후 모양과 같은 정규화 이동을 적용한다(`ItemShape.TransformCell`).
- **방향**: 회전 0·2 = 세로, 1·3 = 가로. `OrientationLocked`면 항상 `VerticalMode`. 방식이 비어 있으면 `UnitClass.DefaultAttackMode`로 대체.
- **스탯**: 직업 스탯(세대가 있으면 공격력은 곡선 값)에 등급으로 열린 추가 줄을 먼저 적용(`ItemStatCalculator`). 지원 버프는 개체 등급 가산(`RarityBuffBonus`)을 더한 값. `%` 버프는 스탯별로 합산한 뒤 한 번만 곱한다: `최종 = 기본 × (1 + 합계/100)`.
- **스탯 분배 없음**: 인원이 늘어도 유닛 1명당 스탯은 변하지 않는다. 폭주 방지는 `GameBalanceSO.MaxUnitsPerWeapon`(기본 4)으로만 한다.
- **지원 아이템**: `ADJACENT` = 상하좌우 4방향으로 맞닿은 무기(대각선 제외). 한 지원 아이템이 한 무기와 여러 변으로 닿아도 1번만 적용. 같은 종류 지원 아이템이 여러 개면 각각 적용. `GLOBAL` = 모든 무기.
- **0명 무기**: 결과에 남기되 `Headcount = 0`. 스탯은 계산한다(유닛 미생성은 F08).
- `PlacedItem.Data`가 없거나 무기·유물·지원이 아닌 아이템은 무시한다.
- 출력은 `InstanceId` 오름차순, 같은 입력 → 같은 결과(랜덤 없음).

## API
| 타입 | 멤버 |
|---|---|
| `SynergyResolver` (static) | `Resolve(GridModel grid, int maxUnitsPerWeapon, IReadOnlyList<StatBuff> globalBuffs = null)` → `SynergyResult` |
| `SynergyResult` | `Weapons`, `Get(instanceId)` |
| `WeaponSynergy` | `Weapon`, `RawHeadcount`, `Headcount`, `IsHorizontal`, `AttackMode`, `DamageMultiplier`, `BaseStats`, `FinalStats`, `Effects` |
| `SynergyEffect` | `EffectType`(`HEADCOUNT`/`STAT_PERCENT`), `SourceType`(`RELIC`/`SUPPORT`/`GLOBAL`), `SourceInstanceId`(전역은 −1), `Stat`, `Value`, `Count` |
| `UnitStats` | `Attack`, `MaxHP`, `Defense`, `AttackSpeed`, `AttackRange`, `MoveSpeed` |

- `globalBuffs`는 빙고 등 전역 버프가 들어오는 자리다. F04의 `BingoEvaluator.Evaluate(...).Buffs`를 넘기면 되며 연결 테스트(12×1.25=15)로 확인했다. 호출 연결은 F06 `InventorySystem`이 한다.
- 상한은 `GameBalanceSO`를 직접 읽지 않고 인자로 받는다(Logic은 에셋 없이 테스트 가능). 호출자(F06 `InventorySystem`)가 `GameBalanceSO.MaxUnitsPerWeapon`을 넘긴다.
- 드래그 미리보기는 `GridModel.Clone()`한 격자로 `Resolve`를 호출한다(F06).

## 기획서 예시 재현 (테스트)
- 활에 + 표식 2개 → 3명
- 톱이 +1 둘, −1 둘을 받음 → 합 0 → 1명
- 기수 +15%와 빙고(전역) +10% → 공격력 12 × 1.25 = 15

## 미결·후속
- 같은 종류의 지원 아이템 중복 적용 제한은 기획서에 없어 "각각 적용"으로 시작한다.
- 효과 목록에 "표식이 닿은 대상" 같은 추가 정보가 팝업(F12)에 필요하면 그때 확장한다.
