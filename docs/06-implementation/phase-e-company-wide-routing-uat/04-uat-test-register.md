# IR / SR / ROUTE UAT test register

Target: `appsuat.anmolindustries.com` after schema + app cutover.  
**No case is marked PASS in this pack** — execution is operator-owned.

## Additive notice — formal checklist + D2/D3/D5 (2026-12-05)

The operator-facing formal IR/SR checklist is
`evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md`.
Owner decisions D2/D3/D5 are recorded in
`evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md`.

| This register | Formal effect |
| --- | --- |
| **ROUTE-01** Fail Create | **Superseded** by formal **UAT-05** (D2 Option B). Do not clear Group 3 company default. |
| **HOD-DEFAULT** blocked row | Unblocked for config by OD-04; live proof = **UAT-05**. |
| Peer / CR rows | Unchanged — still out of scope. |

Historical rows below are **preserved** and not rewritten to PASS.

## IR — individual agent route

| ID | Steps | Expected | Result |
| :--- | :--- | :--- | :--- |
| IR-01 | Create IR: Parent Storage (8) → Category NAS (14) → Item New Shared Storage (18). Use authorised UAT requester. Prefer requester whose branch ≠ agent branch 1965 / mapping historical branch 6 if available; do not invent employees. | Ticket created; AssigneeCode=`AHS1767`; SupportGroupId null | *pending* |
| IR-02 | Inspect ticket CompanyId / agent company | Both 1094; cross-branch assignment accepted | *pending* |
| IR-03 | As AHS1767 open list/detail; process allowed actions for assigned IR | Visibility and processing OK | *pending* |
| IR-04 | Resolve → reopen within permitted window → resolve again → close | Existing workflow unchanged | *pending* |
| IR-05 | Compare ticket BranchId to requester BranchId at create | Unchanged reporting BranchId | *pending* |

## SR — Support Group fallback

| ID | Steps | Expected | Result |
| :--- | :--- | :--- | :--- |
| SR-01 | Create SR under Server (Parent 6) e.g. Windows (11) or Physical Server (12) | SupportGroupId=`1`; AssigneeCode null | *pending* |
| SR-02 | Inspect seeded approvals | Manager + IT Head requirements unchanged for SR | *pending* |
| SR-03 | Complete required approvals | Ticket remains group-available (New / unassigned or as rules dictate); SupportGroupId still 1 | *pending* |
| SR-04 | As AHO523 claim the group ticket | AssigneeCode=AHO523; status **not** auto In Progress solely from claim | *pending* |
| SR-05 | Process/complete SR through existing workflow | Completes normally | *pending* |
| SR-06 | Confirm requester BranchId; confirm historical Group 1 tickets IR26110018 / IR26120009 / IR26120010 unchanged | No historical rewrite | *pending* |

## Routing negative

| ID | Steps | Expected | Result |
| :--- | :--- | :--- | :--- |
| ROUTE-01 | Create ticket under Non-SAP Apps (1) → Printer (1) (or Software) while no `IsCompanyDefault` group exists and no agent/group mapping covers the node | Clear configuration error; **zero** new ticket / approval / partial business rows | *pending* — **superseded 2026-12-05 (D2 Option B):** with Group 3 company default retained, execute formal **UAT-05** instead; do not clear `IsCompanyDefault` |

## Explicitly BLOCKED / out of scope this cycle

| ID | Reason |
| :--- | :--- |
| PEER-REASSIGN-LIVE | Group 1 has only AHO523; no second approved member. Automated `CanGroupMemberReassignMember` tests cover the rule. |
| HOD-DEFAULT | IT HOD identity/roster outstanding; do not invent group. **Additive 2026-12-05:** OD-04 Group 3 exists and is retained (D2); live fallback proof is formal UAT-05 — this BLOCKED row is historical. |
| PAN-INDIA | Group ID 2 must remain inactive/unmapped. |
| CR-FUNC | CR functional UAT deferred; shared resolver covered by unit tests. |
