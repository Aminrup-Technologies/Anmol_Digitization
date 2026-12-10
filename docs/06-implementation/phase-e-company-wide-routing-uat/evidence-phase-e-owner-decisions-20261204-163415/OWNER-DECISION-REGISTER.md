# Owner Decision Register — OD-02 / OD-04 / OD-05 / OD-06

| Field | Value |
| --- | --- |
| Pack | `evidence-phase-e-owner-decisions-20261204-163415` |
| Date | 2026-12-04 16:34 +05:30 |
| Basis | `evidence-phase-e-closure-readiness-20261204-162832/` (+ cited upstream packs) |
| Nature | Authorization templates only — **no owner selection filled by agent** |
| Appsuat UAT | **Not GO** |
| Phase E closed | **No** |

## Decision table

| ID | Topic | Detail file | Owner must | Blocks | Status |
| --- | --- | --- | --- | --- | --- |
| OD-02 | Appsuat artifact SHA + deploy auth | `ARTIFACT-APPROVAL-RECORD.md` + `APPSUAT-RELEASE-CHECKLIST.md` | Select **one** exact SHA (C1/C2/C4); authorize IIS replace; require live hash | Formal appsuat E2E | **OPEN** |
| OD-04 | Company default / IT HOD | `OD-04-HOD-DECISION.md` | Designate group; name business owner; authorize reversible flag; supply roster EmpCodes | HOD fallback acceptance | **OPEN** |
| OD-05 | Agent>group same-leaf proof | `OD-05-ROUTING-PRECEDENCE-DECISION.md` | Choose **A** temp dual map + UI test **or** **B** rules acceptance | Precedence matrix row | **OPEN** |
| OD-06 | Cross-company denial standard | `OD-06-CROSS-COMPANY-TEST-DECISION.md` | Choose **A** / **B** / **C** as reproduced | UI cross-tenant proof (unless C) | **OPEN** |

## Already closed (context only — not reopened)

| ID | Status | Note |
| --- | --- | --- |
| OD-01 localhost | Localhost gap-closure under `ABFFCFBB…` | Does **not** approve appsuat |
| OD-03 Option B | PASS via SR26120010 / AHO540 | Dual AHO420 path optional |
| OD-07 Fail Create | PASS | Software path |
| OD-08 Fresh SR | PASS | SR26120010 |

## Remaining Phase E closure criteria

Phase E may be considered for closure only when **all** of the following are true and evidenced:

1. **OD-02** complete: approved SHA deployed to appsuat; live hash matches; CreateTicket remediation smoke PASS.
2. Formal **appsuat** IR/SR E2E pack executed under that SHA (separate authorized run).
3. **OD-04** disposition recorded (config+test executed, **or** written deferral of HOD from Phase E scope).
4. **OD-05** Option A executed or Option B accepted in writing.
5. **OD-06** Option A/B executed or Option C accepted in writing.
6. Owner issues an explicit Phase E closure statement (not inferred from localhost PASS).

## Constraints observed this pack

Read-only. No source/config/DB/mapping/ticket/permission changes. No deploy, IIS restart, SQL write, or migration. Prior evidence intact. Working-tree short-status **62** preserved. No stage/commit/push.
