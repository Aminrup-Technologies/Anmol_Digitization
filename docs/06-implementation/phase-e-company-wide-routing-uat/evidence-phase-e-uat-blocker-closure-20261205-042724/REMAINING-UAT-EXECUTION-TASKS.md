# Tester Final Execution Sequence — Remaining Formal IR/SR UAT

| Field | Value |
| --- | --- |
| Environment | `https://appsuat.anmolindustries.com` |
| Tenant | CompanyId **1094** |
| Deployed DLL (owner-verified) | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Checklist | `…formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` |
| CR | **Excluded** |
| Do not modify | Group 3 / `IsCompanyDefault` / OD-05 inactive maps Id 11 & group map Id 2 |

## Pre-flight (before any create)

1. Confirm credentials / Switch User path for AHO445, AHO540, AHO523, AHS1767 (and optional AHO526).
2. Record orphan-unassigned count — expect **32** (UAT-16 baseline).
3. Confirm Software / Password Reset maps Id 11 and group map Id 2 remain **inactive** (needed for UAT-05).
4. Confirm Group 3 still company default (D2 — do **not** clear).
5. Open a fresh evidence folder for this execution session (do not overwrite historical packs).

## Cases already dispositioned (do not re-open without new owner auth)

| Case | Status | Action for tester |
| --- | --- | --- |
| UAT-04 | **NOT TESTED** (D3) | Cite OD-05 Option A IR26120014 + Option B unit pack; **no** temp dual maps |
| UAT-06 | **NOT TESTED** (D2) | Superseded by UAT-05; do **not** clear Group 3 default |
| UAT-12 | **NOT TESTED** (D5) | Cite FreeBuff pack / Option C rationale; do **not** invent other-company users |

## Recommended live sequence

| Step | Case | Focus | Minimum evidence |
| --- | --- | --- | --- |
| 1 | **UAT-01** | IR Storage / NAS / New Shared Storage → AHS1767 | Ticket #; Create + Detail screenshots; AssigneeCode |
| 2 | **UAT-02** | Network parent agent → AHO523 | Ticket #; taxonomy + assignee |
| 3 | **UAT-05** | Unmapped Software leaf → **SupportGroupId 3** | Ticket #; SupportGroupId **3**; assignee empty (**critical after D2**) |
| 4 | **UAT-03** | SR Server → SupportGroupId 1 | Ticket #; group queue |
| 5 | **UAT-07** | Option B SR approve (AHO540) → claim → resolve → close | Fresh ticket (not Rejected SR26120009); audit trail |
| 6 | **UAT-08** + **UAT-09** | Reject with reason; reject empty blocked | Two observations (may share setup SR) |
| 7 | **UAT-10** | Group claim / In Progress (AHO523) | Before/after assignee |
| 8 | **UAT-11** | Same-company reassign with reason | Ticket #; reason; audit (or note optional if time-boxed) |
| 9 | **UAT-13** | IR resolve → close | Resolution + Closed screenshots |
| 10 | **UAT-14** | Audit completeness on all new tickets | Per-ticket audit screenshots |
| 11 | **UAT-15** | CompanyId 1094 isolation | Tenant banner + list screenshots |
| 12 | **UAT-16** | Orphan count after session | After count must remain **32** unless owner-authorized delta |

## Optional (not required for D2/D3/D5 closure of blockers)

| Item | Note |
| --- | --- |
| Full Manager→IT Head (AHO420 / AHO526) | OD-03 Option A — optional; Option B path preferred |
| FreeBuff unit re-run | Independent; see FreeBuff pack |
| Multi-branch create under residual BranchId=6 maps | Addresses open **D4** observation |

## End-of-session gates

- [ ] No CR created  
- [ ] Group 3 default untouched  
- [ ] OD-05 temp maps still inactive  
- [ ] Orphan count recorded before/after  
- [ ] UAT-04 / UAT-06 / UAT-12 left as **NOT TESTED** with decision citations  
- [ ] No PASS recorded without observed evidence  
- [ ] Overall Appsuat IR/SR verdict recorded only after live cases complete  

## Evidence gaps that remain even after a clean live run

These are **not** cured by D2/D3/D5 alone:

1. Live Appsuat dual-map precedence (waived).  
2. Live Fail Create with company default cleared (waived / superseded).  
3. Live cross-company UI denial (waived under Option C).  
4. Unit-test suite freshness if FreeBuff requires a re-run after any later code change.
