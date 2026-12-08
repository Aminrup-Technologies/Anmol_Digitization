# UAT-14 — Audit completeness coverage matrix

| Field | Value |
|---|---|
| Case | UAT-14 |
| Prepared | 2026-12-05 Stage 2A (documentation only) |
| Session pack | `evidence-phase-e-appsuat-uat-session-20261205-043851/` |
| Formal disposition (Stage 1) | **PARTIAL — owner acceptance pending** |
| Scope | Inventory of existing screenshots + execution markdown; no Appsuat re-capture |

Legend: **Y** = retained screenshot or quoted audit table in session markdown that records the field; **N** = not located in this pack; **n/a** = transition not in ticket lifecycle for this UAT.

Screenshot paths are under `screenshots/` unless noted.

## Coverage matrix

| Ticket | Created audit evidence | Subsequent transition evidence | Actor evidence | Timestamp evidence | From → To evidence | Missing / gap |
|---|---|---|---|---|---|---|
| **IR26120018** | **Y** — `UAT-14-IR26120018-audit.png`; `UAT-01-item-level-agent-routing.md` (Created → New) | **n/a** (remained New; no further formal transitions) | **Y** — Created by Kaushik Kumar Majhi in UAT-01 write-up + UAT-14 audit capture | **Y** — write-up / audit capture | **Y** — blank → New | No dedicated UAT-14 markdown before this matrix; EmpCode not on audit UI (name only) |
| **IR26120019** | **Y** — `UAT-14-IR26120019-audit.png`; `UAT-02-parent-category-agent-routing.md` | **n/a** (remained New) | **Y** — Created by Kaushik Kumar Majhi | **Y** | **Y** — → New | Same as IR26120018 |
| **IR26120020** | **Y** — `UAT-14-IR26120020-audit.png`; `UAT-05-company-default-fallback-group3.md` | **n/a** (remained New / Unassigned; Take ownership not executed) | **Y** — Created by Kaushik Kumar Majhi | **Y** | **Y** — → New | Same as IR26120018 |
| **SR26120014** | **Y** — `UAT-14-SR26120014-audit.png`; `UAT-03-group-routing-server-group1.md` | **n/a** for fulfilment (left Pending Approval / Unassigned; claim not executed on this ticket) | **Y** — Created by Kaushik Kumar Majhi | **Y** | **Y** — → Pending Approval | No Approval/Rejection/StatusChange rows expected yet; none captured beyond Created |
| **SR26120015** | **Y** — create noted in `UAT-07-sr-approval-fulfilment.md`; create detail `UAT-07-step1-ticket-detail-SR26120015.png` | **Y** — `UAT-07-step3-SR26120015-approval-audit.png`; `UAT-07-step4-SR26120015-ownership-audit.png`; `UAT-07-step5-SR26120015-InProgress-audit.png`; `UAT-07-step6-SR26120015-Resolved-audit.png`; `UAT-07-step7-SR26120015-Closed-audit.png` | **Y** — actors named in step markdowns + audits (AHO445 / AHO540 / AHO523) | **Y** — step write-ups + audit screenshots | **Y** — Pending→New; Unassigned→AHO523; New→In Progress; In Progress→Resolved; Resolved→Closed | **No** file named `UAT-14-SR26120015-audit.png`; coverage is under UAT-07 case pack only |
| **SR26120016** | **Y** — `UAT-08-09-SR26120016-create-audit.png`; `UAT-09-SR26120016-post-empty-reject-audit.png` (Created-only pre-reject) | **Y** — `UAT-08-SR26120016-rejected-audit.png` (Rejection Pending→Rejected) | **Y** — Kaushik create; Subrat reject | **Y** | **Y** — Created → Pending; Rejection → Rejected | **No** `UAT-14-SR26120016-audit.png`; empty-reject path correctly has **no** Rejection row |
| **SR26120017** | **Y** — `UAT-10-SR26120017-create-audit.png` | **Y** — `UAT-10-SR26120017-approve-audit.png`; `UAT-10-SR26120017-ownership-audit.png`; `UAT-10-SR26120017-InProgress-audit.png` | **Y** — AHO445 / AHO540 / AHO523 in write-ups | **Y** | **Y** — Pending→New; Unassigned→AHO523; New→In Progress | **No** `UAT-14-SR26120017-audit.png`; no Resolve/Close on this ticket (by UAT-10 design) |
| **IR26120021** | **Y** — `UAT-11-IR26120021-create-audit.png` | **Y** — `UAT-11-IR26120021-reassign-audit.png` (Reassignment AHO523→S522) | **Y** — Kaushik create; Dinabandhu reassign | **Y** | **Y** — → New; AHO523→S522 | **No** `UAT-14-IR26120021-audit.png`; remains New after reassign |
| **IR26120022** | **Y** — `UAT-13-IR26120022-create-audit.png` | **Y** — fulfilment audit table + `UAT-13-IR26120022-Resolved-audit.png`; `UAT-13-IR26120022-Closed-audit.png`; In Progress header `UAT-13-IR26120022-InProgress.png` | **Y** — AHO445 / AHO523 in write-ups | **Y** — fulfilment.md timestamps | **Y** — New→In Progress→Resolved→Closed (Closed-audit shows full chain) | **No** dedicated `UAT-13-*-InProgress-audit.png` filename; **No** `UAT-14-IR26120022-audit.png` |

## Summary

| Metric | Count |
|---|---|
| Tickets inventoried | 9 |
| Have Created evidence (screenshot and/or markdown) | 9 |
| Have dedicated `UAT-14-*-audit.png` | 4 (IR26120018–20, SR26120014) |
| Rely on case-pack audits only for transitions | SR26120015–17, IR26120021–22 |
| Complete dedicated UAT-14 screenshot inventory for all tickets | **No** |

## Formal claim

**Do not claim complete UAT-14 audit screenshot coverage.** Case-pack evidence supports Created + critical transitions for later tickets, but the dedicated UAT-14 set is incomplete. Owner acceptance of PARTIAL remains pending.
