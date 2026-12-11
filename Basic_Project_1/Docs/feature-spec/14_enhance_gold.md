# 14. 강화·판매 (F17)

> 기획 `기획/강화·골드 경제` 기준. 상태: **(구현됨: 코드·테스트·에셋·씬 연결)**

## 데이터
| 위치 | 필드 | 값(기획 표) |
|---|---|---|
| `EnhanceRuleSO`(`Datas/EnhanceRule`, `DataSystem.EnhanceRule`) | `MaxLevel`, `SuccessRates`(0번 = +0→+1, %) | 9 / 100·95·90·80·70·55·40·30·20 |
| `RarityEntry.EnhanceBonus`(%p) | 재료 등급 보너스 | 일반 0 / 희귀 10 / 에픽 25 |
| `GenerationSO.EnhanceCosts` | 다음 단계 비용(0번 = +0→+1) | 1세대 10·20·35·50·70·95·120·150·185, 2세대 = ×3 |
| `GenerationSO.EnhanceAttackPercent` | 단계당 공격력 % | 3.3 (두 세대 같음) |
| `GenerationSO.SellPrices`(`SellPriceRow` = `Rarity`, `Prices` +0~+9) | 판매가 | 1세대 일반 15·20·25·35·50·70·100·135·180·235, 희귀 = 일반 + 45, 에픽 = 일반 + 185, 2세대 = ×3 |
| `RarityEntry.DismantleFragments` | 유물 분해 시 얻는 조각 수(0 = 분해 불가) | 일반 10 / 희귀 30 / 에픽 100, 고급·전설은 행이 없어 0 |
| `ItemInstance.EnhanceLevel` | 개체 강화 단계 | `EnhanceSystem`만 바꾼다 |

- 승인안과의 차이: 단계당 공격력 %를 `EnhanceRuleSO`가 아니라 **`GenerationSO.EnhanceAttackPercent`**에 뒀다. 공격력 계산(`ItemStatCalculator`)이 개체의 세대만 보고 끝나도록 해서 `LayoutCalculator`·`SynergyResolver`·`DragSession`에 규칙 SO를 새로 넘기지 않기 위해서다. 값은 두 세대 모두 3.3(에셋 테스트로 고정).

## 계산 (`EnhanceCalculator`, 순수 함수)
- 강화 가능 = **세대가 있는 무기**(`CanEnhance`). 유물·지원·세대 없는 무기는 강화 불가.
- 판매 가능 = 세대가 있는 무기 + **유물·지원**. 유물·지원은 세대·강화가 없어 등급별 고정값(`RarityEntry.SellPrice`: 일반 30 / 희귀 120 / 에픽 400)으로 판다(`TryGetSellPrice(item, rarityTable, out price)`). 세대 없는 무기는 판매 불가.
- 분해 가능 = **유물만**(`TryGetDismantleFragments(item, rarityTable, out amount)`). 조각 수는 유물 등급으로 `RarityEntry.DismantleFragments`에서 읽고 0이면 분해 불가. 무기·지원은 분해 불가.
- 성공률 = 단계 기본 확률 + 재료 등급 보너스, 최대 100(`EnhanceChance`). 재료가 없으면 보너스 0. 실패 누적 보정 없음.
- 검사(`EnhanceCheckType`) 순서: `NO_TARGET` → `NOT_ENHANCEABLE` → `MAX_LEVEL` → `NO_MATERIAL` → `SAME_ITEM` → `MATERIAL_MISMATCH`(같은 아이템 SO·같은 세대가 아님) → `NOT_ENOUGH_GOLD` → `OK`. 재료의 등급·레벨·강화 단계는 검사에 영향이 없다.
- 판정 `Roll(chance, rng)`: `rng() × 100 < 성공률`.
- 강화 효과: 곡선 공격력(무기 배율 포함, 반올림) × (1 + 단계 × 3.3 / 100) — **단순 합산**, 등급 추가 줄보다 먼저 곱한다(`ItemStatCalculator.GetWeaponAttack`). 1세대 에픽 10레벨 +9 ≈ 337, 2세대 일반 30레벨 +9 ≈ 480, 같은 레벨 일반 +9 < 에픽 +0.
- 무기 판매가는 세대·등급·강화 단계로 정해지고 **레벨과 무관**하다.

