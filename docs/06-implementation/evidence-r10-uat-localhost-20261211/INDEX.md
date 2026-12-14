# R10 UAT Localhost Evidence Pack — Index

**Pack date:** 2026-12-11  
**Repository:** `D:\PersonalRnD\AminrupWorks\Anmol_Digitization`  
**Branch / HEAD:** `Aug26_AILWorks_AmimnrupSupport` / `4bc1456dfed32d486522131d8d0c517b2ebcdf4b`  
**Scope:** Mandatory SR/CR approval routing (WHO-1 dated 2026-12-11), HIGH-1 dual rows, LOW-1 Manager-first selection, CreateTicket visibility, UAT localhost smoke.

## Contents

| File | Role |
| :--- | :--- |
| `INDEX.md` | This index |
| `R10_UAT_LOCALHOST_SMOKE_REPORT_20261211.md` | Primary UAT smoke case matrix and ticket references (retained; additive sections appended 2026-12-11) |
| `R10_RELEASE_READINESS_20261211.md` | Factual release-readiness assessment |
| `R10_STATUS_TRANSITION_NOTE_20261211.md` | Why final approval yields `New` vs `In Progress` |
| `01-approval-config.png` | ApprovalConfig mandatory flags + visibility (screenshot) |
| `02-create-ticket-visibility-IR-SR-only.png` | CreateTicket request types IR+SR only (screenshot) |

## Related repository sources (not overwritten)

| Path | Use |
| :--- | :--- |
| `docs/itsm-r8-r10-owner-decision-register.md` | Owner decisions incl. 2026-12-11 addenda (KEY-1…R10-7, D1, QUEUE-1, CR-ELIG-1); FreeBuff GAP status |
| `docs/itsm-r10-consolidated-implementation-delta-20261211.md` | Implementation delta + GAP-01…GAP-08 + P0–P2 workstreams |
| `docs/itsm-r10-configurable-approval-plan.md` | R10 plan + HIGH-1 / mandatory matrix notes |
| `docs/itsm-r8-r10-freebuff-second-review.md` | Earlier FreeBuff plan review (PASS WITH CONDITIONS) — **not** the 2026-12-11 ACCEPT disposition |
| `tests/ITSM.ApprovalRulesTests/` | Pure approval-rule suite |
| `tests/ITSM.SlaTests/` | Includes R10 normalize/seed cases |
| `tests/ITSM.ApprovalSeedingIntegrationTests/` | EF6 LocalDB CreateTicket / sequential approve |

## Environment identity (UAT smoke)

| Item | Value |
| :--- | :--- |
| Application URL | `http://localhost:53713/` |
| Database | `AnmolDristiDev` |
| CompanyId | **1094** |
| Host account | AHO445 (Switch User for role actors) |
| IT Head | AHO540 |

## Integrity notes

- This pack consolidates **observed** localhost UAT results and prior session build/test outcomes. It does **not** invent PASS rows.
- Outstanding register decisions remain **Pending** unless a dated owner entry already exists.
- No LIVE connection, deployment, commit, or source change is part of this consolidation.
