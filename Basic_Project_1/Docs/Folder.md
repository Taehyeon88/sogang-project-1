# Folder.md — 폴더 구조 (계획본)

> 계획이다. 실제 폴더가 생기면 그에 맞춰 갱신한다. 코드 규칙은 [convention.md](convention.md), 시스템 구조는 [system-architecture.md](system-architecture.md).

```
Assets/
├─ Scripts/
│  ├─ Systems/       # ~System (Singleton<T>) — InventorySystem, BattleSystem 등
│  ├─ Creators/      # ~Creator (Singleton<T>) — View·UI 프리팹 생성·풀링. UnitCreator, DropCreator, DamageTextCreator, ProjectileCreator, ToastCreator, CollectDotCreator, VfxCreator
│  ├─ Logic/         # 순수 C# (MonoBehaviour 무의존) — GridModel, SynergyResolver 등. 접미사 없음
│  ├─ UI/            # ~UI — Canvas 하위 시각 UI
│  ├─ Views/         # ~View — 월드의 게임 오브젝트 시각 요소 (UnitView, EnemyView, SpriteFrameAnimator, VfxView 등)
│  ├─ Data/          # ScriptableObject 클래스 정의
│  ├─ Enums/
│  ├─ Interfaces/
│  └─ General/       # Singleton·NativeWindow(창 항상 위 Win32) 등 공용
├─ Editor/           # 에디터 전용 도구(빌드 제외, Game 어셈블리 자동 참조) — RelicTileBaker(메뉴 Tools/유물 석판 굽기: Art/Relics 원본 시트 → 모양별 석판 PNG → 룬을 얹은 유물별 아이콘 PNG + Icon 연결), WeaponIconBaker(메뉴 Tools/무기 아이콘 굽기: Art/weaponPNG 원본 → 격자용·한 칸용 PNG → 대상 아이템·세대 외형의 RarityIcons 연결), UiFrameBaker(메뉴 Tools/UI 프레임 굽기: 코드로 그린 UI 프레임 9-slice PNG를 Art/UI에 생성·덮어쓰기), CellUnlockSpriteImporter(메뉴 Tools/칸 해금 스프라이트 임포트 설정: Art/UI/CellUnlock @2x 스프라이트 9-slice 일괄 설정), VfxSheetImporter(메뉴 Tools/VFX 시트 임포트: Art/VFX 시트+JSON → 프레임 슬라이스 → Datas/VFX VfxClipSO 생성·갱신)
├─ Datas/            # .asset 인스턴스 — GameBalance, AttackModes/, Units/, Items/ (Weapons·Relics·Supports — 아이템 종류별), Enemies/, Generations/, Stages/ (스테이지 1~5), Drops/ (스테이지 구간별 드랍 테이블), VFX/ (VfxClipSO, 시트 임포터가 생성)
├─ Scenes/
├─ Prefabs/
│  ├─ Views/         # Creator가 참조하는 공용 월드 View 프리팹(자식까지 미리 구성) — UnitView, EnemyView, DropView, DamageTextView, ProjectileView, AxeProjectileView(회전 도끼, SpinProjectileView)
│  ├─ Environment/  # 씬에 직접 두는 배경 프리팹 — BattleGround(Fill·Edge SpriteRenderer, Order −3000. 2026-12-13부터 Edge는 꺼 두고 Fill 스프라이트를 `GroundView`가 스테이지별로 바꿈)
│  └─ UI/            # Canvas 아래 창 프리팹(이름 = 컴포넌트명 ~UI) — BattleWindowUI, InventoryWindowUI, SquadPanelUI, TrayPanelUI, ItemPopupUI, ItemMenuUI, EnhanceWindowUI, ConfirmPopupUI, SettingsWindowUI, ToastUI, CollectFlightUI, StageHudUI, StatsOverlayUI. (2026-12-06: `BattleWindowUI` 프리팹은 더 이상 씬에 따로 두지 않는다 — 인벤토리 버튼·창고 배지는 `StageHudUI`로 옮겼고, 컴포넌트는 `StageHudUI` 프리팹 루트에 있다)
│     └─ Elements/   # 창이 여러 개 만들어 쓰는 반복 요소 — TraySlotUI, SquadRowUI, ToastMessageUI(ToastCreator가 풀링)
├─ Art/              # 임시 에셋 → 아트 팀원 리소스로 교체 (PPU 100, 피벗 하단 중앙)
│  ├─ Units/         # 직업별 몸체 스프라이트 — UnitClassSO.Sprite가 참조. Spine/<무기>/ = 직업별 Spine 에셋(검사·검사2(2세대 검)·창·창2(2세대 창)·활·활2(2세대 활)·갈고리·도끼: json·atlas.txt·png + 자동 생성 SkeletonData·Atlas·Material, preview.html은 웹 미리보기) — UnitClassSO.Skeleton이 참조. Swordsman/Spine/ = 예전 검사 Spine(현재 참조 없음)
│  ├─ Enemies/       # 적별 몸체 스프라이트 — EnemyDataSO.Sprite가 참조 (크기·색은 이미지가 담당). 2026-12-13부터 일반 = ScarecrowNormalArt, 보스 = ScarecrowBossArt(일러스트, PPU 400·Bilinear, 피벗 = 기둥 밑, 높이는 예전 픽셀 스프라이트와 같음). 정예 EnemyDataSO는 없다. Scarecrow·ScarecrowElite·ScarecrowBoss.png(옛 픽셀)는 참조 없음
│  ├─ Relics/        # 유물타일.png(아트 원본 시트) → 모양별 석판 스프라이트 RelicShape_{가로}x{세로}_{줄별 칸 유무}.png(Tools/유물 석판 굽기로 생성·덮어쓰기, 인벤토리 1칸 = 96px = 48px 쿼터 2×2, 유물별 아이콘의 바탕)
│  │  ├─ Icons/      # 유물별 아이콘 Relic~.png = 모양 석판 + RelicItemSO.Runes 합성(Tools/유물 석판 굽기로 생성, RelicItemSO.Icon이 참조)
│  │  └─ Runes/      # 앵글로색슨 룬 28자 아트 팩(AngloSaxonRunes). Sprites/Glow/{White·Blue·Red} = 등급별 룬(일반·희귀·에픽), Sprite로 임포트
│  ├─ weaponPNG/     # 아트 팀 무기·깃발 원본({키}{Normal|Rare|Epic}.png)
│  │  └─ Baked/      # Tools/무기 아이콘 굽기로 생성·덮어쓰기. Grid/ = 격자용(칸당 96px), Slot/ = 한 칸용(256×256). RarityIcons가 참조
│  ├─ Projectiles/   # 투사체 스프라이트(Arrow.png = 임시 화살, 오른쪽이 앞·피벗 중앙 — ProjectileView 프리팹이 참조. Axe.png = 도끼 Spine 아틀라스의 frontWeapon을 잘라 낸 던지는 도끼, 167 PPU로 손에 든 크기와 맞춤 — AxeProjectileView가 참조)
│  ├─ UI/            # UI 프레임 9-slice 스프라이트 UiPanel·UiSlot·UiButton(·Pressed·Blood)·UiTooltip·UiDivider·UiVignette (Tools/UI 프레임 굽기로 생성·덮어쓰기, 색을 직접 구움 → Image.color 흰색)
│  ├─ Fonts/         # UI 글꼴 — 나눔명조 Regular·Bold(SIL OFL 1.1, OFL.txt 동봉). 모든 UI 프리팹 Text의 Font, GridUI·PlacementPreviewUI의 labelFont가 Regular를 참조(StageHudUI 글자는 작은 화면에서 흐려 보여 2026-12-06 Bold로 변경, Canvas Pixel Perfect 켬)
│  ├─ Ground/        # 임시 탑다운 땅 타일 GroundTile(32px 반복)·GroundEdge(윗단 풀) — PPU 33.33(유닛과 같은 1px = 0.03단위), 피벗 중앙, Full Rect·Repeat. GrassGround(1·2스테이지)·SnowGround(3스테이지~) = 스테이지 바닥 1200×120 — PPU 100(12×1.2 단위), Bilinear·Clamp, 마젠타 배경을 투명 처리
│  ├─ VFX/          # 시각 이펙트 시트(F24, 17_vfx.md). PVFX Foundry 1.3 lit 그리드 시트를 에디터 밖에서 hq4x로 4배 키운 PNG(8열, 칸 크기 = 원본 × 4) + 같은 이름 JSON(원본 ID·변형·칸 크기·피벗(왼쪽 위 기준 px)·반복 여부·프레임별 ms). LootBeamRare = common을 파랑으로 다시 칠한 것
│  ├─ Shaders/       # 커스텀 셰이더·머티리얼 — SpriteOutline.shader(스프라이트 외곽선만 그림) + UnitOutline.mat(UnitView 프리팹 Highlight가 참조) · SpriteFlash.shader + HitFlash.mat(피격 깜빡임 삭제로 쓰는 곳 없음, 2026-12-13) · UIBorderGlow.shader + UIBorderGlow.mat(F24 UI 테두리 빛: `BorderGlowUI`가 Image 머티리얼로 참조해 복제, 머티리얼은 에디터에서 만든다)
│  └─ Placeholder/   # 프리팹 공용 흰 사각형(체력 바)
├─ Audio/
│  └─ SFX/           # 효과음 wav(Inventory_*·Gold_Sell·Enhance_*·UI_Click, Variations/ = 재질별 변형) + SFX_목록.txt(용도)·CREDITS.txt(출처). `SfxLibrarySO`(Datas)가 참조, `SfxSystem`이 재생(F22)
└─ Tests/            # Logic 단위 테스트 (EditMode)
```

