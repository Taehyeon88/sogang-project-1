# 12. 아이템 세대·등급·레벨 (F15)

> 기획 `기획/아이템 세대·등급 설계` 기준(스테이지·경험치 표는 `기획/스테이지 설계`). 상태: **(구현됨: 코드·테스트. 에셋·씬 연결은 사용자 작업)**

## 개체 모델
- 세대·등급·레벨·경험치는 개체마다 다르므로 SO가 아니라 런타임 `ItemInstance`(`Id`, `Data`, `Generation`, `Rarity`, `Level`, `Exp`)가 가진다.
- 드랍·치트·시작 배치는 `ItemSpec`(획득 요청: `Data`, `Generation`, `Rarity`, `Level`)을 만들고, **ID는 `InventorySystem.Acquire`만 발급**해 `ItemInstance`로 바꾼다. 무기가 아닌 아이템의 `ItemSpec`은 세대를 버린다.
- 격자↔대기 슬롯을 오가도(이동·교체·대기에서 놓기) 같은 개체·ID가 유지된다. `PlacedItem.Item`이 개체이며 `PlacedItem.Data`는 `Item.Data`의 줄임.
- 레벨이 0 이하로 들어오면 세대 시작 레벨(세대 없으면 1).

## 세대 (`GenerationSO`, 세대당 에셋 1개)
`Number`, `StartLevel`, `LevelCap`, `BaseAttack`, `LinearCoef`, `QuadCoef`, `ExpToNext`(시작 레벨부터의 레벨업 순서).
- 무기 공격력 = `(BaseAttack + LinearCoef × d + QuadCoef × d²) × UnitClassSO.AttackMultiplier`(d = 레벨 − 시작 레벨), 소수에서 반올림(`ItemLevelCurve`). 곡선 값은 검 기준이고 무기 배율은 창 1.18 / 검 1.0 / 활 0.82 / 갈고리 0.51 / 쌍도끼 0.94(기획 「아이템 설계」 5장, 레벨별 표는 `StageAssetTests`로 고정).
- 세대가 있는 무기는 **곡선 공격력이 `UnitClassSO.Attack`을 대체**한다(나머지 스탯은 직업 그대로). 세대가 없으면 기존처럼 직업 공격력.
- 2세대 = 220 / 1.5 / 0.3 → 10·15·20·25·30레벨 220·235·265·310·370(역전 표, 테스트로 고정).
- 1세대 = 100 / 2.11 / 1 (10레벨 = 200, 기획 「아이템 설계」 5장).
- 세대 간 역전은 데이터로 저장하지 않고 곡선 계수 + 테스트 기대값(`ItemGrowthTests`)으로 지킨다.
- 세대별 외형: `WeaponItemSO.Variants`(`GenerationVariant` = `Generation`, `Icon`)에서 개체 세대 아이콘을 찾고, 없으면 `ItemDataSO.Icon`(`ItemVisuals`). 등급별 아이콘(`RarityIcons`)과 격자용·한 칸용 구분은 [02_drag_drop.md](02_drag_drop.md) 표시 규칙(2026-12-06).

## 등급 (`RarityTableSO`, 에셋 1개)
`Entries`(`RarityEntry` = `Rarity`, `UnlockedLines`, `TileColor`, `EnhanceBonus`, `SellPrice`). 일반 0줄·양피지색 / 희귀 1줄·바랜 청색 / 에픽 2줄·핏빛 빨강. `SellPrice`는 유물·지원 판매가(30 / 120 / 400, [14장](14_enhance_gold.md)). `DismantleFragments`는 유물 분해 조각 수(10 / 30 / 100, 14장).
- `RarityType`은 규약(확장만)에 따라 `EPIC`을 **추가**했고 `UNCOMMON`·`LEGENDARY`는 쓰지 않는다. 이름: 일반/희귀/에픽(`RarityLookup.GetName`).
- 무기 추가 수치 줄 = `WeaponItemSO.RarityLines`(0번 = 희귀에서 열림, 1번 = 에픽에서 열림). 열린 줄은 표시용 기본 스탯(`ItemStatCalculator.GetWeaponBase`)에 적용되고, 최종 스탯에서는 지원·빙고 %와 **더해서 한 번만** 곱한다([05장](05_synergy.md)). 치명타 확률·피해는 %p 합.
- 지원 아이템 등급 가산 = `SupportItemSO.RarityBuffBonus`(같은 스탯 버프에 %p로 더하고, 없는 스탯이면 새 버프).
- 추가 줄은 레벨에 따라 커지지 않는다. (결정 필요: 기획 "추가 수치도 레벨에 따라 함께 증가"의 식)
- 등급 색은 `RarityTableSO.TileColor` 하나로 격자 타일·배치 미리보기·대기 슬롯·드랍 아이콘·팝업 머리말·토스트 이름·강화 칸 테두리에 쓴다. 단 아이콘이 있는 아이템(현재 전부)은 격자·창고 칸을 칠하지 않고 아이콘만 그린다(2026-12-06 확인). 표가 없으면 흰색(격자는 `defaultItemColor`). `ItemDataSO.TintColor`·`Rarity`, `WeaponItemSO.GradeMultiplier`는 제거했다.
- 등급은 추가 수치가 있는 아이템(줄이 있는 무기, 가산이 있는 지원)만 굴린다. 그 외는 일반. **유물은 F18부터 굴리지 않고 `RelicItemSO.Rarity`에 고정된 등급**을 쓴다(`ItemInstance`가 SO 등급으로 덮어씀). 천장(pity)은 굴린 등급만 세므로 유물은 등급과 관계없이 일반으로 센다.

