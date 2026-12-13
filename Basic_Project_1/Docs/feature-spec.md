# 기능명세서 (목차)

> 시스템별 구체 동작·수치 정의. 챕터별 구현 시 Claude에 **해당 챕터 파일만** 던진다.
> 전체 구조·참조 관계·통신 규칙은 [system-architecture.md](system-architecture.md), 코드 규약은 [convention.md](convention.md).
> 근거 기획: Claude Docs 「인벤토리 퍼즐 × 자동전투 — 시스템 기획서 (프로토타입)」(rev 41). 상태 라벨: **(구현됨) / (뼈대) / (미구현) / (결정 필요)**.

| # | 문서 | 내용 | 담당 시스템 | 기획서 | 기능(F) | 상태 |
|---|------|------|------|------|------|------|
| 01 | [01_grid_model.md](feature-spec/01_grid_model.md) | 격자·아이템 모양·회전·방향 고정 플래그(십자형 대응), `CanPlace/CanReplace`, 스냅샷 복제 | `GridModel`, `ItemShape`, `PlacedItem` | 3장 | F01 | (구현됨) |
| 02 | [02_drag_drop.md](feature-spec/02_drag_drop.md) | 집기·놓기·회전·취소, 미리보기 색(초록/빨강/주황 외곽선), 드래그 중 정보 표시 | `DragDropSystem`, `PlacementPreviewUI` | 5장 | F05, F06 | (구현됨: 교체·창고는 04) |
| 03 | [03_windows_pause.md](feature-spec/03_windows_pause.md) | 창 계층(전투→인벤토리→부속 패널), 패널 상태 복원(일시정지는 제거: 창을 열어도 전투 계속) | `WindowSystem` | 1.1, 4.3, 4.5 | F09 | (구현됨: 대기 패널 제외) |
| 04 | 04_acquire_tray.md | 획득 큐, 자동 배치, 창고(대기 슬롯) 18칸·페이지, 휴지통 없음(처분은 판매) | `InventorySystem`, `AutoPlacer` | 4장 | F10a·F10b | (구현됨) |
| 05 | [05_synergy.md](feature-spec/05_synergy.md) | 계산 순서, 유물 표식(인접)·유물 등급·조건(F18), 지원 아이템, 인원 공식·상한·0명 무기, `SynergyResult` | `SynergyResolver`, `RelicRules` | 6.1~6.2, 7장, 별도 기획 「유물」 | F03, F14, F18 | (구현됨: 빙고 제외) |
| 06 | [06_bingo.md](feature-spec/06_bingo.md) | 18줄 판정, 완성 줄 수별 전체 버프 | `BingoEvaluator`, `BingoRuleSO` | 7.4 | F04 | (구현됨) |
| 07 | [07_squad_unit.md](feature-spec/07_squad_unit.md) | 부대 재구성(스폰·제거·스탯 갱신), 유닛 표시 | `SquadSystem`, `UnitView` | 6.3~6.4, 8.2 | F08 | (일부 구현됨: F08 범위, 부대 패널은 F09) |
| 08 | 08_battle.md | 웨이브 상태 머신, 타깃팅·이동, 공격 방식(대상 수·피해 배율·공속 배율), 피해 계산, 허수아비 | `BattleSystem`, `DamageCalculator`, `EnemyView`, `StatsSystem` | 8장 | F07, F13, F14 | (구현됨: F07·F13·F14의 방향별 공격 방식) |
| 09 | [09_loot.md](feature-spec/09_loot.md) | 4단계 드랍 굴림, 천장·보정, 회수 연출 | `LootSystem`, `DropRoller`, `DropView` | 10장 | F11 | (구현됨) |
| 10 | [10_popup_highlight.md](feature-spec/10_popup_highlight.md) | 아이템 팝업(효과 출처 줄 단위), 격자·유닛·부대 패널 3자 강조, 빙고 완성 연출, 버프 피해 색 (토스트는 F10a) | `PopupSystem`, `HighlightSystem` | 1.1, 4.4, 5.6, 6.4 | F12 | (구현됨) |
| 11 | [11_data_so.md](feature-spec/11_data_so.md) | SO 필드 정의(직업, 공격 방식, 아이템, 적, 드랍, 웨이브, 빙고, 전역 수치) | Data | 9장 | F02 | (일부 구현됨: F02·F04·F05·F07 범위) |
| 12 | [12_item_generation_rarity.md](feature-spec/12_item_generation_rarity.md) | 아이템 개체(`ItemInstance`), 세대·성장 곡선, 등급·추가 수치 줄, 치명타, 레벨·경험치 | `InventorySystem`, `GrowthSystem`, `ItemStatCalculator` | 별도 기획 「아이템 세대·등급 설계」 | F15 | (구현됨: 에셋·씬 연결은 사용자) |
| 13 | [13_stage.md](feature-spec/13_stage.md) | 스테이지·판(3웨이브)·30초 제한·실패 시 즉시 재시작·스테이지 이동, 웨이브 보상(골드·경험치·드랍), 오르는 드랍 확률, 스테이지 HUD | `StageSystem`, `GoldSystem`, `StageHudUI`, `GoldUI` | 별도 기획 「스테이지 설계」 | F16 | (구현됨: 밸런스는 F14 필요) |
| 14 | [14_enhance_gold.md](feature-spec/14_enhance_gold.md) | 강화(성공률·재료 등급 보너스·비용·단계당 공격력)·판매가, 우클릭 아이템 메뉴, 강화 창, 드래그로 강화 칸 지정 | `EnhanceSystem`, `ItemMenuSystem`, `EnhanceCalculator`, `EnhanceWindowUI`, `ItemMenuUI` | 별도 기획 「강화·골드 경제」 | F17 | (구현됨) |
| 15 | [15_sfx.md](feature-spec/15_sfx.md) | 효과음: 집기·놓기(재질별)·회전·무효·창고·빙고(피치)·판매·강화·창 토글·버튼 클릭, 볼륨·백그라운드 설정 | `SfxSystem`, `SfxRules`, `SfxLibrarySO` | 별도 요청(F22) | F22 | (구현됨: Play 확인 전) |
| 16 | [16_cell_unlock.md](feature-spec/16_cell_unlock.md) | 잠긴 칸 해금: 유물 조각 비용(50 + 70 × 해금 횟수), 호버 툴팁·해금 팝업(모달)·해금 연출, 저장 제외 | `CellUnlockSystem`, `CellUnlockPopupUI`, `LockedCellHoverSystem` | 별도 요청(F23) | F23 | (구현됨: 프리팹·씬 연결은 사용자, Play 확인 전) |
| 17 | [17_vfx.md](feature-spec/17_vfx.md) | 시각 이펙트: PVFX Foundry 대응표(빙고 완성·빙고 줄 테두리 빛·강화 성공/실패·유닛 소환·드랍·적 처치·보스 등장·스테이지 클리어/실패), 에디터 업스케일 | (미정) | 별도 요청(F24) | F24 | (미구현: 대응표 가안 확정) |

> 챕터 파일은 해당 기능을 구현하기 직전에 만든다. 계산 순서 고정: 기본 스탯 → 방향 → 인원 → 지원 버프 → 빙고 버프 → 최종 스탯.
> 미결 사항 목록은 [system-architecture.md](system-architecture.md) 6절.
