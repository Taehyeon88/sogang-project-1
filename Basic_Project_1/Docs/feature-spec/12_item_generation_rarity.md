# 12. 아이템 세대·등급·레벨 (F15)

> 기획 `기획/아이템 세대·등급 설계` 기준(스테이지·경험치 표는 `기획/스테이지 설계`). 상태: **(구현됨: 코드·테스트. 에셋·씬 연결은 사용자 작업)**

## 개체 모델
- 세대·등급·레벨·경험치는 개체마다 다르므로 SO가 아니라 런타임 `ItemInstance`(`Id`, `Data`, `Generation`, `Rarity`, `Level`, `Exp`)가 가진다.
- 드랍·치트·시작 배치는 `ItemSpec`(획득 요청: `Data`, `Generation`, `Rarity`, `Level`)을 만들고, **ID는 `InventorySystem.Acquire`만 발급**해 `ItemInstance`로 바꾼다. 무기가 아닌 아이템의 `ItemSpec`은 세대를 버린다.
- 격자↔대기 슬롯을 오가도(이동·교체·대기에서 놓기) 같은 개체·ID가 유지된다. `PlacedItem.Item`이 개체이며 `PlacedItem.Data`는 `Item.Data`의 줄임.
- 레벨이 0 이하로 들어오면 세대 시작 레벨(세대 없으면 1).

## 세대 (`GenerationSO`, 세대당 에셋 1개)
`Number`, `StartLevel`, `LevelCap`, `StageMin`, `StageMax`, `BaseAttack`, `LinearCoef`, `QuadCoef`, `ExpToNext`(시작 레벨부터의 레벨업 순서).
- 무기 공격력 = `BaseAttack + LinearCoef × d + QuadCoef × d²`(d = 레벨 − 시작 레벨), 소수에서 반올림(`ItemLevelCurve`).
- 세대가 있는 무기는 **곡선 공격력이 `UnitClassSO.Attack`을 대체**한다(나머지 스탯은 직업 그대로). 세대가 없으면 기존처럼 직업 공격력.
- 2세대 = 220 / 1.5 / 0.3 → 10·15·20·25·30레벨 220·235·265·310·370(역전 표, 테스트로 고정).
- 1세대 곡선은 기획에 식이 없어 **임시 계수** 100 / 4 / 0.79(10레벨 = 200)를 쓴다. (결정 필요: 1세대 곡선)
- 세대 간 역전은 데이터로 저장하지 않고 곡선 계수 + 테스트 기대값(`ItemGrowthTests`)으로 지킨다.
- 세대별 외형: `WeaponItemSO.Variants`(`GenerationVariant` = `Generation`, `Icon`)에서 개체 세대 아이콘을 찾고, 없으면 `ItemDataSO.Icon`(`ItemVisuals`).

## 등급 (`RarityTableSO`, 에셋 1개)
`Entries`(`RarityEntry` = `Rarity`, `UnlockedLines`, `TileColor`). 일반 0줄·흰색 / 희귀 1줄·파랑 / 에픽 2줄·빨강.
- `RarityType`은 규약(확장만)에 따라 `EPIC`을 **추가**했고 `UNCOMMON`·`LEGENDARY`는 쓰지 않는다. 이름: 일반/희귀/에픽(`RarityLookup.GetName`).
- 무기 추가 수치 줄 = `WeaponItemSO.RarityLines`(0번 = 희귀에서 열림, 1번 = 에픽에서 열림). 열린 줄은 **기본 스탯에 먼저** 적용된다(`ItemStatCalculator.GetWeaponBase`): 공격력·공속은 곱(`× (1 + %/100)`), 치명타 확률·피해는 %p 합.
- 지원 아이템 등급 가산 = `SupportItemSO.RarityBuffBonus`(같은 스탯 버프에 %p로 더하고, 없는 스탯이면 새 버프).
- 추가 줄은 레벨에 따라 커지지 않는다. (결정 필요: 기획 "추가 수치도 레벨에 따라 함께 증가"의 식)
- 등급 색은 `RarityTableSO.TileColor` 하나로 격자 타일·배치 미리보기·대기 슬롯·드랍 아이콘·팝업 머리말에 쓴다. 표가 없으면 흰색(격자는 `defaultItemColor`). `ItemDataSO.TintColor`·`Rarity`, `WeaponItemSO.GradeMultiplier`는 제거했다.
- 등급은 추가 수치가 있는 아이템(줄이 있는 무기, 가산이 있는 지원)만 굴린다. 유물·그 외는 항상 일반.

