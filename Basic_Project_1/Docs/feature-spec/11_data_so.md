# 11. 데이터 SO (F02·F04·F05·F07 범위)

> 기획서 9장 기준. 구조는 [system-architecture.md](../system-architecture.md), 규약은 [convention.md](../convention.md) 9절. 상태: **(일부 구현됨: F02·F04·F05·F07 범위)**

## 범위
- **F02**: `ItemDataSO` 계열, `UnitClassSO`, `AttackModeSO`, 테스트용 에셋.
- **F04에서 추가**: `BingoRuleSO`, `BingoTier`(아래 "빙고" 항목).
- **F05에서 추가**: `StartingLayoutSO`, `StartingPlacement`(아래 "시작 배치" 항목).
- **F07에서 추가**: `EnemyDataSO`, `WaveDataSO`(아래 "적·웨이브" 항목).
- **이후 기능에서 추가**: `EnemyDataSO`·`WaveDataSO`(F07), `DropTableSO`·`EnemyDataSO.Tier/DropTable`(F11, [09_loot.md](09_loot.md)). `GameBalanceSO`는 F00에서 완료(F10a에서 `TrayWarningCount` = 5 추가: 대기 배지를 주황으로 바꾸는 개수. F10b에서 추가한 `DiscardConfirmRarity`는 휴지통 제거로 2026-12-05에 삭제, 같은 날 `TrayCapacity` 7 → 18(창고). F11에서 `CollectDuration` 0.5(드랍 표시가 끝난 뒤 점이 날아가는 시간), 2026-12-13에 `DropShowDuration` 3(드랍 아이콘이 바닥에 머무는 시간) 추가·`WaveDelay`는 5초이며 웨이브 클리어부터 다음 웨이브 시작까지의 전체 시간(표시·회수 포함, [13_stage.md](13_stage.md)), `BossWarningLead` 2(2026-12-13 F24: 보스 웨이브 몇 초 전부터 경고를 띄울지, `WaveDelay` 안에서 셈, [13_stage.md](13_stage.md)), `FailRestartDelay` 2(2026-12-13 F24: 판 실패 뒤 같은 스테이지를 다시 시작하기까지 기다리는 초, [13_stage.md](13_stage.md)), `VfxLibrarySO`·`VfxCue`(2026-12-13 F24, 아래 줄), `WeaponBoostMaxCount` 2, `WeaponBoostMultiplier` 2, `RelicOverWeaponMultiplier` 0.5, `RepeatItemMultiplier` 0.5 추가, 기존 `PityThreshold` 15 사용 시작. F12에서 `PopupDelay` 0.3 추가: 아이템 팝업이 뜨기까지 호버 지연(초, unscaled). F13에서 `StatsHistoryCount` 5 추가: 웨이브 통계 오버레이가 보관하는 최근 기록 수).
- **`VfxLibrarySO`(`Data/VfxLibrary`, F24, 2026-12-13)**: 사건별 `VfxCue` 4개 — `UnitSummon`·`EnemyDeath`·`StageClear`·`StageFail`(비우면 재생 안 함). **`VfxCue`**(`[Serializable]`): `Clip`(`VfxClipSO`)·`Scale`(배율, 기본 1)·`Duration`(초, 0 = 클립 한 번, >0 = 그 시간 재생 후 종료)·`Offset`(월드 오프셋). 재생은 [17장](17_vfx.md).
- SO는 데이터만 가진다(동작 금지). 스프라이트·프리팹은 SO가 참조해 아트 교체에 대비한다.

## Enums
| 이름 | 멤버 | 쓰이는 곳 |
|---|---|---|
| `RarityType` | `COMMON`(일반), `UNCOMMON`(고급, 미사용), `RARE`(희귀), `LEGENDARY`(전설, 미사용), `EPIC`(에픽, F15 추가) | `ItemInstance.Rarity`, `RarityEntry.Rarity` |
| `AttackModeType` | `SINGLE`, `PIERCE`, `SWEEP`, `AREA`, `MULTI_HIT` | `AttackModeSO.Type` |
| `StatType` | `ATTACK`, `MAX_HP`, `DEFENSE`, `ATTACK_SPEED`, `CRIT_CHANCE`, `CRIT_DAMAGE`(F15) | `StatBuff.Stat` |
| `SupportAreaType` | `ADJACENT`, `GLOBAL` | `SupportItemSO.Area` |

