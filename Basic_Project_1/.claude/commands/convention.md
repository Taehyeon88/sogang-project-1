---
description: Docs/convention.md 기준 코드 위반 점검 (검토만, 자동 수정 없음)
argument-hint: "[검사할 파일/폴더 경로 — 생략 시 현재 git diff]"
allowed-tools:
  - Read
  - Grep
  - Glob
  - Bash(git diff:*)
  - Bash(git status:*)
disable-model-invocation: true
---

`Docs/convention.md`를 읽고, 각 절(네이밍 / 필드·프로퍼티 / 메서드 구성 / 동시성·주석 / 폴더 위치 / 인프라 / 매직넘버 / 열거형 / SO 데이터 형태)을 기준으로 아래 대상 코드를 점검한다.

**점검 대상**
- `$ARGUMENTS`가 있으면 그 파일/폴더만 점검한다.
- 없으면 `git diff HEAD` 중 `.cs` 파일만 점검한다. 변경분이 없으면 "점검할 변경 사항 없음"이라고만 답하고 끝낸다.

**절대 하지 말 것**
- 코드와 문서를 수정하지 않는다.
- 위반이 아닌 걸 억지로 찾아내지 않는다 — 근거 없는 지적 금지.

**보고 형식**

| 규약 | 위반 파일:라인 | 설명 |
|---|---|---|
| ... | ... | ... |

위반이 없으면 표 없이 "위반 없음"이라고만 답한다.
