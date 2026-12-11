# 05. 시너지 계산 (F03)

> 기획서 6.1~6.3, 7장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md). 상태: **(구현됨)** — EditMode 테스트 23개(SynergyResolver 21, ItemShape 2) 통과. 빙고 판정은 F04.

## 범위
격자(`GridModel`) → 무기별 **인원, 최종 스탯, 방향별 공격 방식, 효과 목록**을 계산하는 순수 Logic(`SynergyResolver`). 미리보기·팝업·부대 패널·전투 스탯이 모두 이 결과를 읽는다(팝업 숫자 = 전투 숫자).

## 확정 규칙
- **계산 순서 고정**: 기본 스탯(직업 + 세대 곡선 공격력 + 등급 추가 줄, [12장](12_item_generation_rarity.md)) → 방향(공격 방식 선택) → 인원(유물 표식) → 지원 버프(이웃) → 전역 버프(빙고 자리) → 최종 스탯.
- **인원** = 1 + (무기 점유 셀에 떨어진 표식 값의 합). 결과는 0~무기의 `WeaponItemSO.MaxUnits`로 제한하고 원값(`RawHeadcount`)도 보존한다. 같은 유물의 표식이 여러 개 닿으면 각각 합산, 여러 유물도 합산한다.
- 표식이 빈칸·지원 아이템·다른 유물·격자 밖에 떨어지면 효과 없음.
- **표식 회전**: 마커 오프셋은 `ShapeCells`와 같은 로컬 좌표. 회전 후 모양과 같은 정규화 이동을 적용한다(`ItemShape.TransformCell`).
- **방향**: 회전 0·2 = 세로, 1·3 = 가로. `OrientationLocked`면 항상 `VerticalMode`. 방식이 비어 있으면 `UnitClass.DefaultAttackMode`로 대체. 고른 방식의 피해 배율(`DamageMultiplier`)·대상 수(`TargetCount` = `MaxTargets`, 0 이하는 1)를 결과에 담고, 공속 배율(`AttackSpeedMultiplier`)은 **기본 스탯의 공격 속도에 먼저 곱한다**(공속 % 버프는 변환 뒤 공속에 적용).
- **스탯**(기획 「인벤토리 설계」 7장): `최종 = 원값 × (1 + Σ등급 추가 수치 % + Σ지원 % + Σ빙고 %)` — % 버프는 스탯별로 모두 더해 **한 번만** 곱한다. 원값 = 직업 스탯(세대가 있으면 공격력은 곡선 값, `ItemStatCalculator.GetWeaponRaw`). 표시용 기본 스탯(`BaseStats`)은 원값에 등급 추가 줄만 적용한 값(`GetWeaponBase`)이다. 지원 버프는 개체 등급 가산(`RarityBuffBonus`)을 더한 값. 치명타 확률·피해는 %p 합.
- **스탯 분배 없음**: 인원이 늘어도 유닛 1명당 스탯은 변하지 않는다. 폭주 방지는 무기별 `WeaponItemSO.MaxUnits`(창 3·검 4·활 4·갈고리 4·쌍도끼 2, 노션 아이템 설계 5장)로만 한다.
- **지원 아이템**: `ADJACENT` = 상하좌우 4방향으로 맞닿은 무기(대각선 제외). 한 지원 아이템이 한 무기와 여러 변으로 닿아도 1번만 적용. 같은 종류 지원 아이템이 여러 개면 각각 적용. `GLOBAL` = 모든 무기.
- **0명 무기**: 결과에 남기되 `Headcount = 0`. 스탯은 계산한다(유닛 미생성은 F08).
- `PlacedItem.Data`가 없거나 무기·유물·지원이 아닌 아이템은 무시한다.
- 출력은 `InstanceId` 오름차순, 같은 입력 → 같은 결과(랜덤 없음).