## 시스템
- `EnhanceSystem`(`SYSTEMS/Core`): 강화 창 상태(`IsOpen`, `Target`, `Material`) 소유.
  - `TryEnhance`: 검사 `OK` → `GoldSystem.TrySpend(비용)` → 재료 `InventorySystem.Remove` → 판정 → 성공이면 단계 +1 후 `InventorySystem.NotifyItemChanged`(격자 재계산 + 대기 표시 갱신). 실패해도 골드·재료는 돌려주지 않는다. 재료 칸은 비우고 대상은 유지한다.
  - `RequestSell(item)`: 판매가를 보여 주는 확인 팝업(`ConfirmPopupUI`, 모든 판매에 확인) → `Remove` → `GoldSystem.Add`. 처분은 판매·분해뿐이다(휴지통·`OnItemDiscarded`는 2026-12-05 제거).
  - `RequestDismantle(item)`: 얻을 조각 수를 보여 주는 확인 팝업 → `Remove` → `FragmentSystem.Add` → `OnDismantled(item, amount)`. 골드는 지급하지 않는다.
  - 대상·재료가 다른 경로(교체·판매)로 인벤토리에서 사라지면 칸을 비운다. 인벤토리 창이 닫히면 강화 창도 닫힌다.
  - 이벤트: `OnStateChanged`, `OnEnhanced(item, success)`, `OnSold(item, price)`.
- `ItemMenuSystem`(`INTERACTIONS`): 인벤토리 창에서 격자·대기 아이템 **우클릭** → 커서 위치에 `ItemMenuUI`(`강화`·`판매 (가격G)`·`분해 (+N조각)`). 강화 불가(유물·지원·세대 없음·+9)·판매 불가(세대 없는 무기)·분해 불가(유물이 아니거나 조각 0) 항목은 회색. 메뉴 밖 클릭·우클릭·Esc·창 닫힘·아이템이 사라지면 닫힌다. 열려 있는 동안 `HighlightSystem.Suppress`로 호버를 막고, `DragDropSystem`은 입력을 읽지 않는다. 강화 창 위에서는 열리지 않는다.
- `DragDropSystem`: 드롭 대상 `ENHANCE_TARGET`/`ENHANCE_MATERIAL`(enum 확장). 강화 창 칸에 놓으면 아이템은 제자리에 두고 `SetTarget`/`SetMaterial`만 요청한다. 강화 불가 아이템은 빨강(무효). 강화 창 위에서 누르면 집지 않는다.
- `WindowSystem` Esc 순서: 확인 팝업 → 드래그 → 아이템 메뉴 → 강화 창 → 인벤토리 창.
- `GoldSystem.TrySpend(int)`: 모자라면 false, 쓰면 `OnGoldChanged`.
- `FragmentSystem`(`SYSTEMS/Core`): 보유 유물 조각 `Fragments`, `Add(int)`(0 이하 무시), `OnFragmentsChanged(int)`. 골드처럼 실행 중에만 유지(저장 없음). 소비처는 칸 해금(F23, [16장](16_cell_unlock.md))이며 `TrySpend(int)`로 차감한다(모자라면 false).
- `ToastSystem`: `강화 성공 활 +7` / `강화 실패 — 재료와 골드가 소모되었습니다` / `판매 +35골드` / `분해 +30조각`.

