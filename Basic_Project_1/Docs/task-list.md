# 개발 작업 목록 (task-list.md)

> 전체를 한 번에 만들지 않는다. **기능(F) 하나를 골라 → 그 기능만 계획 → 개발 → 검증 → 다음 기능** 순으로 진행한다.
> 구조·참조 관계는 [system-architecture.md](system-architecture.md), 챕터 명세는 [feature-spec.md](feature-spec.md).
> 상태: (미착수) / (계획 중) / (개발 중) / (완료)

## 기능 백로그

| F | 기능 | 포함 | 선행 | 챕터 | 완료 기준 | 상태 |
|---|---|---|---|---|---|---|
| F00 | 기반 | `Singleton<T>`, Enums, `GameBalanceSO`, asmdef(Logic/Tests) | — | — | 컴파일 에러 0 | (완료) |
| F01 | 격자 모델 | `ItemShape`, `GridModel`(`CanPlace/CanReplace/Place/Remove`, 스냅샷), `PlacedItem` | F00 | 01 | EditMode 테스트(회전 정규화, 경계, 교체, 복제) | (완료) |
| F02 | 아이템·직업 데이터 | `ItemDataSO` 계열, `UnitClassSO`, `AttackModeSO`, 테스트용 에셋 | F00 | 11 | SO 에셋 생성 가능, 필드 확인 | (완료) |
| F03 | 시너지 계산 | `SynergyResolver`, `SynergyResult`(효과 목록 포함), 인원 공식·상한·0명 | F01, F02 | 05 | 기획서 예시 재현 테스트(활 +2→3명, 톱 합0→1명, 12×1.25=15) | (완료) |
| F04 | 빙고 | `BingoEvaluator`, `BingoRuleSO`, 시너지 합류 | F03 | 06 | 18줄 판정·줄 수별 버프 테스트 | (완료) |
| F05 | 격자 화면 | `GridUI`, 아이템 표시 | F01, F02 | 02(일부) | 씬에서 격자와 아이템 확인 | (완료) |
| F06 | 드래그 앤 드롭 | `DragDropSystem`, `PlacementPreviewUI`, `InventorySystem`(배치·교체·`OnLayoutChanged`), 회전·취소 | F03, F05 | 02 | 초록/빨강 미리보기, 놓기 확정, 인원 변화량 표시 | (완료: 교체·대기·휴지통은 F10b에서 추가) |
| F07 | 전투 최소판 | `DamageCalculator`, `UnitView`, `EnemyView`, `BattleSystem`(허수아비 고정 3개, 타깃팅·이동·단일 공격) | F02 | 08 | 유닛이 허수아비를 쓰러뜨림, 총 피해량 Console 로그 | (완료: 공격 방식은 단일만, 실시간 부대 반영은 F08) |
| F08 | 부대 연동 | `SquadSystem`, `SquadReconciler`(스폰·제거·스탯 갱신) | F06, F07 | 07 | 배치 변경 시 유닛 수 즉시 변경 | (완료) |
| F09 | 창·일시정지 | `WindowSystem`, 창 계층 UI, `SquadPanelUI`, `timeScale` | F08 | 03 | I 키로 창 열면 일시정지, 중에도 유닛 수 반영 | (완료: 대기 패널은 F10a에서 추가. 이후 일시정지 제거 — 창을 열어도 전투 계속, 드래그 중 격자 변경 시 미리보기 갱신) |
| F10a | 획득·자동 배치·대기 | `AutoPlacer`, `AcquisitionQueue`, `TrayModel`, `TrayPanelUI`, `ToastSystem`, 대기 배지, 임시 `TestSupplySystem`(F11에서 제거) | F06 | 04 | 테스트 지급 → 자동 배치 → 실패 시 창고, 가득 차면 사라짐 | (완료: 드래그·교체는 F10b. 2026-12-05 창고 18칸·페이지로 변경) |
| F10b | 창고 드래그 | 창고↔격자 드래그, 교체 드롭(초록 + 주황 외곽선/빨강) | F10a | 04, 02 | 창고 아이템을 격자에 놓기, 교체 시 밀려난 아이템이 창고로 | (완료. 휴지통 버리기는 2026-12-05 제거) |
| F11 | 드랍·회수 루프 | `DropRoller`, `LootSystem`, `DropView`, 웨이브 `COLLECT` 상태 | F08, F10a | 09 | 웨이브 클리어 → 드랍 → 획득 → 다음 웨이브 | (완료: `SPAWN`/`CLEAR`는 만들지 않고 `COLLECT`만 추가, `TestSupplySystem` 제거. 2026-12-06: 무기 등급별 아이콘(`RarityIcons`, 격자용·한 칸용)·`WeaponIconBaker` 추가, 필드 드랍 아이콘은 한 칸용, `DropGen2` 활·창 가중치 0(2세대 아트 없음), 톱 표시 이름 "갈고리") |
| F12 | 팝업·강조 | `PopupSystem`, `HighlightSystem`, `GridHighlightUI`, `ItemPopupUI`, 빙고 연출·버프 피해 색 | F08 | 10 | 효과 출처 줄 표시, 격자↔유닛↔패널 동시 강조 | (완료: 범위를 넓혀 빙고 완성 연출·버프 피해 색도 포함. 2026-12-06: 유물 팝업을 미니 격자·조건 띠로 바꾸고 창고 보관 문구 삭제. 무기 팝업 옆에 방향별 공격 방식 보조 상자 추가) |
| F13 | 검증 지표 | `StatsSystem`, `StatsOverlayUI`(웨이브 총 피해량·처치 시간) | F07 | 08 | 배치 전후 비교 가능 | (완료: 진행 중 줄 + 최근 5웨이브 기록·직전 대비 증감·배치 변경 표시, F2 토글; 2026-12-06 실패 웨이브 기록·스테이지-웨이브 번호·클리어끼리만 증감·줄 형식 축소) |
| F15 | 아이템 세대·등급 | `ItemInstance`/`ItemSpec`, `GenerationSO`, `RarityTableSO`, 등급 추가 줄·치명타, `GrowthSystem`·레벨, 팝업 개편 | F12 | 12 | 2세대 역전 표 재현, 등급 줄 수 0/1/2, 웨이브마다 경험치, 격자↔대기 개체 유지 | (구현됨: 에셋·씬 연결은 사용자, 스테이지 시스템은 범위 밖) |
| F16 | 스테이지·웨이브 보상 | `StageSO`·`WaveSpec`, `StageSystem`, `GoldSystem`, `BattleSystem.StartWave`·`FAILED`, `LootSystem.DropWave`·오르는 확률, `StageHudUI`·`GoldUI`, 스테이지 에셋 5개 | F15 | 13 | 3웨이브 판 클리어·반복, 30초 실패·재시도, 웨이브마다 골드·경험치·드랍 1회 | (구현됨: 2026-12-05 기획 갱신 수치 반영. Play 모드 클리어 시간 실측 필요) |
| F17 | 강화·판매 | `EnhanceRuleSO`, `GenerationSO` 비용·판매가, `EnhanceCalculator`, `EnhanceSystem`, `ItemMenuSystem`(우클릭 메뉴, 팝업 고정 대체), `EnhanceWindowUI`·`ItemMenuUI`, 드래그로 강화 칸 지정, `+N` 표시 | F16 | 14 | 강화 성공·실패 모두 골드·재료 소모, 성공 시 공격력 +3.3%/단계, 판매로 골드 획득 | (구현됨. 2026-12-06: 강화 창의 판매 버튼·불가 사유 줄 삭제 — 판매는 우클릭 메뉴만) |
| F18 | 유물 확장 | `RelicItemSO` 고정 등급·룬 슬롯·조건, `RelicRules`, 빙고 제외, 시안 15종 에셋, 팝업 조건 줄 | F17 | 05 | 맨 아래 줄·벽·고립 조건을 어기면 표식 무효(배치는 허용), 회전 불가 유물은 회전 입력 차단, 빙고 제외 줄 미완성, 유물 등급색 | (구현됨: 룬 스프라이트는 아트 교체 대기. 2026-12-06: 드랍 시 유물도 `RarityWeights`로 등급을 먼저 굴려 그 등급 유물에서 고르고 천장도 나온 유물 등급으로 센다) |
| F14 | 확장 | 방향별 공격 방식(대상 수·피해 배율·공속 배율, 다중 타격), 자동 배치 점수제 | F11 | 05, 08 | 광역 공격이 여러 마리를 함께 때림 | (일부 구현됨: 방향별 공격 방식은 2026-12-05 기획 갱신으로 구현. 자동 배치 점수제는 보류) |
| UI1 | 다크 판타지 UI 리스킨 (2026-12-06 다크 UI 리스킨) | `UiFrameBaker`(메뉴 Tools/UI 프레임 굽기 → `Art/UI` 9-slice 8종), 프리팹 13개 프레임·v2 팔레트, 버튼 SpriteSwap(눌림 = `UiButtonPressed`), 나눔명조(`Art/Fonts`, Text 47곳·`labelFont`), StageHUD TopBar 배경, `RarityTable` 등급 색 톤 다운, 토스트 시작 위치(HUD와 인벤토리 창 사이) | F17 | 02, 04, 10, 12, 14 | 바탕 거의 검정·가는 철색 선·청동 꺾쇠, 버튼 라벨 밝은 글자, 한글 명조 표시 | (구현됨: 전투 맵·유닛 등 월드는 범위 밖, 비네트는 사용자 판단으로 미적용(`UiVignette.png`만 생성). Play 모드 육안 확인 일부만 완료) |
| F19 | 스테이지 고정 (2026-12-06) | `StageSystem.IsStageLocked`·`SetStageLocked`·`ToggleStageLock`, 판 클리어 시 고정이면 같은 스테이지 웨이브 1부터 반복(최고 기록은 갱신), HUD "고정" 토글 | F16 | 13 | 고정을 켜면 클리어해도 같은 스테이지를 계속 돌고 "다음 ▶"는 열려 있다. 이동 버튼을 써도 고정 유지 | (구현됨: Play/빌드 확인 전) |
| F20 | 창 항상 위 (2026-12-06) | `TopmostSystem`·`NativeWindow`(Win32 `SetWindowPos`, Windows 빌드 전용), "항상 위" 토글(2026-12-06 HUD → 설정 창), Player Settings(Windowed 1280×720 등) | F09 | 03 | 빌드에서 게임 창이 다른 창 위에 유지되고 토글로 끄고 켤 수 있다 | (구현됨: Play/빌드 확인 전) |
| (미지정) | 인벤토리 닫힘 시 창 영역 자르기 (2026-12-09) | `WindowShapeSystem`·`WindowRegionRule`·`NativeWindow.SetWindowRegion` | F20 | 03 | 닫힘에서 보이는 UI 밖 투명 영역의 뒤 앱을 클릭할 수 있고, 열면 창 전체로 복귀 | (구현됨: 씬 연결·빌드 확인 전) |
| F21 | HUD 자동 숨김 (2026-12-06) | `HudRevealSystem`·`HudRevealRule`·`HudRevealState`, `NativeWindow.TryGetCursorPosition`, `SlideHideUI`, 인벤토리 버튼·창고 배지를 `StageHudUI`로 이동 | F09, F16, F20 | 03 | 인벤토리가 열려 있으면 HUD가 위쪽에 항상 보인다. 닫히면 HUD가 전투 영역 위(ClosedSlot)로 내려와 숨고, 커서를 그 영역에 대면 나타난다 (2026-12-06) | (구현됨: Play/빌드 확인 전) |
| F22 | 효과음 SFX (2026-12-06) | `SfxLibrarySO`·`SfxSystem`·`SfxRules`·`SfxMaterialType`·`DropOutcomeType`, `DragDropSystem` 알림 이벤트(`OnPickedUp`·`OnRotated`·`OnDropped`), 설정 창 사운드 슬라이더·백그라운드 토글 | F06, F09, F12, F17 | 15 | 아이템 집기·놓기(재질별)·회전·무효·창고·직접 빙고·판매·강화·창 토글·버튼 클릭에 소리가 난다. 설정 창에서 볼륨과 백그라운드 재생을 바꾼다 | (구현됨: Play 확인 전. 에셋 생성·씬 연결은 사용자) |
| F23 | 칸 해금 (2026-12-12) | `GridModel.Unlock`, `CellUnlockRules`(비용 50 + 70 × 해금 횟수), `FragmentSystem.TrySpend`, `InventorySystem.UnlockCell`, `CellUnlockSystem`, `CellUnlockPopupUI`, 호버 툴팁 3줄·열린 자물쇠, `GridUI` 해금 연출, `CellUnlockSpriteImporter` | F18 | 16 | 잠긴 칸 클릭 → 팝업(모달) → 예로 조각 차감·그 칸만 열림, 부족 시 예 비활성, 연타해도 1회 차감, 해금한 칸에 배치 가능 | (구현됨: 프리팹·UGUI·스프라이트 임포트·씬 연결은 사용자, Play 확인 전. 저장 제외, 효과음 없음) |
| F24 | 시각 이펙트 (2026-12-13) | PVFX Foundry 이펙트 업스케일 굽기, 전투·UI 이펙트 재생, 빙고 줄 테두리 빛 셰이더, `HighlightSystem` 빙고 글자 호버 | F12, F16, F17 | 17 | 17장 대응표의 시점마다 이펙트가 나오고, 빙고 n줄 글자에 마우스를 올리면 완성된 줄마다 테두리 빛이 돈다 | (일부 구현: 전투 이펙트(소환·처치·클리어·실패) `VfxSystem`·`VfxCreator`·`VfxView`·`VfxLibrarySO`·`VfxCue` 구현됨, 프리팹·씬·라이브러리 에셋 연결 전, 판 실패 후 `FailRestartDelay` 2초 대기 추가 / 보스 등장 경고 `BossWarningUI`·`StageSystem.OnBossWarning` 구현됨, 씬 연결 전 / 빙고 완성 반짝임·'빙고 n줄' 호버 테두리(`HoverTargetType.BINGO_LABEL`, `BingoEffectUI`·`BorderGlowUI`·`UIFrameAnimator`·`UIBorderGlow.shader`)·강화 성공/실패 번쩍임(`EnhanceFlashUI`) 구현됨, 씬 연결 전 / VFX 시트 임포터·`VfxClipSO`·`SpriteFrameAnimator`·드랍 빛기둥 코드 구현, 에디터 연결 전 / 나머지 시점 없음) |

