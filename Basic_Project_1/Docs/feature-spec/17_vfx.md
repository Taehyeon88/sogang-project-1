# 17. 시각 이펙트 (F24)

> 상태: **(일부 구현)** 대응표 확정(2026-12-13, 사용자 확정). 시트 임포터·`VfxClipSO`·`SpriteFrameAnimator`·드랍 빛기둥(코드)까지 구현됨. **드랍 빛기둥은 "구현됨: Play 확인 전"** (`RarityTable.asset`의 `DropBeam`, `DropView` 프리팹 Beam 자식(Scale 1.5) 연결됨). **보스 등장 경고는 "구현됨: Play 확인 전"**(`BossWarningUI`, `StageSystem.OnBossWarning`, 씬 `Canvas/BossWarning` 연결됨). **유닛 소환·적 처치·스테이지 클리어·실패는 "구현됨: 프리팹·씬 연결 전"**(`VfxSystem`·`VfxCreator`·`VfxView`·`VfxLibrarySO`, 아래 구현 메모). **빙고 완성 반짝임·'빙고 n줄' 호버 테두리·강화 성공/실패 번쩍임은 "구현됨: 씬 연결 전"**(`BingoEffectUI`·`BorderGlowUI`·`UIFrameAnimator`·`EnhanceFlashUI`·`UIBorderGlow.shader`, 아래 구현 메모). 모든 시점 코드 구현 완료.
> 소스: PVFX Foundry (nerijs / Studio Deimos, itch.io, 무료, CC0). 페이지에 "AI Assisted" 표시가 있다.
> 팩 1.3.0(2026-12-13 받음)의 `pack.json`과 대조해 표의 ID 9개가 모두 있음을 확인했다.

## 원칙
- 픽셀 이펙트를 그대로 쓰지 않는다. 일러스트(바닥·허수아비·Spine)와 그림체를 맞추려고 **에디터에서 미리 업스케일**(xBRZ 등 픽셀아트 업스케일러, 4~6배)해 Bilinear로 가져온다. 런타임 처리는 하지 않는다.
- 팩의 두 버전(tier) 중 **lit**을 쓴다. strict는 색을 단계로 끊어 놓은 것이라 키워도 매끄럽지 않다.
- 빛 계열(빙고·강화 성공)은 가산(Additive) 재질을 검토한다. URP Bloom은 투명 창 배경의 알파를 깨뜨릴 수 있어 쓰지 않는다.
- 스프라이트는 코드에 박지 않고 SO로 참조한다.

