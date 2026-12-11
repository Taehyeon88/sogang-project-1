# 16. 칸 해금 (F23)

> 근거: 가이드 「잠긴 칸 해금 가이드」(`cell_unlock_guide`, 2026-12-12). 잠긴 인벤토리(01장 잠긴 칸)가 선행.
> 유물 조각(14장 `FragmentSystem`)으로 잠긴 칸을 **한 번에 1칸씩** 연다.

## 규칙 (확정)
- 테두리 36칸 중 **어느 칸이든** 해금할 수 있다. 순서·단계 없음.
- 비용(유물 조각) = `CellUnlockBaseCost` + `CellUnlockCostStep` × **지금까지 해금한 횟수** = **50 + 70 × n** (2026-12-12 사용자 확정). 1칸째 50, 2칸째 120, … 36칸째 2500. 36칸 모두 여는 총비용 45,900.
  - 수치는 `GameBalanceSO`, 계산은 `CellUnlockRules.GetCost` 한 곳. 해금 횟수 n은 `InventorySystem.UnlockCount`.
- **저장하지 않는다**(2026-12-12 사용자 결정). 골드·조각처럼 실행 중에만 유지. 가이드의 "저장" 단계는 제외하고, "조각 차감 + 칸 열기"를 `CellUnlockSystem.TryUnlock` 한 메서드에서 처리한다.
- 해금 취소(되돌리기) 없음.

## 흐름
```
잠긴 칸 호버 → 호버 색 + 툴팁 → 클릭 → 해금 팝업(모달) → 예 → 조각 차감·칸 열기 → 해금 연출 → 열린 칸
                                                      └ 아니요 / X / ESC / 어두운 배경 클릭 → 팝업만 닫기
```
- 팝업은 보유량이 모자라도 연다(부족분을 보여 주기 위해). 부족하면 보유 숫자 빨강 + 경고 줄 + **예 버튼 비활성**(불투명도 40%).
- 드래그 중·아이템 메뉴·확인 팝업 중에는 툴팁·팝업을 띄우지 않는다(`LockedCellHoverSystem.CanHover`).
- 팝업이 열려 있는 동안: 호버 강조·우클릭 메뉴(`HighlightSystem.Suppress`)·드래그 입력(`DragDropSystem.ReadInput`)·잠긴 칸 호버를 막는다. ESC는 이 팝업을 **최우선**으로 닫는다. 인벤토리 창이 닫히면 팝업도 닫는다.
- 예 연타: 팝업을 먼저 닫은 뒤 해금하므로 두 번째 호출은 무시된다(차감 1회). 열린 동안 보유량이 바뀌면 숫자·경고·예 버튼을 즉시 다시 계산한다.

## 툴팁 (잠긴 칸 호버)
| 줄 | 내용 | 색 |
|---|---|---|
| 1 | 잠긴 칸 · 1칸 해금 | `#D8B878` |
| 2 | 비용: [조각 아이콘] 유물 조각 N | `#C9C2B0` |
| 3 | 충분: 클릭하여 해금 / 부족: 유물 조각이 부족합니다 | 충분 `#8A8374` · 부족 `#D0766A` |

- 프레임: 충분 `tooltip_frame`(금), 부족 `tooltip_frame_poor`(빨강). 문구·색·프레임은 `LockedCellSkinSO`.
- 호버한 칸: 충분 = `HOVER`(금색 바탕 + **열린 자물쇠** `UnlockableLockSprite`), 부족 = `HOVER_POOR`(`Reject*` 색 재사용, 닫힌 자물쇠). `LockedCellStateType.HOVER_POOR` 추가.
- 같은 칸에 머무는 동안 보유량·비용이 바뀌면(조각 획득, 다른 칸 해금) 호버 색과 툴팁을 다시 낸다(`LockedCellHoverSystem`이 매 프레임 비교).

## 해금 연출 (`GridUI.Render`가 잠김 → 열림 칸을 감지해 오버레이 재생)
| 시점 | 동작 |
|---|---|
| 해금 처리 직후 `UnlockEffectDelay`(0.12초) | 팝업·배경 페이드아웃(`CellUnlockPopupUI.fadeOutDuration`). 칸 위에는 잠긴 바탕·닫힌 자물쇠 오버레이가 그대로 보임 |
| 이후 `UnlockLockFadeDuration` 0.20초 | 열린 자물쇠로 바꿔 `UnlockLockRise`(6px)만큼 떠오르며 사라짐 |
| 이후 `UnlockFlashDuration` 0.35초(정점 0.10) | `UnlockFlashSprite` 빛 0 → 최대 → 0 (일반 알파 합성, 가산 합성은 아님) |
| `UnlockFillFadeStart` 0.08초부터 0.20초 | 잠긴 바탕이 사라지며 열린 칸이 드러남 |
- 오버레이는 칸 상태와 무관한 장식이라 연출 중에도 아이템을 놓을 수 있고 호버도 막지 않는다. 모든 시간은 unscaled.
- 효과음은 미정(15장 SFX 미연결).

## 구성
- Logic: `GridModel.Unlock(cell)`, `CellUnlockRules.GetCost(unlockCount, baseCost, costStep)`.
- System: `FragmentSystem.TrySpend`, `InventorySystem.UnlockCell`·`UnlockCount`, `CellUnlockSystem`(팝업 상태·비용·`TryUnlock`), `LockedCellHoverSystem`(클릭 → 팝업 요청).
- UI: `CellUnlockPopupUI`, `LockedCellTooltipUI.Show(rect, cost, affordable)`, `GridUI.SetLockedHover(cell, affordable)`·해금 연출.
- 에디터: `CellUnlockSpriteImporter`(메뉴 Tools/칸 해금 스프라이트 임포트 설정 — `Art/UI/CellUnlock` @2x 스프라이트 9-slice 일괄 설정).
- 에셋: `Art/UI/CellUnlock/*@2x.png`(1080p 캔버스는 시안 720p의 1.5배라 @2x 사용). 가이드의 `tooltip_frame`은 `Art/UI/LockedCell/tooltip_frame@2x.png`와 같은 파일이라 복사하지 않고 그대로 쓴다.

## 해금이 다른 규칙에 주는 영향 (결정 필요)
- **빙고(06장)**: 줄은 열린 칸만으로 이뤄지므로 해금하면 8칸 줄이 9칸 줄로 늘어 완성이 어려워질 수 있다(예: y=1 행에서 (0,1) 해금 → 9칸 필요). 반대로 잠긴 칸이 `MaxLockedPerLine` 이하가 된 줄은 새로 빙고 줄이 된다. 해금이 손해가 될 수 있는 점을 의도로 볼지 `(결정 필요)`.
- **유물 조건(05장)**: 해금한 테두리 칸은 더 이상 벽이 아니다(`IsUnlocked`로 동적 판정이라 코드 변경 없음). 맨 아래 줄·벽 필수/금지·고립 판정이 해금에 따라 바뀐다.
- **통계(13장)**: 해금도 `OnLayoutChanged`를 발행해 통계 오버레이에 "배치 변경"으로 잡힌다.
- **밸런스**: 총 45,900조각 대비 획득처가 유물 분해뿐이라 후반 비용은 사실상 도달이 어려울 수 있다(별도 검토).

## 범위 밖
- 유물 조각 획득처·획득 표시 UI(14장 분해만 있음), 해금 효과음, 최종 아트(시안 벡터 → 같은 파일명으로 교체), 해금 상태 저장.
