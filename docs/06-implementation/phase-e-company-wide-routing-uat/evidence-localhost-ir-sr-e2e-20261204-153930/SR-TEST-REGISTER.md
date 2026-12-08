# SR Test Register — Localhost E2E 2026-12-04

| Test case ID | Ticket | Requester | Category path | Expected route | Actual route | Expected status | Actual status | Actor | Audit | Result | Evidence |
|---|---|---|---|---|---|---|---|---|---|---|---|
| SR-01 | SR26120009 | AHO526 | Server > Windows > Server Provisioning | Ticket + Pending Approval | SR26120009 Pending Approval | Pending Approval | Pending Approval | AHO526 | Created → Pending Approval | **PASS** | `screenshots/SR-01-created-pending.png` |
| SR-02 | SR26120009 | AHO526 | Server group mapping Id 1 | SupportGroupId 1; assignee null; Co 1094; Branch 6 | 1; null; 1094; 6 | Routed | Routed | system | — | **PASS** | DB |
| SR-03a | SR26120009 | — | Approvals | Manager AHO420 + ItHead AHO540 pending | Rows Pending for AHO420, AHO540 | Visible | Visible | — | — | **PASS** (queue rows) | DB TicketApprovals |
| SR-03b | SR26120009 | — | Approve path | Sequential approve to fulfilment | ItHead UI: Reject only; Manager AHO420 **not** in controlled accounts | Approve | Not executed | — | — | **BLOCKED** | Controlled account gap |
| SR-04a | SR26120009 | — | Reject empty | Blocked | “Rejection reason is mandatory…”; still Pending | Blocked | Blocked | AHO540 | No Rejection audit | **PASS** | UI + DB |
| SR-04b | SR26120009 | — | Reject with reason | Terminal Rejected | Status Rejected (8) | Rejected | Rejected | AHO540 | Rejection Pending→Rejected Detail reason Co 1094 | **PASS** | DB audit |
| SR-05 | — | — | Fulfilment after approve | — | — | — | — | — | — | **NOT PERFORMED** | Depends on SR-03b |
| SR-06 | — | — | Resolve/close after fulfilment | — | — | — | — | — | — | **NOT PERFORMED** | Depends on SR-03b/SR-05 |

## Preserved smoke (read-only)

| Ticket | Note |
|---|---|
| SR26120008 | Not mutated; still StatusId 2 / SupportGroupId 1 |

## SR totals

PASS **5** · FAIL **0** · BLOCKED **1** · NOT PERFORMED **2**