## 대응표
| 시점 | 이펙트 | 그리는 곳 | 비고 |
|---|---|---|---|
| 빙고 완성 | 지금 있는 칸 빛남(`GridHighlightUI.PlayBingoFlash`) + `emotes/happy-sparkles` (줄을 따라 반짝임) | 인벤토리 격자(UI) | **구현됨: 씬 연결 전** — 칸마다 반짝임, 칸 크기×1.5, 0.8초(unscaled) |
| '빙고 n줄' 글자에 마우스를 올릴 때 | 완성된 줄마다 그 줄을 감싸는 직사각형 테두리를 따라 빛이 돎 (n줄이면 n개) | 인벤토리 격자(UI) | 팩에 없음. UI 셰이더로 직접 만든다. **구현됨: 씬 연결 전** |
| 강화 성공 | 강화 대상 칸 테두리에 금색 반짝임이 **즉시** 터짐 (빛이 도는 연출 없음) | 강화 창(UI) | 팩 대신 빙고 테두리 셰이더 재사용. 결과가 바로 보여야 한다(2026-12-13 사용자 결정). **구현됨: 씬 연결 전** |
| 강화 실패 | 강화 대상 칸 테두리가 빨간색으로 **즉시** 번쩍임 | 강화 창(UI) | 위와 같음. **구현됨: 씬 연결 전** |
| 새 유닛 소환 | `arcane/teleport-in` | 전투 | 새로 생긴 유닛 위치에 재생. **구현됨: 프리팹·씬 연결 전** |
| 드랍 아이템 등장 | `ui/loot-beam` (등급색 변형) | 전투 | 일반 = `common`(회색), 희귀 = `common`을 파랑으로 다시 칠한 시트(팩에 파랑 없음, 에디터에서 구움), 에픽 = `mythic`(빨강). 게임 등급색(베이지·파랑·빨강)에 맞춤(2026-12-13 사용자 확정) |
| 적 피격 | 일반 `impacts/hit-spark`, 치명타 `impacts/crit-hit` | 전투 | 맞은 적 몸통 가운데(`BodyCenter`)에 재생. 근접·추가 대상·투사체 착탄 모두(`BattleSystem.OnEnemyHit`). 처치되는 타격도 피격 이펙트 후 처치 연기가 나온다(2026-12-13 사용자 결정으로 제외 철회) |
| 적 처치 | `impacts/death-poof` | 전투 | 쓰러진 적 위치에 재생. **구현됨: 프리팹·씬 연결 전** |
| 보스 등장 | 전투 범위 안에만 작게: 'WARNING' 글자 + 전투 범위 가장자리 붉은 빛 (`Canvas/BossWarning` 사각형 = 바닥 가로 12단위 × 바닥 아래변~닫힌 HUD 바 아래변, 1200×242 캔버스 단위, 2026-12-13 사용자 결정) | 전투(UI) | 팩 이펙트 안 씀. 보스 웨이브 직전 대기(`GameBalanceSO.WaveDelay` 5초)의 마지막 2초(3초 지난 뒤) 동안 2번 깜빡인다. 별도 일시정지 없음(2026-12-13 사용자 결정). **구현됨: Play 확인 전**(아래 구현 메모) |
| 스테이지 클리어 | `ui/quest-complete` | 전투 | 마지막 웨이브를 클리어하는 즉시 전투 중심(`VfxSystem.battleCenter`)에 재생. **구현됨: 프리팹·씬 연결 전** |
| 스테이지 실패 | `emotes/gloom-cloud` | 전투 | 판 실패 후 재시작 대기 2초(`FailRestartDelay`) 동안 선두 유닛 머리 위에 재생(위치는 컷 Offset). `gloom-cloud`는 반복 클립이라 컷 Duration을 대기 시간(2초)에 맞춘다. **구현됨: 프리팹·씬 연결 전** |

- 제외(사용자 결정): 레벨업, 판매·분해, 아이템 배치, 웨이브 클리어(드랍 빛기둥과 겹침), 잠긴 칸 해금(지금 연출 유지, 2026-12-13 사용자 결정). (피격·치명타 타격 스파크는 2026-12-13 사용자 결정으로 제외를 철회해 구현)

## 빙고 줄 테두리 빛
- 마우스 판정은 `HighlightSystem`(호버 단일 발행자)에 "빙고 글자" 대상을 추가해서 한다. `SquadPanelUI`가 따로 판정하지 않는다.
- 일시정지 중에도 돌도록 unscaled time 기준.
- 모든 줄은 **줄 하나 = 직사각형 하나**다. 가로·세로 줄은 줄 전체를 감싼다.
- 대각선 줄(빙고는 8×8이면 대각선 2줄 포함 최대 18줄, [06_bingo.md](06_bingo.md))도 직사각형 하나로, **45° 기울여** 줄의 칸 중심을 따라 놓는다. 폭은 한 칸 정도라 칸 모서리는 테두리 밖으로 조금 나온다(2026-12-13, 사용자 결정).