## UI
- `EnhanceWindowUI`(`Canvas/EnhanceWindow`, 390×740, 부대 패널 자리 위): 기획 6장 이미지 레이아웃. 내용은 코드로 만든다(`UiBuilder`). 루트는 켜 둔 채 안쪽 `Panel`만 켜고 끈다(이벤트 구독 유지).
  - 머리줄 `강화` + `X`
  - 대상 칸 `+` 재료 칸(테두리 = 등급 색, 아이콘 = `ItemVisuals.GetSlotIcon`(한 칸용, 2026-12-06), 아이콘이 없으면 칸 안에 `활 +6`), 칸 아래 `대상`/`재료` 글자, 칸 우클릭으로 비우기
  - 가운데 제목 `활 +6 → +7`(+9면 `활 +9 (최대 강화)`)
  - 구분선 / `기본 확률 … 40%`, `에픽 재료 … +25%p`(초록 #5F9A4C) — 이름 왼쪽·값 오른쪽 / 구분선 / **`성공률 … 65%`**(크게, 값 바랜 청동 #A08658 (2026-12-06 다크 UI 리스킨), 이전 노랑)
  - 비용 상자 `비용 … ● 120`: 골드가 모자라면 숫자 빨강, 강화 버튼은 검사 `OK`일 때만 활성(불가 사유 줄은 두지 않는다. 예외: 검사가 `MATERIAL_MISMATCH`일 때만 강화 버튼 아래 `MaterialWarning`(배경 없음)에 빨간 글자로 `재료는 세대와 종류가 같은 무기여야 합니다`(`EnhanceMessages.MaterialMismatch`) — 사용자 요청 2026-12-06)
  - 큰 `강화` 버튼: 핏빛 결정 버튼(`UiButtonBlood`, 라벨 #D8C8B0) (2026-12-06 다크 UI 리스킨), 이전 금색(창 안 판매 버튼은 두지 않는다. 판매는 우클릭 메뉴 `ItemMenuUI`로만)
- `FragmentUI`(`GoldText` 왼쪽, `InventoryWindowUI` 안): 조각 아이콘(`Art/UI/RelicFragment.png`, 임시 에셋 — 아트 교체 시 프리팹 `Image`의 스프라이트만 갈아끼움) + 개수 글자.
- `ItemMenuUI`(`Canvas/ItemMenu`): 기획 6장 두 번째 이미지 같은 목록형. 배경 없는 글자 줄(`강화`, `판매 (35G)`, `분해 (+30조각)`), 마우스를 올리면 줄이 밝아지고 막힌 줄은 회색.
- 격자·대기 칸 라벨과 팝업 제목에 `+N`(`ItemVisuals.GetLabel`, 0이면 생략).

## 검증
- EditMode: `EnhanceCalculatorTests`, `EnhanceAssetTests`, `EnhanceSystemTests`, `ItemMenuSystemTests`.
- Play(코드 호출, 스크린샷): 기획 이미지와 같은 배치로 `활 +6 → +7`·`40%`·`에픽 재료 +25%p`·`65%`·빨간 비용 120·`골드가 부족합니다`가 표시됐다. 강화 창이 열리고 에픽 재료 보너스·성공률·비용이 표시됐고, 강화 → `활 +1` 라벨·`강화 성공 활 +1` 토스트·골드 100 → 90, 우클릭 메뉴 `강화`·`판매 (20G)` 표시 확인. 실제 마우스 우클릭·드래그로 칸에 놓기는 눈으로 확인하지 못했다.

## 결정 필요
- 강화 결과 연출·사운드(지금은 토스트만).

## 결정됨
- 유물 분해(2026-12-12, 사용자 요청): 우클릭 메뉴 `분해`로 유물을 조각으로 바꾼다. 조각 수는 SO(`RarityEntry.DismantleFragments`) 값 — 일반 10 / 희귀 30 / 에픽 100, 고급·전설은 0(분해 불가, 나중에 SO에서 채움). 조각 보유는 골드와 같이 실행 중에만 유지(세이브 시스템은 별도 기능). 분해에도 확인 팝업을 쓴다.
- 강화 창 위치(2026-12-06): 강화 창이 부대 패널 자리를 덮고, 열려 있는 동안 부대 패널은 숨긴다(`WindowSystem`이 `EnhanceSystem.OnStateChanged`로 갱신, `SquadOpen` 값은 보존하고 강화 창이 닫히면 복원).
- 화폐 표기(2026-12-06): 화폐 단위는 골드. 키워드로 말할 때는 `골드`(예: `골드가 부족합니다`), 실제 가격 숫자에는 `G`를 붙인다(`판매 (20G)`, 확인 팝업 `활을 20G에 팔까요?`, 토스트 `판매 +20G`).
- 확인 팝업 중 우클릭(2026-12-06): 판매 확인 팝업이 떠 있는 동안 우클릭은 아무것도 하지 않는다(아이템 메뉴는 `HighlightSystem.CanHover`로, 강화 창 칸 비우기는 `EnhanceSystem.IsConfirmOpen`으로 막음).
