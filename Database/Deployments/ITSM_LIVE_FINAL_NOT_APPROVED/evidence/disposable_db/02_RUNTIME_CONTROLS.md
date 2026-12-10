# Disposable runtime controls — Phase 2

## Package identity

| Item | Value |
| --- | --- |
| Worktree | `Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package SQL vs manifest | **37/38** — only `evidence/disposable_db/00_EVIDENCE_STATUS.md` diverges (restore evidence update). All stage `.sql` hashes still match. |
| FreeBuff review | `docs/06-implementation/ITSM_FREEBUFF_FINAL_PACKAGE_REVIEW.md` — recommendation 2 (remediate FB-01..07). Owner authorized disposable Phase 2 anyway. |

## Controlled execution copies (FB-06)

Original package SQL files were **not** modified.

Copies under `evidence/disposable_db/runtime/` differ only by:

1. `@ExpectedDatabase` → `AnmolDristi_ITSM_Validation`
2. `@ConfirmApply` → `1` on mutating stages `02`–`09`
3. `@CreateManager` remains `0` (WHO-1 Option A)

Hashes: `runtime/00_RUNTIME_COPY_HASHES.csv`

## Execution tool (FB-07)

`sqlcmd -S <LIVE_MCP_DATA_SOURCE> -d AnmolDristi_ITSM_Validation -I -b`

- `-I` → `QUOTED_IDENTIFIER ON` (filtered indexes)
- `-b` → abort script on severity ≥ 16

## Isolation (disposable environment)

| Control | Action |
| --- | --- |
| Target DB | `AnmolDristi_ITSM_Validation` only (`database_id` 15) |
| LIVE | `AnmolDristi` (`database_id` 5) — no writes |
| SQL Agent | Instance has only `syspolicy_purge_history` — **not disabled** (would affect shared instance / LIVE) |
| App / IIS | No disposable app pool pointed at this DB in this phase — outbound email/SMS/webhooks not exercised |
| Seeds / agents | Templates and UserRole grants **not** applied |
| Ticket rows on disposable | 0 at Phase 2 start |

## Known package defects carried into this run

- FB-01/02/03 fail-open across `GO` — mitigated operationally by ConfirmApply=1 + `-b` + correct DB; not package-remediated
- FB-04 Stage 05 CompanyId index-before-ALTER ordering — **expected FAIL**; stop if observed