## 구현 메모
- **시트 굽기 결과물**: `Assets/Art/VFX/<이름>.png`(4배 업스케일, 격자 배치) + 짝 `<이름>.json`(`cell` 프레임 크기, `columns`, `pivot` 셀 왼쪽 위 기준 px, `loop`, `frame_ms`). 13종: HappySparkles·CraftComplete·CraftFailPuff·TeleportIn·LootBeamCommon/Rare/Epic·DeathPoof·BossRoarWave·QuestComplete·GloomCloud·HitSpark·CritHit.
- **임포터**: 메뉴 `Tools/VFX 시트 임포트`(`Assets/Editor/VfxSheetImporter.cs`). 모든 시트를 Sprite·Multiple·Bilinear·무압축·밉맵 끔·Clamp, **PPU 320**(원본 1px = 0.0125 월드 단위 × 4배 업스케일, 크기는 프리팹 스케일로 조정)으로 설정하고 프레임을 `<이름>_<번호>`로 자른다(피벗 = JSON 피벗, 정규화 `(x/w, 1 - y/h)`). 이어서 `Assets/Datas/VFX/<이름>.asset`(`VfxClipSO`)을 만들거나 갱신한다(다시 실행해도 같은 에셋·프레임 ID 유지).
- **`VfxClipSO`**(`Data/`): `Frames`·`FrameSeconds`(= frame_ms/1000)·`Loop`. 데이터만.
- **`SpriteFrameAnimator`**(`Views/`): `Play(clip)`·`Stop()`·`Tick(dt)`(Update가 부름, 테스트용으로 공개). 반복 클립은 순환, 한 번짜리는 마지막 프레임 뒤 멈추고 렌더러를 숨긴다. 클립이 없으면 렌더러를 숨긴다.
- **드랍 빛기둥**: `RarityEntry.DropBeam`(등급별 `VfxClipSO`) → `RarityLookup.GetDropBeam` → `LootSystem.CreateView`가 `DropView.Initialize`의 `beamClip`으로 전달. 클립과 `DropView.beam`이 모두 있으면 빛기둥을 재생하고 네모 아이콘 렌더러는 끈다(`IconColor`는 회수 점 색용으로 유지). 없으면 지금처럼 등급 색 네모. 대응: 일반 = LootBeamCommon, 희귀 = LootBeamRare, 에픽 = LootBeamEpic.
- **보스 경고**: `StageSystem`이 다음 웨이브가 보스(`WaveRules.IsBoss`: `EnemyDataSO.Tier == BOSS`)이고 클리어부터의 간격 타이머가 `GameBalanceSO.BossWarningLead`(2초) 이하로 남았을 때 간격당 한 번 `OnBossWarning`을 발행한다(`COLLECT`·`NEXT` 모두, `WaveDelay`가 lead 이하이면 클리어 즉시). `BossWarningUI`(오버레이 Canvas)가 받아 lead초 동안 `|sin(π·blinkCount·t)|`로 가장자리 붉은 빛(`edgeGlow`, `Art/UI/BossWarningEdge.png` 9-slice 테두리 48)과 중앙 문구(`label`) 알파를 깜빡이고(기본 2회) 패널을 숨긴다. `OnProgressChanged`에서 `ENGAGE`가 되면(판 실패 재시작 포함) 바로 숨긴다. 문구 내용·색은 씬/프리팹에서 정한다. 전투는 멈추지 않는다.
- **전투 이펙트 재생(2026-12-13)**: `VfxCue`(`Clip`·`Scale`·`Duration`·`Offset`, `[Serializable]`)·`VfxLibrarySO`(`UnitSummon`·`EnemyDeath`·`EnemyHit`·`EnemyCritHit`·`StageClear`·`StageFail`, 비운 항목은 재생 안 함, 데이터만, `Data/`). `VfxView`(`Views/`): `Play(cue, 위치, 완료콜백)`이 위치+Offset·크기를 적용해 `SpriteFrameAnimator`로 재생하고, `Duration == 0`이면 클립 한 번 재생(반복 클립은 한 바퀴)이 끝나면, `Duration > 0`이면 그 시간에 끝나 콜백을 한 번 부른다. `VfxCreator`(`Creators/`): `Play(cue, 위치)`, `ObjectPool<VfxView>`, 끝난 View를 `poolRoot`로 반납(`poolRoot`는 켜져 있고 크기 1), `ActiveViews`로 재생 중인 View 조회. `VfxSystem`(`Systems/`)은 `SquadSystem.OnUnitSpawned`(새 유닛만)·`BattleSystem.OnEnemyHit`(맞은 적 `BodyCenter`, 치명타면 `EnemyCritHit`)·`OnEnemyKilled`·`StageSystem.OnStageCleared`·`OnStageFailed`를 구독해 컷을 고른다(계산 없음). 실패는 `squad.Units[0]`(선두) 위치, 없으면 `battleCenter`. 렌더러 정렬 순서는 `VfxView` 프리팹에서 정한다.
- **네모 임시 연출 삭제(2026-12-13, 사용자 결정)**: 배치 변경 후광(`UnitView.PlayChangeGlow`)·빙고 버프 후광(`UnitView.PlayBuffEffect`, `SquadSystem`의 `OnBingoCompleted` 구독 포함)·피격 깜빡임(`CombatantView.PlayHitFlash`)을 코드에서 삭제했다. 실제 VFX로 대체됐다. 이로써 호버 강조(`SetHighlighted`)와 체력 바만 남는다. `HitFlash.mat`·`SpriteFlash.shader` 에셋은 쓰는 곳이 없다.
- 팩의 Unity 임포터(`importers/`)는 시트 + manifest를 AnimationClip으로 바꾼다. 업스케일 굽기를 임포터 앞단에 둘지는 팩을 연 뒤 정한다.
- happy-sparkles·gloom-cloud는 팩에서 반복(loop) 클립이다. 정해진 시간만 틀고 끈다(시간은 결정 필요).
- **UI 빙고·강화 이펙트(2026-12-13)**: `Custom/UIBorderGlow`(`Assets/Art/Shaders/UIBorderGlow.shader`)는 Image UV로 둥근 사각형 외곽선 + 안쪽 번짐 + 둘레를 도는 빛(`_Phase`)·반짝임(`_Shimmer`)을 그리는 UI 셰이더(스텐실·클립 지원, `ZTest unity_GUIZTestMode`, 가산 `Blend SrcAlpha One, One One`: 불투명 UI 위에서는 알파가 그대로이고 투명 창 위에서는 곱해진 알파가 남아 창 투명도를 깨지 않는다). 크기(`_Size`)·시간(`_Phase`·`_Clock`, unscaled)은 `BorderGlowUI`가 인스턴스 머티리얼(`new Material(공유)`, `OnDestroy`에서 파괴)에 매번 넣는다. `BorderGlowUI.Travel(색)`은 도는 빛(`travelSpeed`·`travelLength`·`baseAlpha`), `Flash(색, 초, 반짝임)`은 도는 빛 없이 밝기 `(1-t)^flashPower`로 즉시 번쩍이고 끝나면 스스로 끈다. `UIFrameAnimator`는 `SpriteFrameAnimator`의 UI Image판. 호버 판정: `HoverTargetType.BINGO_LABEL`(`HighlightSystem.Resolve`가 `SquadPanelUI.TryGetBingoLabelAtScreenPoint`로 판정, 부대 줄 다음 우선순위, 글자 영역 전체).
- **`BingoEffectUI`**(`UI/`, `GridUI` 형제): `OnBingoCompleted` → 새 줄의 고유 칸마다 `HappySparkles`(반복 클립)를 칸 중심에 칸 크기×`sparkleSizeScale`(1.5)로 `sparkleSeconds`(0.8)초 틀고 끈다(칸마다 시작 프레임을 어긋나게). `OnHoverTargetChanged`가 `BINGO_LABEL`이면 `inventory.Current.Bingo.Lines`마다 `BorderGlowUI` 견본(`borderTemplate`)을 복제해 `BingoBorderLayout.Compute`(`Logic/`, 순수)가 돌려준 `BorderRect`(중심·크기·각도)로 놓고 `Travel`한다. 가로·세로 = 줄 양 끝 칸을 감싸는 사각형, 대각선 = 칸 중심을 따라 ±45°, 두께 한 칸. 호버가 끝나면 숨기고, 호버 중 배치가 바뀌면 다시 반영한다.
- **`EnhanceFlashUI`**(`UI/`): `EnhanceSystem.OnEnhanced`를 받아 강화 창 대상 칸 테두리 위 `BorderGlowUI`를 `Flash`한다. 성공 = 금색·`successSeconds`(0.5)·반짝임 노이즈, 실패 = 빨강·`failSeconds`(0.4). 색·시간은 `[SerializeField]`.
- UI(Canvas) 이펙트는 SpriteRenderer로 띄울 수 없어 UI Image 프레임 넘김이 따로 필요하다(빙고 완성 반짝임). 빙고 줄 테두리·강화 성공/실패는 같은 UI 테두리 셰이더로 그린다(줄 테두리 = 빛이 돎, 강화 = 즉시 한 번).
