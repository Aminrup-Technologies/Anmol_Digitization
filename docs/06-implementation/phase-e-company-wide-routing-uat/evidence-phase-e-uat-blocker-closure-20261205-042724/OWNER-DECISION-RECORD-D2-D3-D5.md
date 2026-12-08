# Owner Decision Record — Phase E Formal UAT Blockers D2 / D3 / D5

| Field | Value |
| --- | --- |
| Pack | `evidence-phase-e-uat-blocker-closure-20261205-042724` |
| Recorded | 2026-12-05 ~04:27 IST |
| Basis | Owner-approved decisions in the Phase E UAT Blocker Closure task |
| Prior discrepancy source | `evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/FORMAL-IR-SR-UAT-PREPARATION-REPORT.md` §7 |
| Formal checklist | `…191813/TESTER-CHECKLIST-IR-SR.md` (updated this pack) |
| Nature | Documentation only — no mapping, Group 3, SQL write, deploy, or ticket mutation |

## Decisions adopted (owner)

| ID | Decision | Formal UAT effect |
| --- | --- | --- |
| **D2** | **Option B** — UAT-06 is superseded by UAT-05. Retain Group 3 as the active company-default group. | UAT-06 → **NOT TESTED** (superseded). Do **not** clear `IsCompanyDefault` on Group 3. Unmapped leaves are proven via **UAT-05** (route to Group 3), not Fail Create. |
| **D3** | Accept existing **OD-05 Option A** execution evidence **and** **Option B** unit-test evidence. | UAT-04 live Appsuat dual-map retest **not required**. UAT-04 → **NOT TESTED** with accepted prior evidence citations (not Appsuat PASS). |
| **D5** | **Option C** — accept code/unit-test evidence; mark live UI test **NOT TESTED** with the approved rationale. | UAT-12 → **NOT TESTED** (live cross-company UI). FreeBuff reviews code/tests in this pack. |

## Evidence support summary (verified this session)

| Decision | Supports? | Cited evidence (preserved; not rewritten) | This-session verification |
| --- | --- | --- | --- |
| D2 | **Yes** (strategy) | Prep D2 row; Group 3 default in `uat-db-baseline-snapshot.md`; OD-05 post-rollback `company_default_fallback_verification.md` (SupportGroupId **3**, not Fail Create); `SupportGroupRules.ResolveDispatch` company-default step | Read-only UAT: Group 3 Active + `IsCompanyDefault=true`; orphan count **32**; OD-05 map Id 11 inactive; group map Id 2 inactive |
| D3 | **Yes** (acceptance of prior packs) | `…od05-option-a-execution…/od05_execution_report.md` **PASS** IR26120014; `…post-commit-build…/support-group-summary.txt` **88 PASS**; `ParentCategoryAgentBeatsAllGroupMappings` in `tests/ITSM.SupportGroupTests/Program.cs` | Prior packs read; unit suite **not re-run** this session (quoted record) |
| D5 | **Yes** (Option C standard) | `TicketUpdateService.ReassignTicket` same-`CompanyId` gate; `SupportGroupRules` / `ItsmTicketAccess` company-scoped membership; `CrossCompanyAndCrossGroupReassignDenied` (+ assignment twin); OD-06 Option C template | Active users: **2601** @ CompanyId 1094; **196** Active with `CompanyId IS NULL`; **0** Active with `CompanyId ≠ 1094` |

## Explicit non-decisions (remain open / observational)

| ID | Status | Note |
| --- | --- | --- |
| D1 | **Open (doc hygiene)** | Post-migration checklist still says “No company default yet”; DB has Group 3 default. Additive notice only — not silently rewritten. Group 3 retention is confirmed by **D2**. |
| D4 | **Open (observation)** | Residual `BranchId=6` on active maps — confirm multi-branch create still company-wide during live UAT. |
| D6 | **Open (observation)** | Six historical `SupportGroupId=1` tickets (not three). Preserve all; do not “fix” counts. |

## What this record does **not** assert

- Formal Appsuat IR/SR UAT execution **PASS** (UAT not started).
- Live UAT-05 company-default create result (still a remaining tester task).
- Live cross-company UI denial **PASS** (explicitly **NOT TESTED** under D5).
- Any change to Group 3 membership, `IsCompanyDefault`, or OD-05 inactive maps.

## Related prior OD records (not replaced)

| Prior pack | Relationship |
| --- | --- |
| `…owner-decisions-20261204-163415/` | OD-05 / OD-06 templates were **OPEN** there — preserved. |
| `…it-hod-roster-prep-20261204-173401/owner_decision_register.md` | Earlier OD-05 Option B + OD-06 Option C approvals recorded; formal prep still listed D3/D5 blockers until this owner closure. |
| `…od05-option-a-execution-20261204-175630/` | Option A UI evidence accepted under **D3** — pack unchanged. |

## Constraints observed

Read-only source + SELECT verification. Documentation under this new directory + updates to the formal checklist / additive notices only. No stage/commit/push/stash/reset. Pre-existing dirty working tree preserved.