- 씬 계층 관례 (루트 6개):
  - `--- SETUP ---`: Main Camera, Directional Light, Global Volume, EventSystem
  - `--- SYSTEMS ---`: `Core`(Inventory·Squad·Battle·Loot·Growth·Gold·Stage·Topmost·Resolution), `Feedback`(Popup·Toast·Stats·Sfx), `Debug`(Cheat) 하위 그룹
  - `--- INTERACTIONS ---`: 입력 담당 System(DragDrop·Highlight·Window·HudReveal·WindowDrag)
  - `--- CREATORS ---`: UnitCreator, DropCreator, DamageTextCreator, ProjectileCreator, ToastCreator, CollectDotCreator, VfxCreator
  - `--- VIEWS ---`: 런타임 스폰 부모 `Units`·`Enemies`·`Drops`·`DamageTexts`, 반납된(비활성) View 보관 `Pool`. 편집 시엔 비어 있음
  - `--- UI ---`: Canvas. 자식 창은 모두 `Prefabs/UI`의 프리팹 인스턴스이고, 시스템 참조만 씬 오버라이드로 연결한다. 반납된(비활성) 토스트 보관 `ToastPool`도 Canvas 아래에 둔다
- `Canvas` 아래 `BattleWindow`(항상 표시), `InventoryWindow`(`GridPanel`·`PreviewInfoText` 포함, 시작 시 비활성), `SquadPanel`(시작 시 비활성). 카메라는 직교(크기 5.4)로 1920×1080 기준 1px = 0.01 단위.
- asmdef: `Scripts/Game.asmdef`(Scripts 전체), `Tests/EditMode/Tests.EditMode.asmdef`(EditMode 테스트, `Game` 참조).
- 분류 기준: Canvas 안이면 `UI/`, 월드 오브젝트면 `Views/`, Unity 의존 없는 계산이면 `Logic/`.
