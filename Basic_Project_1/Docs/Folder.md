# Folder.md — 폴더 구조 (계획본)

> 계획이다. 실제 폴더가 생기면 그에 맞춰 갱신한다. 코드 규칙은 [convention.md](convention.md), 시스템 구조는 [system-architecture.md](system-architecture.md).

```
Assets/
├─ Scripts/
│  ├─ Systems/       # ~System (Singleton<T>) — InventorySystem, BattleSystem 등
│  ├─ Logic/         # 순수 C# (MonoBehaviour 무의존) — GridModel, SynergyResolver 등. 접미사 없음
│  ├─ UI/            # ~UI — Canvas 하위 시각 UI
│  ├─ Views/         # ~View — 월드의 게임 오브젝트 시각 요소 (UnitView, EnemyView 등)
│  ├─ Data/          # ScriptableObject 클래스 정의
│  ├─ Enums/
│  ├─ Interfaces/
│  └─ General/       # Singleton 등 공용
├─ Datas/            # .asset 인스턴스 — GameBalance, AttackModes/, Units/, Items/, Enemies/, Waves/, Drops/ (등급별 드랍 테이블)
├─ Scenes/
├─ Prefabs/
├─ Art/              # 임시 에셋 → 아트 팀원 리소스로 교체
├─ Audio/
└─ Tests/            # Logic 단위 테스트 (EditMode)
```

- 씬 계층 관례: `--- SYSTEMS ---`(System 오브젝트), `--- UI ---`(Canvas), `--- WORLD ---`(전투 유닛·적 뷰의 부모), `EventSystem`(루트). `Canvas` 아래 `BattleWindow`(항상 표시), `InventoryWindow`(`GridPanel`·`PreviewInfoText` 포함, 시작 시 비활성), `SquadPanel`(시작 시 비활성). 카메라는 직교(크기 5.4)로 1920×1080 기준 1px = 0.01 단위.
- asmdef: `Scripts/Game.asmdef`(Scripts 전체), `Tests/EditMode/Tests.EditMode.asmdef`(EditMode 테스트, `Game` 참조).
- 분류 기준: Canvas 안이면 `UI/`, 월드 오브젝트면 `Views/`, Unity 의존 없는 계산이면 `Logic/`.