## 권장 진행 순서

`F00 → F01 → F02 → F03 → F05 → F06 → F07 → F08 → F04 → F13 → F09 → F10a → F10b → F11 → F12 → F15 → F16 → F17 → F18 → (F14 보류)` (F11은 F10a만 있으면 시작할 수 있어 F10b와 순서를 바꿔도 된다)

- F01~F03: Unity 없이 테스트되는 Logic을 먼저 확정하면 이후 UI·전투는 `SynergyResult`만 읽는다.
- F06 뒤에 바로 F07/F08: "배치가 전투력을 바꾼다"는 핵심 가설을 획득·드랍 없이 일찍 검증한다(테스트용 시작 아이템 고정 지급).
- F04(빙고)와 F13(지표)은 핵심 루프를 건드리지 않아 중간에 끼워 넣어도 된다.
- F09/F10을 분리: 창 UI 복잡도와 획득 규칙 복잡도를 따로 검증한다. F10도 획득 규칙(F10a)과 드래그 확장(F10b)으로 다시 나눴다.
- F11에서 루프가 닫힌다.

## 기능 하나를 진행하는 절차

1. 대상 F 선택(사용자가 지정)
2. 해당 feature-spec 챕터 파일 작성: 규칙, 수치, 예외, 미결 사항 확정
3. 구현 계획 제시(만들 클래스·파일 위치·이벤트) → 사용자 승인
4. Claude: 코드·SO 스크립트·테스트 작성, Console 에러 0 확인
5. 사용자: 씬·프리팹·인스펙터·SO 에셋 작업(Claude는 클릭 순서 안내 후 멈춤)
6. 완료 기준 검증 → 이 표와 feature-spec 상태 갱신 → 다음 F

## 먼저 결정해야 할 사항

- **F03 전에**: 인원 상한·1인당 스탯 분배 여부(기획서 11.2 미결) — 이후 무기별 `WeaponItemSO.MaxUnits`(창 3·검 4·활 4·톱 4·쌍도끼 2)로 확정, 분배 없음.
- (2026-12-05 완료) 원거리 투사체: `UseProjectile`이 켜진 공격(활)은 화살을 포물선으로 쏘고 닿을 때 피해를 준다(`ProjectileSystem`·`ProjectileCreator`·`ProjectileView`, [08_battle.md](feature-spec/08_battle.md)). F번호 없이 진행, Play 모드 확인 남음.