## API
| 타입 | 멤버 |
|---|---|
| `SynergyResolver` (static) | `Resolve(GridModel grid, IReadOnlyList<StatBuff> globalBuffs = null)` → `SynergyResult` |
| `SynergyResult` | `Weapons`, `Get(instanceId)` |
| `WeaponSynergy` | `Weapon`, `RawHeadcount`, `Headcount`, `IsHorizontal`, `AttackMode`, `DamageMultiplier`, `TargetCount`, `BaseStats`, `FinalStats`, `Effects` |
| `SynergyEffect` | `EffectType`(`HEADCOUNT`/`STAT_PERCENT`), `SourceType`(`RELIC`/`SUPPORT`/`GLOBAL`), `SourceInstanceId`(전역은 −1), `Stat`, `Value`, `Count` |
| `UnitStats` | `Attack`, `MaxHP`, `Defense`, `AttackSpeed`, `AttackRange`, `MoveSpeed` |

- `globalBuffs`는 빙고 등 전역 버프가 들어오는 자리다. F04의 `BingoEvaluator.Evaluate(...).Buffs`를 넘기면 되며 연결 테스트(12×1.25=15)로 확인했다. 호출 연결은 F06 `InventorySystem`이 한다.
- 상한은 각 무기 데이터(`WeaponItemSO.MaxUnits`)에서 읽는다. 결과 `WeaponSynergy.MaxHeadcount`에 그 상한을 담아 팝업이 `부대원 n(최대 m)`로 보여 준다.
- 드래그 미리보기는 `GridModel.Clone()`한 격자로 `Resolve`를 호출한다(F06).

## 기획서 예시 재현 (테스트)
- 활에 + 표식 2개 → 3명
- 톱이 +1 둘, −1 둘을 받음 → 합 0 → 1명
- 기수 +15%와 빙고(전역) +10% → 공격력 12 × 1.25 = 15

## 유물 확장 (F18, 별도 기획 「유물」)
- **컨셉**: 석판에 룬 문자 1~3개가 박힌 고대 유물(앵글로색슨 룬). 룬은 `RelicItemSO.Runes`(`RelicRune`: 스프라이트·칸 단위 중심·글자 높이·좌우 반전)에 노션 시안 배치대로 들어 있고, 색은 등급별(일반 White·희귀 Blue·에픽 Red, `Art/Relics/Runes/AngloSaxonRunes/Sprites/Glow`). 석판은 모양별로 하나를 같은 모양 유물들이 공유하고, `Tools/유물 석판 굽기`가 그 위에 룬을 얹은 유물별 아이콘을 만들어 `Icon`에 연결한다. 룬은 덮은 칸(중심에서 0.5칸 이내)의 테두리 안쪽(바깥 변 30px·이어진 변 6px 띄움)에 들어가도록 줄이고(최대 = `Height`), 세운 것과 눕힌 것(시계 방향 90°) 중 더 크게 들어가는 방향으로 가운데 정렬한다. 꺾인 안쪽 모서리처럼 상자 안으로 들어온 외곽선에 닿으면 최대 18px 옮기거나 더 줄인다. 풍요의 ᛡ(이오르)는 룬 팩 28자에 없어 같은 자리에 ᛄ(ger, 풍작)로 대체했다(수확과 같은 글자, 석판 모양·색으로 구분). 설명(`Description`)에는 기획의 룬 문자·이름을 빼고 문장만 따옴표 없이 적는다(2026-12-06 사용자 결정).
- **표식 값**: 정수(±1~±3). 거리 2 이상·대각선 오프셋도 그대로 쓴다(기존 규칙 그대로 합산).
- **등급**: 굴리지 않고 `RelicItemSO.Rarity`에 고정(일반·희귀·에픽). 개체(`ItemInstance`)는 넘겨받은 등급을 무시하고 SO 등급을 쓰므로 격자·대기·드랍·팝업의 등급색이 그대로 적용된다.
- **회전 불가**(`RotationLocked`): 드래그 중 회전 입력을 막는다(`DragSession.Rotate`가 `false`, 회전 효과음도 없음). 표식 무효 조건이 아니라 입력 차단이라 `RelicRules.IsActive`는 회전을 보지 않는다. 배치 자체는 막지 않는다. 팝업 조건 문구는 "회전 불가". 사용자 결정(2026-12-09): 2026-12-05에 "배치·회전은 되고 회전 ≠ 0이면 표식 무효"로 바꿨으나, 회전 1~3이 전부 무효가 돼 좌우 대칭 유물(수확)의 180°까지 꺼지는 문제로 회전 입력 차단으로 되돌렸다. `RULE_BLOCKED`·`IsPlacementAllowed`는 되살리지 않았다.
- **조건**(기획 「유물」 제약 조건 규칙: **어겨도 배치는 된다**. 어기면 그 유물의 표식 전체 무효 → 미리보기 회색·팝업 "발동 조건 불충족"):
  - `Placement = BOTTOM_ROW`: 점유 칸 중 가장 아래 칸이 0행이어야 발동(2026-12-05에 배치 차단에서 표식 무효로 변경).
  - 벽 = 격자 가장자리이거나 **잠긴 칸**(2026-12-12 잠긴 칸 도입). 칸 하나라도 4방향 이웃이 격자 밖이거나 잠긴 칸이면 "벽에 닿음". 맨 아래 줄(`BOTTOM_ROW`)도 아래 칸이 격자 밖이거나 잠긴 칸이면 해당(`GridModel.IsUnlocked`). 10×10 + 테두리 1칸 잠금에서는 기존 8×8 가장자리와 같은 결과.
  - `TOUCH_WALL`: 벽에 닿아야 발동. `AVOID_WALL`: 벽에 닿으면 무효.
  - `ISOLATED`: 자기 칸 주변 8칸(대각선 포함)에 다른 유물이 있으면 무효. 무기·지원은 상관없다.