## SO 필드
모든 필드는 `[field: SerializeField] public X Prop { get; private set; }`.

### UnitClassSO (직업)
`ClassName`, `BodyColor`(부대 패널 직업색, Spine 몸체에는 흰색과 섞은 연한 틴트로도 곱해 직업을 구분 — 강도는 `UnitView.spineTintStrength` 기본 0.45, 2026-12-12), `Sprite`(선택), `WalkFrames`·`AttackFrames`(Sprite[], 선택, 2026-12-06 임시 애니메이션), `Skeleton`(SkeletonDataAsset, 선택)·`SkeletonScale`(기본 0.6 = 임포트 배율 0.01 적용 뒤 캐릭터 높이 약 1.35 — 다른 직업 스프라이트의 실제 캐릭터 1.32~1.44에 맞춤(2026-12-12), 2026-12-12 — 지정하면 스프라이트 대신 Spine `idle`·`walk`·공격 애니메이션으로 그리고 이동 방향으로 좌우 반전. 공격 애니메이션은 지금 공격 방식의 `SpineAnimation`(없거나 스켈레톤에 없으면 `attack`)이고, 재생 시간은 공격 간격 × 0.9(= 0.9 ÷ 공속)에 맞춰 늘이거나 줄인다(2026-12-12). 검사·창병·궁수·톱잡이(갈고리) 검사·창병·궁수·톱잡이(갈고리)·광전사(쌍도끼) 5직업 사용(2026-12-12, `Art/Units/Spine/<무기>/`, 2세대 검사·창병·궁수는 세대 외형의 검사2·창병2·궁수2), Spine 유닛은 호버 외곽선 없음), `AttackRange`, `Attack`, `MaxHP`, `Defense`, `AttackSpeed`, `MoveSpeed`, `DefaultAttackMode`(AttackModeSO, 무기가 방향별 방식을 정하지 않았을 때 사용), `CritChance`(기본 0, %), `CritDamage`(기본 100 = 치명타 시 추가 +100%)(F15), `AttackMultiplier`(기본 1, 세대 곡선 공격력에 곱하는 무기별 배율).
- 기획서의 `dps`는 SO에서 제외한다(SO는 데이터만). 필요하면 Logic에서 `Attack × AttackSpeed`로 계산한다.

### AttackModeSO (공격 방식)
`DisplayName`, `Type`, `DamageMultiplier`, `AttackSpeedMultiplier`(기본 1), `MaxTargets`(한 번에 맞히는 적 수, 1 = 단일, 0 이하도 1), `UseProjectile`, `ProjectilePrefab`(2026-12-13, 날릴 투사체 프리팹 — 비우면 `ProjectileCreator` 기본 화살, 프리팹마다 풀을 따로 둔다), `ProjectileBones`·`ProjectileSlots`(2026-12-13, 타격 순서별 발사 Spine 뼈·발사 뒤 숨길 슬롯 — 타격 수보다 적으면 마지막 이름, 비우면 `UnitView` 기본 `arrow`. 쌍도끼 `back-axe`·`front-axe` / `backWeapon`·`frontWeapon`), `SpineAnimation`(이 방식으로 공격할 때 재생할 Spine 애니메이션 이름, 2026-12-12), `HitEvents`(2026-12-12, Spine 공격 애니메이션의 타격 이벤트 이름들 — 애니메이션에 있으면 `HitTimeRatio` 대신 이벤트 시점에 타격. 검 세로·가로 `hit`(검사2만 이벤트가 있고 1세대 검사는 비율로 대체), 창 세로·가로 `hit`·활 세로·가로 `shoot`(2026-12-13, 창병2·궁수2만 이벤트가 있고 1세대는 비율로 대체), 쌍도끼 `throw_back`·`throw_front`), `HitTimeRatio`(0~1, 공격 연출 중 피해·발사가 일어나는 시점 비율, 0 = 즉시, 2026-12-12). 전투는 `DamageMultiplier`·`AttackSpeedMultiplier`·`MaxTargets`·`UseProjectile`(켜면 대상마다 화살을 쏘고 닿을 때 피해, [08_battle.md](08_battle.md))을 쓰고 `Type`은 연출용이다. 비행 시간은 `GameBalanceSO.ProjectileFlightTime`(0.35초, 2026-12-05 추가). `Radius`·`Angle`·`HitCount`·`HitInterval`은 2026-12-05에 제거했다(기획 「아이템 설계」 6장: 형태 구분 없음).