## 치명타
- `UnitClassSO.CritChance`(기본 0%), `CritDamage`(기본 100 = 추가 +100%, 치명타 시 ×2). `UnitStats`·`CombatActor`가 그대로 가진다.
- 무기별 고정 값(기획 「아이템 설계」 5장): 치명타 확률 창·검·활 5% / 갈고리 20% / 쌍도끼 15%. 기획의 치명타 피해 150%(쌍도끼 220%)는 총 배율이므로 `CritDamage`에는 50(쌍도끼 120)을 넣는다. 공격 속도는 창 0.77 / 검 1.0 / 활 1.3 / 갈고리 2.0 / 쌍도끼 0.88.
- 피해 = `max(최소 피해, 공격력 × 공격 방식 배율 × 치명타 배율 − 방어력)` — 치명타는 방어력 빼기 전에 곱한다(`DamageCalculator`). `CombatTickResult.IsCrit`. 치명타 숫자 색은 기획에 없어 넣지 않았다.

## 레벨·경험치
- `ItemLeveling.AddExp`: 경험치를 더해 필요량을 채울 때마다 레벨업(여러 단계 가능), 레벨 상한에 닿으면 남은 경험치를 버린다.
- `GrowthSystem`(`SYSTEMS/Core`): `BattleSystem.OnWaveCleared`마다 `InventorySystem.GrantExp(waveClearExp)`. 격자 무기 중 **부대원 1명 이상 + 세대 있음**만 받는다(대기 슬롯·0명 무기 제외). 바뀌면 재계산 → `OnLayoutChanged`.
- F16에서 연결: 지급량은 `StageSO.WaveExp`, 드랍 세대는 `StageSO.DropGeneration`(스테이지 ↔ 세대 기준이 여기 하나라 `StageMin/StageMax`는 삭제). `CheatSystem.generation`만 인스펙터 값으로 남는다.

## 드랍
굴림 순서는 드랍 여부 → 종류 → 아이템 → 등급. 등급 가중치 `RarityWeights`는 일반·희귀·에픽 3칸(기획 70/25/5). 천장은 굴린 등급 기준(희귀 이상이 나오면 0). 무기에는 `DropContext.Generation`을 붙인다. 자세한 규칙은 [09_loot.md](09_loot.md).

## 팝업
기획 이미지 레이아웃(글자 크기 계층, 이름↔등급·세대↔최대 레벨 좌우 정렬, 스탯 값 열, 구역 사이 빈 줄, 숫자만 색칠, 반투명 설명)으로 바꿨다. 버프 출처 줄과 직업 줄은 없앴다. 자세한 줄 순서는 [10_popup_highlight.md](10_popup_highlight.md).

## 에셋 (F15)
`Datas/Generations/Gen1`·`Gen2`, `Datas/RarityTable`(일반 #B8B0A2, 희귀 #6F8FB3, 에픽 #B83A3A — 2026-12-06 다크 UI 리스킨에서 검정 바탕에 맞춰 톤 다운. 드랍 아이콘 색도 같이 바뀜), 무기 5종 `RarityLines`·기수 `RarityBuffBonus`(기획 표), 드랍 테이블 3종 등급 70/25/5·풀 13개, 시작 장비 1세대 일반 검·활·창. 등급 변형 무기(단검·장검·장궁·성검) 에셋은 삭제했다.

## 범위 밖
강화·판매·골드 소비는 F17 [14_enhance_gold.md](14_enhance_gold.md)에서 구현. (스테이지·판·웨이브 보상·오르는 드랍 확률은 F16 [13_stage.md](13_stage.md)에서 구현)
