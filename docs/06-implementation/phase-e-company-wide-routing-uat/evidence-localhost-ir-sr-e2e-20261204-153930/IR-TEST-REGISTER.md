# IR Test Register — Localhost E2E 2026-12-04

| Test case ID | Ticket | Requester | Category path | Expected route | Actual route | Expected status | Actual status | Actor | Audit | Result | Evidence |
|---|---|---|---|---|---|---|---|---|---|---|---|
| IR-01 | IR26120013 | AHO526 (via Switch User from AHO445) | Network > Wi-Fi > Unable to Connect | Ticket number + New | IR26120013 New | New | New | AHO526 | Created → New, Actor AHO526, Co 1094 | **PASS** | `screenshots/IR-01-created-detail.png` |
| IR-02 | IR26120013 | AHO526 | Network category mapping | Assignee AHO523; group null; Co 1094; Branch 6 | AHO523; null; 1094; 6 | Routed | Routed | system | — | **PASS** | DB + UI Assignee Dinabandhu Adhikary |
| IR-03 | IR26120013 | AHO526 / AHO523 | — | Requester sees ticket; agent can open; Cancelled-only for requester | Observed; agent full actions; BS522 denied access | Visible | Visible | AHO526/AHO523 | — | **PASS** | Requester Cancelled-only; agent In Progress options; wrong switch BS522 “Ticket not found” |
| IR-04 | IR26120013 | — | — | New→In Progress by assignee | StatusChange New→In Progress | In Progress | In Progress | AHO523 | Actor AHO523, Co 1094 | **PASS** | `screenshots/IR-04-in-progress.png` |
| IR-05a | IR26120013 | — | — | Reassign without reason blocked | Message “Reassignment requires a reason”; assignee unchanged | Blocked | Blocked | AHO523 | No reassignment row | **PASS** | UI message + DB still AHO523 |
| IR-05b | IR26120013 | — | — | Reassign AHO523→S522 with reason | Assignee S522; audit Reassignment | In Progress | In Progress | AHO523 | Old AHO523 New S522 Detail reason Co 1094 | **PASS** | DB audit |
| IR-06 | — | — | — | Approval Reject on IR | Reject UI not shown for IR New/In Progress (approval-only) | N/A | N/A | — | — | **NOT PERFORMED** | Policy: `RejectTicket` requires Pending Approval |
| IR-07a | IR26120013 | — | — | In Progress→Resolved + resolution text | Resolved | Resolved | Resolved | S522 | StatusChange + Detail resolution text | **PASS** | DB audit |
| IR-07b | IR26120013 | AHO526 | — | Requester Closed from Resolved | Closed | Closed | Closed | AHO526 | StatusChange Resolved→Closed | **PASS** | DB audit |

## Preserved smoke (read-only)

| Ticket | Note |
|---|---|
| IR26120012 | Not mutated; still StatusId 1 / AHS1767 |

## IR totals

PASS **7** (including IR-05a/b) · FAIL **0** · BLOCKED **0** · NOT PERFORMED **1**
