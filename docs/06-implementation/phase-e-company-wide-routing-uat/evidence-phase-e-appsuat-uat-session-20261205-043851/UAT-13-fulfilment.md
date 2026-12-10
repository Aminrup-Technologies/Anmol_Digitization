# UAT-13 — IR resolution and closure (fulfilment)

| Milestone | Status |
|---|---|
| New → In Progress (AHO523) | **Yes** |
| In Progress → Resolved (AHO523) | **Yes** |
| Return → AHO445 | **Yes** |
| Resolved → Closed (AHO445 requester) | **Yes** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~10:08–10:09 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **IR26120022** (`TicketDetail.aspx?id=115`) |
| Processor | AHO523 (Dinabandhu Adhikary) via Switch User |
| Closer | AHO445 (Kaushik Kumar Majhi) — requester |
| Resolution text | `UAT-13 validation completed. Network connectivity issue investigated and resolved.` |

## Transition sequence

| When | Action | Actor | From | To | Detail |
|---|---|---|---|---|---|
| 05-Dec-2026 09:52 | Created | Kaushik Kumar Majhi | | New | IR26120022 |
| 05-Dec-2026 10:08 | StatusChange | Dinabandhu Adhikary | New | In Progress | |
| 05-Dec-2026 10:09 | StatusChange | Dinabandhu Adhikary | In Progress | Resolved | UAT-13 validation completed… |
| 05-Dec-2026 10:09 | StatusChange | Kaushik Kumar Majhi | Resolved | Closed | |

## Observed result

| Field | Observed |
|---|---|
| Final status | **Closed** |
| Assignee | Dinabandhu Adhikary (unchanged) |
| Resolution text retained | **Yes** (detail panel + audit Detail column) |
| Closure TAT | Assigned 09:52 → Closed 10:09; SLA Response recorded; Stopped 10:08 · response recorded |
| Resolution TAT | In Progress 10:08 → Resolved 10:09; **SLA Resolved**; Stopped 10:09 · resolved |
| Toast each transition | Status updated successfully. |

## Evidence

| File | Content |
|---|---|
| `UAT-13-step1-ir-create.md` | Create as AHO445 |
| `UAT-13-step2-switch-user-AHO523.md` | Switch User AHO523 |
| `UAT-13-step3-open-verify-IR26120022.md` | Read-only New verify |
| `screenshots/UAT-13-IR26120022-InProgress.png` | In Progress header + success |
| `screenshots/UAT-13-IR26120022-Resolved.png` | Resolved / resolution + audit (capture) |
| `screenshots/UAT-13-IR26120022-Resolved-audit.png` | Resolved audit / alternate |
| `screenshots/UAT-13-AHO445-return-identity.png` | AHO445 session on Resolved ticket (no impersonation) |
| `screenshots/UAT-13-IR26120022-Closed.png` | Closed header + SLA stopped |
| `screenshots/UAT-13-IR26120022-Closed-audit.png` | Full audit Closed + resolution retained |

## Formal criteria mapping

| Checklist expected | Observed |
|---|---|
| Resolved then Closed | **Yes** |
| Resolution text retained | **Yes** |
| StatusChange audits | **Yes** (New→IP→Resolved→Closed) |
| SLA clocks stop as designed | Response stopped 10:08; Resolution stopped 10:09 · resolved |

## Result

**PASS** for live Appsuat UAT-13 on IR26120022 (observed).