### ItemDataSO (추상, 공통)
`Id`, `DisplayName`, `Description`, `Icon`, `RarityIcons`, `ShapeCells`(`List<Vector2Int>`, 회전 0 = 세로 기준). `Icon`은 드랍 연출·강화 창·격자·드래그 미리보기·창고 칸이 쓴다. 격자에 그리려면 회전 0 기준 모양의 사각 영역 전체를 덮는 그림이어야 한다(가로×세로 칸 비율, 빈 칸 투명 — [02_drag_drop.md](02_drag_drop.md) 표시 규칙). `RarityIcons`(`List<RarityIcon>`, 2026-12-06)는 등급별 아이콘이다. `RarityIcon` = `Rarity`, `GridIcon`(격자용, 회전 0 블록 사각 영역 비율), `SlotIcon`(창고·강화 칸·필드 드랍용 정사각형 한 칸 아이콘). 조회 순서는 02장 표시 규칙. 무기 아트는 `Tools/무기 아이콘 굽기`(`WeaponIconBaker`)가 `Art/weaponPNG` 원본에서 구워 연결한다. F15에서 `Rarity`(→ 개체 `ItemInstance.Rarity`)와 `TintColor`(→ 등급 색 `RarityTableSO`)를 제거했다.
- 모양 변환은 호출자가 `new ItemShape(item.ShapeCells)`로 한다.

### WeaponItemSO
`UnitClass`, `VerticalMode`, `HorizontalMode`(AttackModeSO), `OrientationLocked`, `MaxUnits`(무기가 만드는 유닛 수 상한, 창 3·검 4·활 4·갈고리 4·쌍도끼 2), `RarityLines`(`List<StatBuff>`, 0번 = 희귀·1번 = 에픽에서 열림), `Variants`(`List<GenerationVariant>` = `Generation`, `Icon`, `RarityIcons`(2026-12-06, 세대 외형의 등급별 아이콘, 형식은 `ItemDataSO.RarityIcons`와 같다), `Skeleton`(2026-12-12, 이 세대 무기에서 나온 유닛의 Spine 스켈레톤, 비우면 직업 기본 — 지금은 2세대 검 = 검사2 `Spine/검사2/swordsman2`, 2세대 창 = 창병2 `Spine/창2/spearman2`, 2세대 활 = 궁수2 `Spine/활2/archer2`(2026-12-13, 창·활 2세대 외형은 아이콘 없이 스켈레톤만), 조회는 `ItemVisuals.GetSkeleton`)). F15에서 `GradeMultiplier`를 제거했다.
- `OrientationLocked`가 true이면 `VerticalMode` 하나만 사용한다(기획서 3.3, 6.3).

### RelicItemSO
`Markers`(`List<RelicMarker>`). `RelicMarker` = `Offset`(Vector2Int, 유물 기준점 기준, 회전 적용 대상), `Value`(int, ±1~±3). F18: `Rarity`(고정 등급), `Runes`(`List<RelicRune>`: `Sprite`·`Center`(Vector2, 칸 단위, (0,0) = 왼쪽 아래 칸 중심)·`Height`(최대 글자 높이, 칸 높이 배율, 기본 0.69 — 테두리 안에 맞게 더 줄어들거나 눕혀질 수 있음)·`Mirror`, 룬 1~3개), `RotationLocked`, `Placement`(`RelicPlacementType`: `NONE`/`BOTTOM_ROW`), `Condition`(`RelicConditionType`: `NONE`/`TOUCH_WALL`/`AVOID_WALL`/`ISOLATED`), `ExcludeFromBingo`. 규칙은 [05_synergy.md](05_synergy.md).