- **빙고 제외**(`ExcludeFromBingo`): [06장](06_bingo.md) 참고.
- 판정은 `RelicRules`(순수 함수): `IsActive`, `IsExcludedFromBingo`.
- 시안 15종 에셋은 [11장](11_data_so.md) 표 참고.
- 검증: EditMode 700개 통과(`RelicRulesTests` 13개 포함). Play 모드에서 실제 `InventorySystem.Acquire`로 뿌리·사냥·여정을 획득했다. 뿌리는 (4,0) 회전 0에 자동 배치되고 위로 옮기거나 회전할 수 없었다(`RULE_BLOCKED`). 여정은 0행 벽에 닿아 무효였고, 사냥은 뿌리 대각선 옆 (4,2)로 옮기자 무효가 되어 팝업에 "발동 조건 불충족 → 표식 무효"가 나왔다. 등급은 희귀·에픽·일반, 색은 파랑·빨강·흰색이었다. 콘솔 에러는 0이었다.

## 미결·후속
- (F18, 결정 필요) 시안 그대로 구현했으며 −를 피할 수 있는 배치가 있다. 플레이 테스트 후 기획에서 조정한다(에셋 값만 바꾸면 됨):
  - 언약: 맨 위 줄이면 −1 두 개가 격자 밖으로 나간다(+3만 남음).
  - 불씨: 맨 아래 줄이면 −1이 빠진다. 선물: 왼쪽 아래 모서리면 −1 두 개가 빠진다.
  - 수확: −가 없다(설계 규칙 "유물에는 −를 포함"과 다름). 시소: 벽 조건이 −2를 피하는 데 쓰이지 않는다(위치 제약).
- (F18, 결정됨 2026-12-06, 사용자 결정) 드랍 시 유물도 `DropTableSO.RarityWeights`로 등급을 먼저 굴리고 그 등급의 유물 중에서 고른다. 굴린 등급의 유물이 풀에 없으면 유물 전체에서 고르고, 천장은 실제로 나온 유물의 등급으로 센다(희귀 이상 유물이 없어 일반 유물이 나오면 카운터는 계속 오른다).
- 같은 종류의 지원 아이템 중복 적용 제한은 기획서에 없어 "각각 적용"으로 시작한다.
- 효과 목록에 "표식이 닿은 대상" 같은 추가 정보가 팝업(F12)에 필요하면 그때 확장한다.
