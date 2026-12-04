# 코딩 컨벤션 (convention.md)

> 졸업작품 프로젝트의 컨벤션에서 장르 무관 규칙만 가져와 새로 쓴 문서다. 아직 코드가 거의 없으므로 **관찰이 아니라 새로 도입하는 규칙**이다.
> `ActionSystem`/`GameAction`/`~GA`/`~Processor`는 이 프로젝트에서 쓰지 않는다.
> **예외 — 외부 패키지**: `Assets/TableForge/` 안의 코드는 이 규약을 적용하지 않는다. 프로젝트에서 추가·수정한 부분(`// [Project]` 표시)도 패키지 원본 스타일(네임스페이스·영어 XML 주석 등)을 따른다.

## 목차

1. 네이밍
2. 필드 · 프로퍼티
3. 메서드 구성
4. 동시성 · 주석
5. 폴더 위치
6. 인프라 (Singleton, 순수 계산 원칙)
7. 매직넘버
8. 열거형
9. SO 데이터 형태
10. 위반 사례 체크리스트

---

## 1. 네이밍

- **MonoBehaviour 오케스트레이터**: `~System` 접미사, `Singleton<T>` 상속. 예: `BoardSystem`, `BattleSystem`.
- **`~Creator`**: View·UI 프리팹 생성·풀링 전담 MonoBehaviour. `Singleton<T>` 상속이지만 `~System`이 아니다. 예: `UnitCreator`, `DropCreator`. View 프리팹은 Creator만 참조하고, 풀은 Unity 내장 `UnityEngine.Pool.ObjectPool<T>`를 쓴다(직접 구현 금지). `Get~()`으로 꺼내고 `Release~()`로 반납하며, 꺼낸 View의 `Initialize`는 요청한 System이 한다. 이벤트를 발행하지 않고 System을 참조하지 않는다.
  - **예외 — 일회성 연출 View**: System이 띄운 뒤 다시 관리하지 않고 정해진 시간이 지나면 스스로 끝나는 View(예: `DamageTextView`)는 Creator가 `Show~(...)` 한 번으로 꺼내 표시값까지 넣고, 연출이 끝나면 View의 완료 콜백(`Action<T>`)을 받아 스스로 반납해도 된다. 이 경우 공개 `Get~()`/`Release~()`는 두지 않는다. 예: `DamageTextCreator.Show(위치, 숫자, 색)`.
  - **UI 풀링**: 자주 생겼다 사라지는 UI 요소(예: 토스트 `ToastMessageUI`)도 Creator가 풀링한다. 이때는 꺼내고 반납하는 쪽이 System이 아니라 그 요소를 쌓아 보여 주는 `~UI`다(예: `ToastUI` → `ToastCreator.GetToast(부모)`/`ReleaseToast`). 참조는 `[SerializeField]`.
- **`~UI`**: Canvas 하위에 있는 시각 UI. 예: `InventoryWindowUI`, `GridUI`, `ItemPopupUI`.
- **`~View`**: Canvas가 아닌 월드의 게임 오브젝트 시각 요소. 예: `UnitView`, `EnemyView`, `ArrowView`. 판별 기준은 "Canvas 안이면 `~UI`, 아니면 `~View`".
- `~UI`/`~View`는 계산하지 않고 System 이벤트를 받아 표시만 한다. 입력은 System에 요청으로 전달한다.
- **순수 로직 클래스**(`GridModel`, `SynergyResolver` 등)는 별도 접미사를 두지 않고 기능을 설명하는 이름을 쓴다. `Logic/` 폴더와 "MonoBehaviour 무의존"으로 구분한다.
- **인터페이스**: `I` 접두사 + 단일 책임의 작은 캡슐.
- 파일당 public 타입 1개, 파일명 = 타입명.
- 네임스페이스 미사용 — 전역 네임스페이스에 둔다.

## 2. 필드 · 프로퍼티

- 인스펙터 노출 필드: `[SerializeField] private`.
- 인스펙터 노출 + 외부엔 읽기 전용: `[field: SerializeField] public X Prop { get; private set; }`.
- 읽기 전용 공개 상태 기본형: `public X Prop { get; private set; }`.
- `[Header("...")]`로 필드를 그룹핑한다.
- 필드 케이싱은 camelCase (`[field: SerializeField]` 패턴만 PascalCase). 언더스코어 사용 금지.
- **배치 순서**: 같은 종류의 데이터(필드·프로퍼티)끼리는 `public`을 `private`보다 위에 둔다. `[Header]`로 묶인 그룹 안에서도 같다.

## 3. 메서드 구성