### SupportItemSO
`Area`(SupportAreaType), `Buffs`(`List<StatBuff>`), `RarityBuffBonus`(`List<StatBuff>`, 등급으로 열리는 버프 가산 %p, F15). `StatBuff` = `Stat`, `Percent`.

### GenerationSO / RarityTableSO (F15)
`GenerationSO` = `Number`, `StartLevel`, `LevelCap`, `BaseAttack`, `LinearCoef`, `QuadCoef`, `ExpToNext`. `RarityTableSO` = `Entries`(`RarityEntry` = `Rarity`, `UnlockedLines`, `TileColor`, `DropBeam`(F24, 바닥 드랍에 재생하는 빛기둥 `VfxClipSO`, 비우면 등급 색 네모)). `VfxClipSO`(F24) = `Frames`, `FrameSeconds`, `Loop`(`Assets/Datas/VFX/`, 시트 임포터가 생성, [17_vfx.md](17_vfx.md)). 규칙은 [12_item_generation_rarity.md](12_item_generation_rarity.md).

### EnhanceRuleSO / 강화 필드 (F17)
`EnhanceRuleSO` = `MaxLevel`, `SuccessRates`(`DataSystem.EnhanceRule`). `GenerationSO`에 `EnhanceCosts`, `EnhanceAttackPercent`, `SellPrices`(`SellPriceRow` = `Rarity`, `Prices`), `RarityEntry`에 `EnhanceBonus`를 더했다. 규칙은 [14_enhance_gold.md](14_enhance_gold.md).

### BingoRuleSO / BingoTier (F04)
`BingoTier` = `Lines`, `Buffs`(`List<StatBuff>`). `BingoRuleSO` = `Tiers`, `ExtraLineBuffs`(마지막 단계 줄 수를 넘는 줄 하나당 추가). 자세한 규칙은 [06_bingo.md](06_bingo.md).

### StartingLayoutSO / StartingPlacement (F05)
`StartingLayoutSO` = `Placements`(`List<StartingPlacement>`). `StartingPlacement` = `Item`(ItemDataSO), `Position`, `Rotation`, `Generation`, `Rarity`(F15, 레벨 = 세대 시작 레벨). `InventorySystem`이 시작 시 적용한다. 자세한 내용은 [02_drag_drop.md](02_drag_drop.md).

### EnemyDataSO / StageSO (F07, F16)
`EnemyDataSO` = `Tier`(`NORMAL/ELITE/BOSS`, `BOSS`는 웨이브 시작 전 보스 경고에 쓴다 — F24), `DisplayName`, `Sprite`(F16에서 `DropTable`·`MaxHP`·`Defense` 제거). `StageSO` = `Number`, `DropGeneration`, `DropTable`, `DropChanceBonus`(스테이지가 드랍 테이블 기본 확률에 더하는 값 0~1), `GroundSprite`(전투 바닥, 2026-12-13), `WaveGold`, `WaveExp`, `Waves`(`WaveSpec` = `Enemy`, `Count`, `MaxHP`, `Defense`) — [13_stage.md](13_stage.md). `DropTableSO` = `DropChance`, `ChanceIncrease`(F16), `Rolls`, `CategoryWeights`(무기·유물·지원), `RarityWeights`(F15부터 일반·희귀·에픽 3칸), `Pool`(`DropPoolEntry`: `Item`, `Weight`). `WaveDataSO`는 F16에서 삭제(`SpawnSpacing`은 `GameBalanceSO`로). 자세한 내용은 [08_battle.md](08_battle.md).