## 치명타
- `UnitClassSO.CritChance`(기본 0%), `CritDamage`(기본 100 = 추가 +100%, 치명타 시 ×2). `UnitStats`·`CombatActor`가 그대로 가진다.
- 피해 = `max(최소 피해, 공격력 × 공격 방식 배율 × 치명타 배율 − 방어력)` — 치명타는 방어력 빼기 전에 곱한다(`DamageCalculator`). `CombatTickResult.IsCrit`. 치명타 숫자 색은 기획에 없어 넣지 않았다.

## 레벨·경험치
- `ItemLeveling.AddExp`: 경험치를 더해 필요량을 채울 때마다 레벨업(여러 단계 가능), 레벨 상한에 닿으면 남은 경험치를 버린다.
- `GrowthSystem`(`SYSTEMS/Core`): `BattleSystem.OnWaveCleared`마다 `InventorySystem.GrantExp(waveClearExp)`. 격자 무기 중 **부대원 1명 이상 + 세대 있음**만 받는다(대기 슬롯·0명 무기 제외). 바뀌면 재계산 → `OnLayoutChanged`.
- 스테이지 시스템이 없어 지급량(`waveClearExp` = 10)과 드랍 세대(`LootSystem.dropGeneration`, `CheatSystem.generation`)는 **인스펙터 임시값**이다. 스테이지별 값은 스테이지 기능에서 연결한다.

## 드랍
굴림 순서는 드랍 여부 → 종류 → 아이템 → 등급. 등급 가중치 `RarityWeights`는 일반·희귀·에픽 3칸(기획 70/25/5). 천장은 굴린 등급 기준(희귀 이상이 나오면 0). 무기에는 `DropContext.Generation`을 붙인다. 자세한 규칙은 [09_loot.md](09_loot.md).

## 팝업
[10_popup_highlight.md](10_popup_highlight.md)의 무기 줄 순서를 이미지 기준으로 바꿨다: `이름 Lv.N · 등급 · 무기` / `N세대 - 무기 · 최대 레벨 N` / `무기 공격력 X` / 열린 추가 줄만(잠긴 줄 숨김) / 직업 / 스탯(공격력·공격 속도·치명타 확률·치명타 피해 `최종(기본)`, 사거리) / `세로 - 방식`, `가로 - 방식`(배치 중이면 현재 방향만 활성, 대기면 둘 다 회색) / 효과 출처(F12 유지) / `부대원 N명 활성화`(대기에선 없음) / 설명.

## 에셋 (F15)
`Datas/Generations/Gen1`·`Gen2`, `Datas/RarityTable`(희귀 색 (0.35, 0.6, 1), 에픽 (1, 0.35, 0.35) — 격자에서 읽히도록 밝게), 무기 5종 `RarityLines`·기수 `RarityBuffBonus`(기획 표), 드랍 테이블 3종 등급 70/25/5·풀 13개, 시작 장비 1세대 일반 검·활·창. 등급 변형 무기(단검·장검·장궁·성검) 에셋은 삭제했다.

## 범위 밖
스테이지 시스템(판·제한 시간·스테이지별 경험치·드랍 세대·세대별 무기 풀), 웨이브 클리어 기반 드랍 확률 증가, 강화·판매·골드.
