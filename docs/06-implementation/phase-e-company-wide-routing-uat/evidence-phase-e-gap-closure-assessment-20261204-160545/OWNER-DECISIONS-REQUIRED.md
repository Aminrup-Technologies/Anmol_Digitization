# Owner Decisions Required — Phase E Gap Closure

Do not implement these decisions in the assessment task. Each is an authorization gate.

| ID | Decision | Options | Blocks |
|---|---|---|---|
| OD-01 | Localhost runtime hash for next UAT | Approve **ABFFCFBB…** as successor **or** authorize fresh Release rebuild and approve the new SHA | Release identity |
| OD-02 | Appsuat DLL replace (separate from localhost) | Approve deploy of **5576B73C…** (`D:\DeployPackages\bin`) **or** approve a named successor SHA | Formal appsuat E2E |
| OD-03 | SR full approval path access | **A:** Add **AHO420** to controlled credentials; **B:** Accept single-approver path via requester with RM=AHO540 (AHO445/AHO523/B0704) without AHO420 | SR-03/05/06 |
| OD-04 | Company IT HOD / `IsCompanyDefault` | Designate group (not Group 2) + authorize reversible flag/config; name business owner | HOD fallback scenario |
| OD-05 | Agent-vs-group dual-leaf proof | Authorize temporary dual mapping on a UAT leaf **or** accept rules/unit evidence as sufficient | Precedence UI proof |
| OD-06 | Cross-company negative test | **A:** Temp other-company user on AnmolDristiDev; **B:** Multi-company DB; **C:** Accept code-path + automated test only | Cross-company UI proof |
| OD-07 | Fail Create execution | Authorize create-attempt tests on Software / Non-SAP Apps (expect fail; no ticket persist) | Fail Create evidence |
| OD-08 | New SR ticket creation | Authorize new SR(s) on AnmolDristiDev for approval/fulfilment (not `SR26120009`) | SR lifecycle completion |

## Explicit non-decisions (already constrained)

- Do not activate Pan India Infra Team (Group Id **2**).
- Do not mutate smoke tickets `IR26120012` / `SR26120008` or rejected `SR26120009` for approve path.
- Do not invent employee mappings or approver matrices.
- Do not close Phase E on localhost alone.