## 테스트용 에셋 (`Assets/Datas/`, 임시 수치)
| 경로 | 내용 |
|---|---|
| `AttackModes/*` 9개 (기획 「아이템 설계」 6장) | 이름 / 대상 수 / 피해 배율 / 공속 배율. 창: `SpearThrust` 찌르기 1 / 1.0 / 1(세로), `SpearPierce` 관통 2 / 0.7 / 1(가로) · 검: `SweepSlash` 부채꼴 3 / 0.6 / 1(세로), `SingleStrike` 베기 1 / 1.0 / 1(가로) · 활: `PierceArrow` 관통 화살 2 / 0.7 / 1(세로), `SingleSnipe` 저격 1 / 1.1 / 0.9(가로) · 톱: `SawSpin` 올려치기 1 / 0.8 / 1(세로, 2026-12-12 회전톱 3 / 0.6에서 변경), `SawSmash` 내려찍기 1 / 1.5 / 0.6(가로) · 쌍도끼: `AxeCleave` 2 / 0.8 / 1(방향 고정, 2026-12-13부터 도끼를 던지는 투사체 공격). 쌍도끼 방식 이름은 기획에 없어 임시로 "양날 베기"를 넣었다 (결정 필요) |
| `Units/Archer` | 기획서 9.1 예시: 공격력 12, 체력 80, 방어력 5, 사거리 6, 이속 2.5. 공속·치명타·공격력 배율은 아래 행 |
| `Units/*` 공통 (기획 「아이템 설계」 5장) | 공격력 배율 / 공속 / 치명타 확률 / `CritDamage`: 창병 1.18 / 0.77 / 5 / 50 · 검사 1.0 / 1.0 / 5 / 50 · 궁수 0.82 / 1.3 / 5 / 50 · 톱잡이 0.51 / 2.0 / 20 / 50 · 광전사 0.94 / 0.88 / 15 / 120 |
| `Units/Swordsman` | 임시: 공격력 15, 체력 120, 방어력 8, 공속 1.0, 사거리 1.0(2026-12-06 1.5 → 1.0, 근접 붙이기), 이속 3 |
| `Units/Spearman` (창병), `Berserker` (광전사), `Sawyer` (톱잡이) | **임시 제안 수치**(이름·수치 모두 자유롭게 조정): 창병 공격 14·체력 100·방어 6·공속 0.77·사거리 1.4(2026-12-06 3.0 → 1.4)·이속 2.8·청록·기본 `SingleStrike` / 광전사 18·110·4·0.88·3.5(2026-12-06 1.2 → 0.9, 2026-12-13 0.9 → 3.5 — 도끼를 던지는 원거리, 창병 1.4와 궁수 6 사이)·3.2·주홍·`SweepSlash` / 톱잡이 8·130·7·2.0·0.9(2026-12-06 1.0 → 0.9)·2.8·보랏빛 회색·`SingleStrike`. 스프라이트는 임시 픽셀아트(`Art/Units/<직업>/`, 걷기·공격 프레임) |
| `Items/Sword`, `Items/Bow` | 무기. 사용자가 에디터에서 모양을 바꿨다: 검 7칸 十자(가로 3 × 세로 5), 활 7칸 C자(2 × 5) |
| `Items/Spear` (1×5), `Items/DualAxes` (십자 5칸, 3×3), `Items/Saw` (계단 6칸, 4×3) | 사용자가 추가한 일반 등급 무기(`WeaponItemSO`). 각각 창병·광전사·톱잡이를 직업으로 가진다. `Saw`의 표시 이름은 아트에 맞춰 2026-12-06 "갈고리"로 바꿨다(Id·직업·공격 방식 이름은 그대로). 방향별 공격 방식은 위 `AttackModes` 행. 쌍도끼는 `OrientationLocked` |
| `Items/Relic*` 15종 (F18) | 기획 「유물」 시안. 기존 RelicSpark·Focus·Nurture는 GUID를 유지한 채 Ember·Ice·Gift로 이름과 내용을 바꿨고 Bounty는 내용만 바꿨다. 드랍 풀 `DropGen1/2`에 모두 가중치 1로 들어 있다. 좌표 (x,y), 기준점 (0,0) = 왼쪽 아래 칸. 얼음·선물·무지개·울타리·내기 모양·표식은 2026-12-05 노션 시안 갱신을 따랐다. 석판 스프라이트(`Icon`)는 같은 모양끼리 `Art/Relics/RelicShape_*.png` 하나를 함께 쓴다(`Tools/유물 석판 굽기`).<br>일반: 불씨 Ember `(0,0)(0,1)` / (0,2)+1 (0,−1)−1 · 얼음 Ice L자 `(0,0)(1,0)(0,1)` / (0,2)+1 (−1,1)−1 (2,0)−1 (1,−1)+1 · 선물 Gift ㄱ자 `(1,0)(0,1)(1,1)` / (−1,2)−1 (2,2)+1 (−1,0)+1 (2,−1)−1, 빙고 제외 · 여정 Journey `(0,0)(1,0)` / (1,1)+1 (2,0)+1 (−1,0)−1, 벽 금지 · 수확 Harvest 가로 3칸 / (1,1)+1 (1,−1)+1, 회전 불가 · 시소 Seesaw `(0,0)(1,0)` / (0,1)−2 (1,1)+2, 벽 필수<br>희귀: 시련 Ordeal 세로 2칸 / 오른쪽 −1 두 칸·왼쪽 +1 두 칸, 벽 금지 · 무지개 Rainbow ∩자 5칸 `(0,0)(2,0)(0,1)(1,1)(2,1)` / 위 +−+ · 홈 (1,0)+1 · 아래 양끝 −1 · 울타리 Fence U자 5칸 `(0,0)(1,0)(2,0)(0,1)(2,1)` / (0,2)(2,2)+1 · 아래 −1 세 칸, 벽 금지 · 뿌리 Root 세로 2칸 / (0,2)+1 (±1,1)−1 (±1,0)+1, 회전 불가·맨 아래 줄 · 내기 Wager ㅗ자 4칸 `(0,0)(1,0)(2,0)(1,1)` / (1,2)(1,3)+1 (0,1)(2,1)(1,−1)−1 · 정오 Noon 세로 2칸 / 위아래 거리 1·2에 −1 네 개, 양옆 +1 네 개<br>에픽: 사냥 Hunt 세로 3칸 / (0,3)(0,4)(±1,2)+1 (±1,1)(0,−1)−1, 주변 8칸 고립 · 풍요 Bounty 2×2 / 위·오른쪽 +1 네 개, 아래·왼쪽 −1 네 개, 벽 금지 · 언약 Covenant U자 5칸 / 홈 (1,1)+3, (0,2)(2,2)−1 |
| `Items/SupportBanner` (6칸, 2×4) | 지원 "기수". `ADJACENT`, 공격력 +15%, 공속 +10% (기획서 7.3). 모양은 사용자가 6칸으로 바꿨다 |
| `Enemies/Scarecrow` | 허수아비 외형·등급(체력·방어력은 F16부터 `Stages/Stage1~5`의 `WaveSpec`) |
| `Waves/TestWave` | 허수아비 3개, 간격 1.2 |
| `StartingLayout` | 시작 장비(F15, 기획): 1세대 일반 검 `(0,0)`·활 `(2,1)`·창 `(5,1)`. 잠긴 칸은 2026-12-05에 제거. 이전 임시 배치: 검 2개(세로·가로), 활 `(2,1)`, 유물 양육 `(4,0)`, 기수 `(4,2)`. 아이템 모양이 바뀔 때 충돌하지 않게 활·기수 위치를 옮겼다(회귀 테스트 `DataSoTests.시작_배치는_충돌_없이_모두_적용되고_활은_유닛을_만든다`) |
| `BingoRule` | 기획서 7.4 초안: 1줄 공격력 5%, 2줄 10%, 3줄 15%·공속 5%, 4줄 20%·공속 10%, 초과 줄당 공격력 5% |

- 아이콘·스프라이트는 비워 둔다(임시 에셋 방침). 유물 15종만 석판 아이콘이 연결돼 있다.
- 궁수 공격력은 기획서 시너지 예시(12 × 1.25 = 15) 재현을 위해 12로 고정한다.

## 미결·후속
- `PlacedItem`에 아이템 SO 참조를 붙이는 작업은 F03에서 한다.
- 사거리·이동 속도 등 `StatType` 확장은 해당 스탯을 버프하는 기능이 생길 때 추가한다.
