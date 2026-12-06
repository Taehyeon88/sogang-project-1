# 15. 효과음 (F22)

> 상태: **(구현됨: 에셋·씬 연결 완료, Play 확인 전)** (2026-12-06)
> 소리 용도 원본: `Assets/Audio/SFX/SFX_목록.txt`. 목록의 "대기 슬롯"은 현재 "창고"를 뜻한다.

## 원칙
- 조작할 때만 소리를 낸다. 자동 배치·웨이브 클리어·드랍 같은 방치 중 이벤트에는 소리가 없다.
- 재질은 아이템 종류로 정한다: 무기 = 금속(METAL), 유물 = 돌(STONE), 지원 = 나무(WOOD). (`SfxRules.MaterialOf`, 종류 판별은 `DropRoller.GetCategory`)
- 클립이 비어 있으면 조용히 넘어간다(에셋이 없어도 예외 없음).

## 데이터 (`SfxLibrarySO`, `Data/SfxLibrary`)
| 필드 | 설명 |
|---|---|
| `MetalPickUp`·`StonePickUp`·`WoodPickUp` (`AudioClip[]`) | 재질별 집기 소리. 변형 중 무작위 |
| `MetalDrop`·`StoneDrop`·`WoodDrop` (`AudioClip[]`) | 재질별 놓기 소리. 변형 중 무작위 |
| `InventoryToggle`·`Rotate`·`Invalid`·`Store`·`Bingo`·`Sell`·`EnhanceSuccess`·`EnhanceFail`·`Click` | 단일 소리 |
| `DefaultVolume` (1) | 시작 볼륨 0~1 |
| `RepeatCooldown` (0.05초) | `Invalid`·`Click`의 최소 재생 간격 |
| `StoreDelay` (0.08초) | 교체 때 놓는 소리 뒤 창고 소리를 늦추는 시간 |
| `BingoPitchStep` (0.08) | 빙고 피치 줄당 증가량 |

## 알림 이벤트 (`DragDropSystem`, 2026-12-06)
- `OnPickedUp(ItemInstance)` — `BeginDrag`/`BeginDragFromTray` 성공 시.
- `OnRotated` — 드래그 중 `Rotate` 성공 시.
- `OnDropped(ItemInstance, DropOutcomeType)` — 상태 변경이 끝난 뒤 발행. `PLACED`(격자 이동·창고→격자) / `REPLACED`(교체) / `STORED`(격자→창고) / `ENHANCE_SLOT`(강화 창 칸) / `FAILED`(`Confirm`이 false) / `CANCELLED`(사용자가 Esc로 드래그 취소). 창 닫기·격자 자동 변경(회수·성장)으로 인한 취소는 `Cancel(false)`라 알리지 않는다(조작할 때만 소리, 2026-12-06 리뷰 반영).

## 매핑 (`SfxSystem`)
| 이벤트 | 소리 |
|---|---|
| `OnPickedUp` | 재질별 PickUp(무작위) |
| `OnDropped` PLACED·ENHANCE_SLOT | 재질별 Drop(무작위). ENHANCE_SLOT도 Drop |
| `OnDropped` REPLACED | 재질별 Drop → `StoreDelay` 뒤 Store |
| `OnDropped` STORED | Store |
| `OnDropped` FAILED·CANCELLED | Invalid(쿨다운 적용) |
| `OnRotated` | Rotate |
| `WindowSystem.OnInventoryWindowToggled` | InventoryToggle(열 때·닫을 때 같은 소리) |
| `EnhanceSystem.OnSold` | Sell |
| `EnhanceSystem.OnEnhanced` | Success/Fail 즉시 (2026-12-06: 진행음 `Enhance_Charge`는 사용자 결정으로 쓰지 않는다) |
| 씬의 모든 `Button.onClick` | Click(쿨다운 적용, `clickExcluded` 제외) |

- **빙고**: `HighlightSystem.OnBingoCompleted`는 자동 배치 때도 오므로, 이벤트가 오면 줄 수를 `pendingBingoLines`에 저장하고 `OnDropped`에서 0보다 크면 `Bingo`를 `SfxRules.BingoPitch(줄 수, BingoPitchStep)` 피치로 재생한 뒤 0으로 비운다. 직접 놓을 때는 같은 프레임 `Confirm` 안에서 이벤트가 동기로 오고, 자동 배치로 온 것은 `LateUpdate`에서 비워진다. 피치용 `AudioSource`를 따로 둔다(`PlayOneShot`은 소스의 pitch를 쓴다).
- **제외(이번 범위 밖)**: 강화 버튼을 눌렀는데 `TryEnhance`가 막힌 경우(골드 부족 등)의 Invalid 소리.
- 클릭음은 `Start`에서 씬의 Button 전부(비활성 포함)에 붙이므로, 이후 런타임에 생성되는 버튼(풀링 토스트 등)에는 붙지 않는다.

## 볼륨·백그라운드 (`SfxSystem`, 저장하지 않음)
- `Volume`(0~1, 시작값 `DefaultVolume`) — `SetVolume`(clamp, `OnVolumeChanged`). `IsBackgroundOn`(기본 켜짐) — `SetBackground`/`ToggleBackground`(`OnBackgroundChanged`).
- `AudioListener.volume = SfxRules.EffectiveVolume(Volume, IsBackgroundOn, focused)`. 포커스가 없고 백그라운드가 꺼져 있으면 0. `OnApplicationFocus`로 포커스를 갱신한다.
- 설정 창(`SettingsWindowUI`): "사운드" 슬라이더(`onValueChanged` → `SetVolume`, `OnVolumeChanged` → `SetValueWithoutNotify`로 동기화), "백그라운드" 토글 버튼(켜짐/꺼짐 라벨 색).

## 에셋·씬 구성 (2026-12-06 적용)
- 에셋 `Assets/Datas/SfxLibrary.asset`: 집기·놓기 배열은 재질별 기본 + `Variations`의 _02·_03(3개씩), 단일 소리는 같은 이름 wav.
- 씬 `--- SYSTEMS ---/Feedback/SfxSystem`(AudioSource + `SfxSystem`): Library·DragDrop·Enhance·Window·Highlight 연결. 클릭음 제외 = HUD `InventoryButton`(창 소리), 강화 창 `EnhanceButton`(성공·실패음과 겹침).
- 설정 창 프리팹: 패널 높이 340 → 420, 행 "사운드 : [VolumeSlider 0~1] [백그라운드]"를 "창" 행 아래에 추가. 씬 인스턴스의 `sfx`가 `SfxSystem`을 가리킨다.

## 테스트
`SfxRulesTests`(재질·피치·쿨다운·볼륨 조합), `DragDropSystemTests`(새 이벤트), `SfxSystemTests`(볼륨 clamp·이벤트·백그라운드·null 안전), `SettingsWindowUITests`(슬라이더·라벨 색). 실제 소리·피치·쿨다운 체감은 Play에서만 확인할 수 있다.
