# Owner Decisions Required — Post Gap-Closure

Read-only. Do not implement these decisions in this assessment pack.

| ID | Decision | Evidence | Owner action (exact) | Dependency | Closure impact | Status |
| --- | --- | --- | --- | --- | --- | --- |
| OD-01 | Localhost vs candidate SHA | `DLL-PROVENANCE-REPORT.md`; gap-closure `DLL-IDENTITY.txt` | Confirm ABFFCFBB remains localhost-only approved; for any **non-localhost** target, name the exact SHA | Release control | Localhost UAT identity settled for gap-closure; does **not** approve appsuat | Localhost **done**; appsuat **OPEN** |
| OD-02 | Appsuat DLL replace | Gate pack `…153412/`; DeployPackages `5576B73C…` | Approve **exact** deploy SHA (`5576B73C…` **or** new Release SHA); authorize IIS replace; require post-deploy live hash | OD-01 disposition for target SHA | Blocks formal appsuat E2E and Phase E close | **OPEN** |
| OD-03 | SR approval access | SR26120010 Manager AHO540 | No further action if Option B accepted as Phase E standard; else still authorize AHO420 for dual-approver proof | Controlled accounts | Dual Manager+ITHead sequential path optional if Option B accepted | **PASS** (Option B) |
| OD-04 | Company IT HOD / `IsCompanyDefault` | `ROUTING-GAP-TEST-PLAN.md` §1 | Designate group (not activate Group 2 without explicit decision); name business owner; authorize reversible config change ticket | Config change outside assessment | Blocks HOD fallback acceptance | **OPEN** |
| OD-05 | Agent-vs-group dual leaf | No dual maps in Co 1094 | Choose: (A) temp dual map on UAT leaf + UI test + rollback, **or** (B) accept `SupportGroupRules` / unit evidence | Config **or** policy | Conditional Phase E routing matrix row | **OPEN** |
| OD-06 | Cross-company denial standard | `CROSS-COMPANY-NEGATIVE-TEST-PLAN.md` | Choose A temp other-co user · B multi-tenant DB · C code+automated test only | Data / policy | Blocks UI-proven cross-tenant denial unless C accepted | **OPEN** |
| OD-07 | Fail Create execution | `…160908/FAIL-CREATE-TEST.md` | None remaining for Software Fail Create | — | Fail Create row closed | **PASS** |
| OD-08 | Fresh SR fulfilment | `…160908/SR-APPROVAL-FULFILMENT-TEST.md` | None remaining for Option B path | — | SR lifecycle closed on localhost | **PASS** |

## Explicit non-decisions (still constrained)

- Do not activate Pan India Infra Team (Group Id **2**) without a separate explicit Phase E decision.
- Do not mutate smoke tickets IR26120012 / SR26120008 or rejected SR26120009 for approve path.
- Do not invent employee mappings or approver matrices.
- Do not close Phase E on localhost evidence alone.
- Do not treat ABFFCFBB as identical to 5576B73C.
