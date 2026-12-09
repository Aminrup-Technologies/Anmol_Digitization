# ITSM Phase 1B — Post–Gate 1 UAT Readiness Report

**Date:** 08-Dec-2026  
**Mode:** Read-only readiness (no UAT execution by the agent; no code/deploy/push)

## Repository safety

| Item | Value |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` |
| Gate 1 commit present | **Yes** (HEAD = Gate 1 commit) |
| Message | `feat(itsm): enforce agent eligibility and queue access rules` |
| Unrelated dirty/untracked | **Preserved** (`Web.config`, `ClaimAuditorRouting.cs`, `login.aspx.cs`, script `033_…`, evidence trees, etc.) |
| Push / deploy / DB mutation this task | **None** |

## Existing UAT cases reviewed

| Artefact | Finding |
|---|---|
| Master register `itsm_phase1b_complete_uat_test_register_2026_12_04.csv` | No dedicated SR26120025 / IR26120029 rows. Related: R4-01 PASS, R5-04 PASS (UI only), R6-05 BLOCKED |
| Pending retest pack 08-Dec (`evidence-appsuat-phase1b-pending-20261208/`) | Did not cover SR26120025 / IR26120029 |
| Tester observation `ITSM_UAT_8-12-26.docx` | Source of SR26120025 / IR26120029 findings (investigation); file not present under Downloads at this readiness check |
| Owner Decision A (R6-05 Admin/Manager) | Still pending paper — **not** Gate 1 agent eligibility |

Phase 1B UAT remains **incomplete**. No PASS claimed for Gate 1 on the priority tickets.

## Retest package

Full steps: `UAT-RETEST-INSTRUCTIONS-GATE1.md` (this folder).

### Exact priority cases

1. **G1-SR25** — SR26120025 (or synthetic): eligible Agent assignment; reject non-`ITSM_Agent` reassignment; assignee unchanged; Group Lead behaviour on agent-path; My Queue / actions; full audit.  
2. **G1-IR29** — IR26120029 (or synthetic): mapping to Active same-company `ITSM_Agent`; My Queue discovery; ineligible cannot receive agent-path assign; audit.

### Required identities / roles

- Switch User host (e.g. AHO445)  
- Eligible `ITSM_Agent` assignee  
- Ineligible Active same-company non-agent (negative)  
- Group Lead (deny on group-less agent path)  
- Requester (IR create)  
- Hosting verifier (build SHA includes `6d764b7…`)

### Evidence required for PASS

Browser screenshots + users + IST timestamps + environment host + **confirmed Gate 1 build SHA**; rejection text; audit history; optional read-only DB role/assignee/company corroboration. Tester fills Actual / Evidence / Date / Environment / User / Remarks.

### Known blockers / dependencies

1. Appsuat must run Gate 1 build (not yet pushed/deployed by Gate 1 commit task).  
2. Live confirmation of who holds `ITSM_Agent`.  
3. Ticket state currency of SR26120025 / IR26120029.  
4. Separate Phase 1B blockers unchanged: R6-05 owner Decision A, Sales East fixture, Pan India CFG, R6-09 peer fixture.

## Explicit non-claims

- UAT **not** executed by this readiness task.  
- UAT **not** passed.  
- Production Go-Live **not** approved.