- 순서: Unity 라이프사이클(`Awake`/`OnEnable`/`OnDisable`/`Update`) → `//Publics` → `//Privates`. `#region` 금지, 일반 주석 배너로 섹션 구분. 짧은 파일은 생략 가능.
- `OnEnable`에서 구독/등록한 것은 `OnDisable`에서 **반드시 대칭 해제**한다 (`Button.onClick`, C# 이벤트 포함).
- 같은 종류의 함수(같은 구역) 안에서도 `public`을 `private`보다 위에 둔다. (`//Publics` → `//Privates` 순서와 같은 원칙)
- `OnEnable`/`OnDisable`은 `private`.
- `UnityEvent`/`Button.onClick`은 UI 입력 경계에서만, 게임 로직 간 통신은 C# `Action`/`Action<T>`.

## 4. 동시성 · 주석

- `async`/`await` 사용 안 함. 순차 처리는 `IEnumerator` 코루틴.
- XML 문서 주석(`/// <summary>`) 금지. 일반 주석은 한글로 "왜/무엇을"을 짧게.
- 새로 만드는 `.cs`는 타입(class/enum/struct) 선언 바로 위에 **어떤 기능인지 한두 줄 소개 주석**(`//`, 한글)을 단다. 어트리뷰트(`[CreateAssetMenu]` 등)가 있으면 그 위에 둔다.
- 관련 없는 기존 죽은 코드를 임의로 지우지 않는다.

## 5. 폴더 위치

[Folder.md](Folder.md) 참고 (현재 계획본).

## 6. 인프라

- `Singleton<T>`: `public class Foo : Singleton<Foo>`, 사용은 `Foo.Instance`. `Awake()` 오버라이드 시 **`base.Awake()`를 가장 먼저** 호출 후 `if (Instance != this) return;`.
- **배치 계산은 순수 함수**: 인접·빙고·인원수·파생 스탯 계산은 MonoBehaviour/씬에 의존하지 않는 정적/순수 클래스로 만든다. 같은 배치 입력 → 항상 같은 결과(랜덤 없음), 단위 테스트 가능해야 한다.
- 계산 순서 고정: 배치 → 인접 → 빙고 → 인원 → 전투 스탯. `(결정 필요: 세부 규칙은 feature-spec에서 확정)`

### 통신 규칙 (상세 표는 [system-architecture.md](system-architecture.md) 4절)

- **요청**("~해줘", 결과를 받아야 함): 위 → 아래 방향으로만 `.Instance` 직접 호출. 계층 순서는 `~UI`/`~View` → `~System` → `~Creator` → Logic → Data. (`~System` → `~Creator`는 View 생성·반납 요청만)
- **알림**("~됐다", 발행자는 구독자를 모름): C# `Action` 이벤트. 아래 계층이 위로 알릴 때는 이벤트만 쓴다.
- 이벤트 선언은 `public event Action<...> OnXxx;`. 외부에서 `Invoke`하지 않고, 이벤트 종류마다 발행자는 한 곳이다.
- 구독은 `OnEnable`, 해제는 `OnDisable`에서 대칭으로 한다.
- 구독자는 읽기 전용 스냅샷만 받는다. 구독자끼리 실행 순서에 의존하지 않는다.
- `Awake`에서 다른 System의 `.Instance`를 쓰지 않는다(`Start`/`OnEnable` 이후).
- 아래 계층 → 위 계층 직접 호출 금지. `~UI`가 모델(`GridModel` 등)을 직접 수정하지 않는다.
- 단순 조회(`GameBalanceSO` 읽기, 읽기 전용 스냅샷 조회)는 `.Instance` 직접 접근을 허용한다.

## 7. 매직넘버

- 게임플레이 수치(인원, 인구 상한, 인접 보너스, 빙고 버프, 데미지, 확률 등)는 코드에 리터럴로 두지 않고 SO 필드 또는 `[SerializeField]`로 노출한다.
- 모든 곳이 공유하는 규칙 상수만 이름 있는 `const`로 둘 수 있다.

## 8. 열거형

- 멤버는 전부 ALL_CAPS (단어 구분 `_`). 예: `BlockDirection.VERTICAL`.
- 접미사는 `~Type`/`~Mode`/`~State`. 접두사 `E` 금지.
  - **예외 — `~Style`**: 같은 대상에 이미 `~Type` 열거형이 있고, 그것과 별개로 표시 모양(글자 크기·배치)을 구분할 때만 쓴다. 예: `PopupLineType`(줄 색) / `PopupLineStyle`(줄 모양).
- SO 데이터나 계산 분기의 구분자로 쓰이는 열거형은 고정 계약이다. 기존 멤버명은 바꾸지 않고 확장만 한다.
- 소비하는 코드가 없는 열거형은 만들지 않는다.

## 9. SO 데이터 형태

- 클래스명은 `~SO` 접미사. 예: `UnitClassSO`, `WeaponItemSO`.
- `[CreateAssetMenu(menuName = "Data/...")]` + `[field: SerializeField] public X Prop { get; private set; }`.
- **SO는 데이터만 들고 동작은 넣지 않는다.**
- SO와 SO에 들어가는 `[Serializable]` 행의 필드에는 인스펙터 호버 설명을 한글로 단다: `[field: SerializeField, Tooltip("…")]`. 무엇인지 + 단위(초·칸·%·배율·월드 단위 등) + 필요하면 범위·특이값(예: "0 = 무제한")을 쓰고, 아직 게임에서 쓰지 않는 필드는 그렇다고 적는다. 필드 설명은 `//` 주석 대신 Tooltip 한 곳에만 둔다.
- 스프라이트·프리팹은 SO가 참조한다 (아트 교체 대비). 단, 풀링되는 월드 View 프리팹(`UnitView`·`EnemyView`·`DropView`·`DamageTextView`)과 토스트 프리팹(`ToastMessageUI`)은 종류당 1개 공용으로 `~Creator`가 참조하고, UI 창·반복 요소 프리팹(`Prefabs/UI`)은 그것을 쓰는 `~UI`가 `[SerializeField]`로 참조한다. 이때 직업·적별 외형은 SO의 `Sprite`가 담당한다(색·크기는 이미지에 담음).
- 스크립트 정의와 `.asset` 인스턴스 폴더는 분리한다.

## 10. 위반 사례 체크리스트

기존 코드를 정리할 때 쓰는 표. 위반을 발견해도 고치라는 요청이 없으면 조용히 고치지 말고 여기에 기록한다.

| # | 규약 | 위반 파일:라인 |
|---|---|---|
| — | (아직 없음) | — |
