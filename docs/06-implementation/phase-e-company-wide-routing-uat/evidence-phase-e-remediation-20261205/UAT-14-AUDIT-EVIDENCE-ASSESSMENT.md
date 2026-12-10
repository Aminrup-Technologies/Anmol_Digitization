# UAT-14 — Audit Evidence Assessment (Consolidation)

| Field | Value |
|---|---|
| Prepared | 2026-12-05 |
| Mode | Read-only consolidation of existing repository artifacts |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Session pack | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-appsuat-uat-session-20261205-043851/` |
| Prior inventory | `…/UAT-14-audit-completeness-matrix.md` (Stage 2A) |
| Formal checklist | `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` |
| Source review | `TicketUpdateService`, `TicketAuditWriter`, `TicketDetail.aspx` / `.cs`, `SwitchUserHelper` — **no source changes** |

Screenshot paths below are relative to  
`evidence-phase-e-appsuat-uat-session-20261205-043851/screenshots/` unless noted.

Evidence class legend used in the matrix:

| Class | Meaning |
|---|---|
| **UI** | Ticket Detail audit trail screenshot |
| **Case** | Session execution markdown quoting observed audit fields |
| **Src** | Production source behaviour (not a live Appsuat observation) |
| **DB** | Direct database read — **none in this assessment** (SQL not executed) |

---

## 1. Executive result

**UAT-14 remains PARTIAL.**

Formal Appsuat session tickets have substantial **UI + case-pack** audit coverage for Created and for the critical transitions that were actually executed (Approval, Rejection, claim Reassignment, peer Reassignment, StatusChange including Resolve/Close). Gaps that keep the case PARTIAL:

1. Dedicated `UAT-14-*-audit.png` set covers only four tickets (IR26120018–20, SR26120014); other tickets rely on case-pack screenshots.
2. Audit **Actor** column shows **display name only** (`ActorName`); employee code is not shown in the UI audit grid (`TicketDetail.aspx` binds `ActorName`). Codes appear in From/To for reassignment or in Switch User banners / case packs — not as a first-class audit Actor field.
3. **No database** audit dump was retained or re-queried for this consolidation.
4. **Reopen** (`Resolved` → `In Progress`) was **not** executed in formal UAT-01–13; no Appsuat reopen audit screenshot exists in this pack.
5. UAT-04 / UAT-06 / UAT-12 produced **no** formal session tickets (NOT TESTED by owner decision) — no audit rows to assess for those case IDs.

Do **not** mark UAT-14 PASS until owner accepts PARTIAL scope **or** missing items in §5 are closed.

---

## 2. Source behaviour (review only — not live proof)

| Topic | Source fact |
|---|---|
| Audit write | `TicketUpdateService` → `TicketAuditWriter.Add` in the same EF transaction as the mutation; ActionTypes include `Created`, `Reassignment`, `StatusChange`, `Approval`, `Rejection`, … |
| Actor identity | `TicketDetail.aspx.cs` `GetActorCode()` = `Session["WORKMAN"]`; that code is stored as `TicketAuditLog.ActorCode` |
| UI Actor column | `TicketDetail.aspx` BoundField `ActorName` (joined name); **EmpCode not displayed** |
| Empty rejection | `RejectTicket` refuses empty/whitespace reason before mutation (`TicketUpdateService` ~L822+) |
| Switch User | `SwitchUserHelper.HydrateTargetSession` overwrites `Session["WORKMAN"]` with the target employee. Ticket audits therefore attribute to the **impersonated** employee. Original admin is kept under `Original_WORKMAN` for return; separate Switch User file log exists — **not** written into `TicketAuditLog` |
| Reopen semantics | Production `ChangeStatus` Resolved→In Progress writes `StatusChange` (and may add `Reassignment` on ineligible assignee per 2026-12-05 remediation). **Not evidenced** in Appsuat UAT-01–13 screenshots |

---

## 3. Evidence matrix (UAT-01 … UAT-13 applicable events)

Assessments use only values visible in screenshots or explicitly quoted in case markdown. Blank **From** on `Created` is recorded as blank — not inferred.

### 3.1 UAT-01 — IR26120018

| Ticket | Event | Actor | Old (From) | New (To) | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| IR26120018 | Created | Kaushik Kumar Majhi (AHO445 per case pack; code **not** on audit Actor cell) | *(blank)* | New | Detail=`IR26120018` | `UAT-14-IR26120018-audit.png`; `UAT-01-item-level-agent-routing.md` | UI+Case | **PASS** for Created row; **PARTIAL** actor EmpCode on UI |

### 3.2 UAT-02 — IR26120019

| Ticket | Event | Actor | Old | New | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| IR26120019 | Created | Kaushik Kumar Majhi | *(blank)* | New | `IR26120019` | `UAT-14-IR26120019-audit.png`; `UAT-02-parent-category-agent-routing.md` | UI+Case | **PASS** / actor EmpCode **PARTIAL** |

### 3.3 UAT-03 — SR26120014

| Ticket | Event | Actor | Old | New | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| SR26120014 | Created | Kaushik Kumar Majhi | *(blank)* | **Pending Approval** | `SR26120014; IT Head row skipped because that employee is already the Manager approver.` | `UAT-14-SR26120014-audit.png`; `UAT-03-group-routing-server-group1.md` | UI+Case | **PASS** for observed Created semantics |

**SR26120014 From/To note:** Screenshot shows From blank and To `Pending Approval`. Do not reinterpret To as an assignee or SupportGroupId. No Approval/Rejection/claim rows exist for this ticket in the pack (left Pending Approval / Unassigned by design).

### 3.4 UAT-04 — (no formal Appsuat ticket)

| Assessment |
|---|
| **n/a** — checklist **NOT TESTED — D3**; localhost IR26120014 / unit evidence are **not** Appsuat UAT-14 session audit rows |

### 3.5 UAT-05 — IR26120020

| Ticket | Event | Actor | Old | New | Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| IR26120020 | Created | Kaushik Kumar Majhi | *(blank)* | New | (ticket id in detail per UAT-14 capture) | `UAT-14-IR26120020-audit.png`; `UAT-05-company-default-fallback-group3.md` | UI+Case | **PASS** / actor EmpCode **PARTIAL**; Take ownership **not** executed — no claim audit |

### 3.6 UAT-06 — (superseded)

| Assessment |
|---|
| **n/a** — **NOT TESTED — D2**; superseded by UAT-05; no Fail Create ticket audit in this session |

### 3.7 UAT-07 — SR26120015

| Ticket | Event | Actor | Old | New | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| SR26120015 | Created | Kaushik Kumar Majhi | *(blank)* | Pending Approval | `SR26120015; IT Head row skipped…` | `UAT-07-step3-SR26120015-approval-audit.png` (shows full prefix chain) | UI | **PASS** |
| SR26120015 | Approval | Subrat Kumar Patra | Pending | Approved | *(blank detail)* | same; `UAT-07-step3-approve-SR26120015.md` | UI+Case | **PASS** |
| SR26120015 | StatusChange | Subrat Kumar Patra | Pending Approval | New | *(blank)* | same | UI | **PASS** |
| SR26120015 | Reassignment (claim) | Dinabandhu Adhikary | Unassigned | AHO523 | Accepted | `UAT-07-step4-SR26120015-ownership-audit.png` | UI | **PASS** (prev/new assignee recorded) |
| SR26120015 | StatusChange | (per step packs / later audits) | New | In Progress | | `UAT-07-step5-SR26120015-InProgress-audit.png` | UI | **PASS** (screenshot retained) |
| SR26120015 | StatusChange | | In Progress | Resolved | resolution text in Detail when present | `UAT-07-step6-SR26120015-Resolved-audit.png` | UI | **PASS** |
| SR26120015 | StatusChange | | Resolved | Closed | | `UAT-07-step7-SR26120015-Closed-audit.png` | UI | **PASS** |

No dedicated `UAT-14-SR26120015-audit.png` — coverage is **case-pack UI**, still valid evidence.

### 3.8 UAT-08 / UAT-09 — SR26120016

| Ticket | Event | Actor | Old | New | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| SR26120016 | Created | Kaushik Kumar Majhi | *(blank)* | Pending Approval | `SR26120016; IT Head row skipped…` | `UAT-08-09-SR26120016-create-audit.png`; `UAT-09-SR26120016-post-empty-reject-audit.png` | UI | **PASS** |
| SR26120016 | *(empty Reject attempt)* | AHO540 via Switch User | — | — | **No Rejection / StatusChange row**; status remained Pending Approval | `UAT-09-empty-rejection.md`; `UAT-09-SR26120016-empty-reject-validation.png`; `UAT-09-SR26120016-post-empty-reject-audit.png` | UI+Case | **PASS** — empty rejection creates **no** rejection mutation |
| SR26120016 | Rejection | Subrat Kumar Patra | Pending Approval | Rejected | `UAT validation — request rejected for workflow testing.` | `UAT-08-SR26120016-rejected-audit.png`; Approval History shows same reason | UI | **PASS** — rejection reason recorded |

### 3.9 UAT-10 — SR26120017

| Ticket | Event | Actor | Old | New | Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| SR26120017 | Created | Kaushik Kumar Majhi | *(blank)* | Pending Approval | `SR26120017; IT Head row skipped…` | `UAT-10-SR26120017-create-audit.png` | UI | **PASS** |
| SR26120017 | Approval | Subrat Kumar Patra | Pending | Approved | | `UAT-10-SR26120017-approve-audit.png` / ownership audit chain | UI | **PASS** |
| SR26120017 | StatusChange | Subrat Kumar Patra | Pending Approval | New | | same chain | UI | **PASS** |
| SR26120017 | Reassignment (claim) | Dinabandhu Adhikary | Unassigned | AHO523 | Accepted | `UAT-10-SR26120017-ownership-audit.png` | UI | **PASS** |
| SR26120017 | StatusChange | Dinabandhu Adhikary (per In Progress audit) | New | In Progress | | `UAT-10-SR26120017-InProgress-audit.png` | UI | **PASS** |

Resolve/Close **not in scope** for UAT-10 — not MISSING for this case.

### 3.10 UAT-11 — IR26120021

| Ticket | Event | Actor | Old | New | Reason / Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| IR26120021 | Created | Kaushik Kumar Majhi | *(blank)* | New | `IR26120021` | `UAT-11-IR26120021-create-audit.png` | UI | **PASS** |
| IR26120021 | Reassignment | Dinabandhu Adhikary | **AHO523** | **S522** | `APPSUAT-UAT-11 same-company reassign AHO523 to S522 controlled UAT` | `UAT-11-IR26120021-reassign-audit.png`; `UAT-11-step2-switch-reassign-S522.md` | UI+Case | **PASS** — previous and new assignee codes recorded; reason mandatory path evidenced |

### 3.11 UAT-12 — (no formal Appsuat ticket)

| Assessment |
|---|
| **n/a** — **NOT TESTED — D5 Option C**; no live cross-company denial audit row |

### 3.12 UAT-13 — IR26120022

| Ticket | Event | Actor | Old | New | Detail | Evidence | Class | Assessment |
|---|---|---|---|---|---|---|---|---|
| IR26120022 | Created | Kaushik Kumar Majhi | *(blank)* | New | `IR26120022` | `UAT-13-IR26120022-create-audit.png`; Closed-audit chain | UI | **PASS** |
| IR26120022 | StatusChange | Dinabandhu Adhikary | New | In Progress | *(blank)* | `UAT-13-IR26120022-Closed-audit.png` (full chain); In Progress header `UAT-13-IR26120022-InProgress.png` | UI | **PASS** (no separate `*-InProgress-audit.png` filename) |
| IR26120022 | StatusChange | Dinabandhu Adhikary | In Progress | Resolved | Resolution text in Detail | `UAT-13-IR26120022-Resolved-audit.png`; Closed-audit | UI | **PASS** |
| IR26120022 | StatusChange | Kaushik Kumar Majhi | Resolved | Closed | *(blank)* | `UAT-13-IR26120022-Closed-audit.png` | UI | **PASS** |

**Reopen:** not present on IR26120022 (Closed). Formal suite has no reopen case — see §5.

---

## 4. Specific verification answers

| Check | Result | Basis |
|---|---|---|
| Rejection reason recorded | **Yes** | SR26120016 Rejection Detail + Approval History (`UAT-08-SR26120016-rejected-audit.png`) |
| Empty rejection → no mutation | **Yes** | UAT-09 case pack + post-empty audit shows Created-only; status Pending Approval |
| Reassignment previous/new assignee | **Yes** | Claim: Unassigned→AHO523; peer: AHO523→S522 |
| Reopen / status semantics | Status transitions for Resolve/Close **PASS** on UAT-07/13; **Reopen not evidenced** in formal Appsuat pack | UI packs; Src describes reopen only |
| Actor attribution sufficient to identify employee | **PARTIAL** | Name always shown; EmpCode not on Actor column; codes available via From/To (reassign) or Switch User / case markdown |
| SR26120014 From/To | From blank; To **Pending Approval**; Detail documents IT Head skip | Screenshot — do not invent assignee From/To |
| Switch User vs SoD | Audit `ActorCode` = impersonated `WORKMAN` (Src). Banner records original user; original not on TicketAuditLog. SoD for ticket mutations is against the **acting** identity | Src + UAT-09/11 banners |

---

## 5. Existing evidence inventory

### Dedicated UAT-14 screenshots

- `UAT-14-IR26120018-audit.png`
- `UAT-14-IR26120019-audit.png`
- `UAT-14-IR26120020-audit.png`
- `UAT-14-SR26120014-audit.png`

### Case-pack audit screenshots (selected)

- UAT-07: `UAT-07-step3-…-approval-audit.png` … `UAT-07-step7-…-Closed-audit.png`
- UAT-08/09: `UAT-08-09-SR26120016-create-audit.png`, `UAT-09-…-post-empty-reject-audit.png`, `UAT-08-…-rejected-audit.png`
- UAT-10: create / approve / ownership / InProgress audit PNGs
- UAT-11: create + reassign audit PNGs
- UAT-13: create / Resolved / Closed audit PNGs

### Case-pack markdown

Session `UAT-0x-*.md` files under the Appsuat session pack; checklist dispositions in `TESTER-CHECKLIST-IR-SR.md`.

### Not used as Appsuat UAT-14 proof

- Localhost / OD-04 / OD-05 `AUDIT-DB-VERIFICATION.md` packs (different host/time; may be quoted separately, not as Appsuat UAT-14 PASS).
- Supplementary `4-12-26UATITSM.docx` (outside Git; not merged).

---

## 6. Missing evidence

| Gap | Impact |
|---|---|
| No dedicated `UAT-14-*.png` for SR26120015–17, IR26120021–22 | Inventory incompleteness (case-pack PNGs still exist) |
| Audit Actor EmpCode not on UI | Attribution **PARTIAL** without cross-ref to banner/case pack |
| No Appsuat reopen audit | Cannot PASS reopen semantics under UAT-14 from this pack |
| No DB audit extract for session tickets | No independent SQL corroboration |
| UAT-04/06/12 | No tickets — by decision, not an evidence omission of executed work |
| FreeBuff sign-off artifacts for UAT-08/09 | Checklist already notes absence; does not erase UI PASS rows |

---

## 7. Exact additional evidence required (to close PARTIAL → PASS)

Owner may waive some items; listed as **required for a strict PASS**:

1. Either accept case-pack audits as equivalent to dedicated UAT-14 captures **or** capture one consolidated audit screenshot per remaining ticket (SR26120015–17, IR26120021–22) under a `UAT-14-*` name.
2. Decision on Actor EmpCode: accept name-only UI **or** show EmpCode on audit grid / export.
3. If reopen is in UAT-14 scope: one Appsuat Resolved→In Progress audit screenshot (eligible retain + optional ineligible fallback) — **not present today**.
4. Optional: read-only SQL extract of `itsm.TicketAuditLog` for the nine session ticket IDs (authorized separately) — not done here.

---

## 8. Formal disposition

| Item | Value |
|---|---|
| UAT-14 | **PARTIAL** |
| Rationale | Strong UI/case coverage for executed Created/Approval/Rejection/Reassignment/StatusChange events; dedicated UAT-14 set incomplete; Actor EmpCode UI gap; reopen unevidenced; no DB class evidence |
| Owner acceptance | Still required to accept PARTIAL or commission §7 items |

---

## 9. Preservation / non-modification

- No source, SQL, Appsuat, IIS, deploy, stage, commit, push, reset, clean, or stash.
- Pre-existing dirty/untracked working tree preserved.
- This file is additive under `evidence-phase-e-remediation-20261205/`.
