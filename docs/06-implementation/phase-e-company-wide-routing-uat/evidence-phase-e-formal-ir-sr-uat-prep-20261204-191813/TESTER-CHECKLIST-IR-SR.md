# Formal Phase E IR/SR UAT — Tester Execution Checklist

| Field | Value |
|---|---|
| Environment | `https://appsuat.anmolindustries.com` |
| Tenant | CompanyId **1094** |
| CR | **Excluded — do not create or process CR** |
| Prep baseline | `FORMAL-IR-SR-UAT-PREPARATION-REPORT.md` + `uat-db-baseline-snapshot.md` |
| Owner blocker closure | `../evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md` (**D2** / **D3** / **D5** adopted) |
| Live session evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/` |
| Pre-UAT orphan count | **32** (must remain 32 unless owner authorizes otherwise) |
| Deployed DLL (owner-verified) | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |

**Additive notice (2026-12-05).** Owner decisions D2/D3/D5 close the Fail Create, agent-over-group retest, and cross-company live-UI blockers as documented below. Historical prep text is preserved. Do **not** clear Group 3 company default. Do **not** invent other-company users. Do **not** mark live Appsuat PASS without observed execution.

**Additive notice (2026-12-05 Stage 1 reconciliation).** Actual / result fields below were populated from the Appsuat session pack and conversation-reported UAT-16 count. Owner acceptance of UAT-14 PARTIAL, UAT-15 PARTIAL, and UAT-16 privileged-identity exception remains **pending**. Independent FreeBuff review artifacts for live UAT-08/09 are **not** retained in the repository. Supplementary tester report `4-12-26UATITSM.docx` is **not** merged into UAT-01–16.

## Accounts (identifiers only — passwords via approved handoff)

| Role | Suggested EmpCode | Notes |
|---|---|---|
| ITSM Admin / Switch User | AHO445 | Smoke-proven |
| IT HOD / Manager (Option B) / TL of Group 3 | AHO540 | Approval ItHead; Group 3 TL |
| Cyber / Group 1 TL | AHO523 | Network parent agent; Group 1 TL |
| Storage item agent | AHS1767 | Map Id 10 |
| Infra (same-company reassign target) | S522 or AHO085 | Same company only |
| Requester (Option B SR) | AHO445 / AHO523 / B0704 | RM collapses to AHO540 |
| Requester (full 2-level SR) | AHO526 | Needs AHO420 Manager — optional |

Mark each case PASS / FAIL / BLOCKED / NOT TESTED / PARTIAL. Do not invent expected results beyond this sheet without owner update.

## Owner decision status (reconciled)

| ID | Status |
|---|---|
| D1 | **OPEN** |
| D2 | **ADOPTED** |
| D3 | **ADOPTED** |
| D4 | **OPEN** |
| D5 Option C | **ADOPTED** |
| D6 | **OPEN** |

UAT-14 acceptance, UAT-15 PARTIAL acceptance, and UAT-16 privileged identity exception acceptance remain **pending**.

---

## UAT-01 — IR creation and item-level agent routing

| Field | Content |
|---|---|
| Steps | As requester (e.g. AHO445), Create **IR** → Storage / NAS / **New Shared Storage**. Do not use CR. |
| Expected result | Ticket created; `AssigneeCode` = **AHS1767**; `SupportGroupId` null; `CompanyId` = 1094; status New (or app-equivalent). |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-01-item-level-agent-routing.md`; `screenshots/UAT-01-create-form-ready.png`; `screenshots/UAT-01-ticket-detail-IR26120018.png`; `screenshots/UAT-01-ticket-detail-IR26120018-confirm.png`; `screenshots/UAT-01-AHS1767-identity-search.png` |
| Actual / result | **PASS** — **IR26120018**; assignee Ajay Kumar / AHS1767; New; tenant Anmol Industries Ltd |
| Defect / observation | EmpCode correlated via Switch User search (no impersonation) |

## UAT-02 — Parent-category agent routing

| Field | Content |
|---|---|
| Steps | Create **IR** under **Network** (use leaf under Network that has **no** more-specific active agent map winning over parent — e.g. Wi-Fi item without item agent). Prefer category path where parent map Id 6 (AHO523) applies. |
| Expected result | Assignee **AHO523** (parent Network agent); CompanyId 1094. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-02-parent-category-agent-routing.md`; `screenshots/UAT-02-ticket-detail-IR26120019.png`; `screenshots/UAT-02-AHO523-identity-search.png` |
| Actual / result | **PASS** — **IR26120019**; assignee Dinabandhu Adhikary / AHO523; New |
| Defect / observation | |

## UAT-03 — Group routing (Server → Group 1)

| Field | Content |
|---|---|
| Steps | Create **SR** (or IR if Server SR rules require approval — prefer **SR** Server / Windows / Server Provisioning per prior packs). |
| Expected result | `SupportGroupId` = **1**; Assignee null at create (SR may be Pending Approval first). Not auto-assigned to individual unless approval/claim path sets it. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-03-group-routing-server-group1.md`; `UAT-03-evidence-closure-group1-unassigned.md`; `screenshots/UAT-03-ticket-detail-SR26120014.png`; `screenshots/UAT-03-closure-unassigned-queue-SR26120014-as-AHO523.png`; `screenshots/UAT-03-closure-AHO523-identity-verified.png` |
| Actual / result | **PASS — UI evidence qualification** — **SR26120014**; Pending Approval; Unassigned; Group 1 Unassigned queue visible as AHO523 |
| Defect / observation | SupportGroupId numeric value **not** rendered on Ticket Detail; PASS rests on taxonomy + unassigned + Group 1 queue corroboration |

## UAT-04 — Agent-over-group precedence

| Field | Content |
|---|---|
| Steps | **Owner D3 (2026-12-05):** live Appsuat dual-map retest **not required**. Do **not** create temporary dual maps. Cite accepted prior evidence only. |
| Expected result | N/A for live retest. Accepted: agent wins over group (Option A IR26120014) + Option B unit/rules suite. |
| Evidence | `../evidence-phase-e-od05-option-a-execution-20261204-175630/od05_execution_report.md` (IR26120014); `../evidence-phase-e-post-commit-build-20261204-182137/support-group-summary.txt` (88 PASS); `tests/ITSM.SupportGroupTests/Program.cs` `ParentCategoryAgentBeatsAllGroupMappings`; decision `../evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md` |
| Actual / result | **NOT TESTED — D3 adopted** — owner accepted OD-05 Option A execution + Option B unit-test evidence (localhost / repo; not Appsuat live dual-map) |
| Defect / observation | Gap: Option A host was localhost; unit suite not re-run in blocker-closure pack |

## UAT-05 — IT-HOD Group company-default fallback

| Field | Content |
|---|---|
| Steps | Create **IR** on a leaf with **no** active agent map and **no** active group map (e.g. Software / Other Applications / Password Reset **after** confirming OD-05 maps Id 11 & group map Id 2 remain inactive). **Owner D2:** this is the active proof for unmapped leaves (UAT-06 superseded). |
| Expected result | Ticket created; `SupportGroupId` = **3** (IT-HOD Group); assignee empty; status New (group queue). **Not** Fail Create while default is active. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-05-company-default-fallback-group3.md`; `UAT-05-evidence-closure-group3-unassigned.md`; `screenshots/UAT-05-ticket-detail-IR26120020.png`; `screenshots/UAT-05-closure-unassigned-queue-IR26120020.png`; `screenshots/UAT-05-closure-take-ownership-visible-IR26120020.png` |
| Actual / result | **PASS — UI evidence qualification** — **IR26120020**; New; Unassigned; create succeeded (not Fail Create); Unassigned queue + Take ownership as Group 3 member |
| Defect / observation | SupportGroupId **3** not rendered on Ticket Detail; PASS rests on unmapped leaf + unassigned + Group 3 queue corroboration |

## UAT-06 — Fail Create (invalid / unmapped with no destination)

| Field | Content |
|---|---|
| Steps | **Owner D2 Option B (2026-12-05):** this case is **superseded by UAT-05**. Retain Group 3 as active company default. Do **not** clear `IsCompanyDefault`. Do **not** execute temporary default-off Fail Create. |
| Expected result | N/A — unmapped-leaf behaviour under active default is covered by **UAT-05** (SupportGroupId **3**, not Fail Create). |
| Evidence | Decision: `../evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md`; config: Group 3 `IsCompanyDefault=true`; prior fallback: `../evidence-phase-e-od05-option-a-execution-20261204-175630/company_default_fallback_verification.md` |
| Actual / result | **NOT TESTED — D2 adopted; superseded** by UAT-05; Group 3 company default retained |
| Defect / observation | True Fail Create remains out of scope while company default is active |

## UAT-07 — SR approval and fulfilment (Option B recommended)

| Field | Content |
|---|---|
| Steps | Requester with RM = AHO540 creates **SR** Server path. AHO540 Approves. AHO523 claims/processes. Resolve. Requester Closes. **Do not reuse** Rejected SR26120009. |
| Expected result | Pending Approval → New (post-approve) → In Progress → Resolved → Closed; SupportGroupId 1 retained through approve; audits Approval + StatusChange (+ claim/reassign as applicable). |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-07-sr-approval-fulfilment.md`; step files `UAT-07-step2-*.md` through `UAT-07-step7-*.md`; screenshots `UAT-07-step1-ticket-detail-SR26120015.png` … `UAT-07-step7-SR26120015-Closed-audit.png` |
| Actual / result | **PASS** — **SR26120015**; full chain Pending Approval → New → In Progress → Resolved → Closed |
| Defect / observation | SupportGroupId label UI-hidden (same as UAT-03) |

## UAT-08 — SR rejection with mandatory reason

| Field | Content |
|---|---|
| Steps | Create new **SR** (fresh). As approver (AHO540 or Manager), Reject **with** reason text. |
| Expected result | Status **Rejected**; reason stored; terminal; audit Rejection. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-08-rejection-with-reason.md`; `UAT-08-09-shared-sr-create.md`; screenshots `UAT-08-SR26120016-rejected-detail.png`; `UAT-08-SR26120016-rejected-audit.png`; `UAT-08-SR26120016-rejected-status.png`; `UAT-08-SR26120016-reason-filled-pre-reject.png` |
| Actual / result | **PASS — execution; independent review artifact absent** — **SR26120016** Rejected with reason |
| Defect / observation | No retained FreeBuff review artifact in repository for UAT-08 |

## UAT-09 — Rejection without reason blocked

| Field | Content |
|---|---|
| Steps | On a Pending Approval SR, attempt Reject with empty reason. |
| Expected result | UI/server blocks submit; ticket remains Pending Approval; no Rejection audit. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-09-empty-rejection.md`; screenshots `UAT-09-SR26120016-empty-reject-validation.png`; `UAT-09-SR26120016-post-empty-reject-audit.png`; `UAT-09-AHO540-identity-verified.png` |
| Actual / result | **PASS — execution; independent review artifact absent** — empty reject blocked; SR26120016 remained Pending Approval |
| Defect / observation | No retained FreeBuff review artifact in repository for UAT-09 |

## UAT-10 — Agent claim and processing

| Field | Content |
|---|---|
| Steps | On group-queued ticket (SupportGroupId 1, unassigned New), as **AHO523** (Group 1 member/TL), claim or assign self; move In Progress; add process note only if required by UI (avoid optional chatter). |
| Expected result | Assignee becomes AHO523; status In Progress; non-members cannot claim (if tested with Switch User — optional). |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-10-agent-claim-processing.md`; `UAT-10-step1-sr-create.md`; `UAT-10-step2-3-approve-AHO540.md`; `UAT-10-step4-take-ownership-AHO523.md`; `UAT-10-step5-in-progress.md`; screenshots `UAT-10-SR26120017-owned-by-AHO523.png`; `UAT-10-SR26120017-InProgress.png`; `UAT-10-SR26120017-InProgress-audit.png` |
| Actual / result | **PASS — stopped at In Progress** — **SR26120017**; claim AHO523 then In Progress (Resolve/Close not in this case) |
| Defect / observation | |

## UAT-11 — Same-company cross-branch reassignment with reason

| Field | Content |
|---|---|
| Steps | As authorized agent/admin, Reassign an IR to another **same CompanyId 1094** employee (e.g. AHO523 → S522) **with** mandatory reason. Prefer different BranchId if available. |
| Expected result | Assignee updates; reason required/enforced; Reassignment audit; CompanyId unchanged. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-11-step1-ir-create.md`; `UAT-11-step2-switch-reassign-S522.md`; screenshots `UAT-11-IR26120021-create-detail.png`; `UAT-11-IR26120021-reassigned-S522.png`; `UAT-11-IR26120021-reassign-audit.png`; `UAT-11-AHO523-identity-verified.png` |
| Actual / result | **PASS — reassignment completed; ticket remains New** — **IR26120021**; AHO523 → S522 (Tinku Kumar Roy) with reason; status New |
| Defect / observation | Prefer-different-BranchId not proven in evidence; prior localhost IR26120013 cited historically only |

## UAT-12 — Cross-company assignment denial

| Field | Content |
|---|---|
| Steps | **Owner D5 Option C (2026-12-05):** accept code/unit-test evidence. Live UI test **NOT TESTED**. Do **not** invent other-company users or multi-tenant DbConn changes. |
| Expected result | Live UI waived. Accepted: `TicketUpdateService.ReassignTicket` same-`CompanyId` gate + `CrossCompanyAndCrossGroupReassignDenied` (and assignment twin). |
| Evidence | `../evidence-phase-e-uat-blocker-closure-20261205-042724/FREEBUFF-CROSS-COMPANY-ENFORCEMENT-REVIEW.md`; `AnmolDristi/ITSM/BLL/TicketUpdateService.cs`; `tests/ITSM.SupportGroupTests/Program.cs`; quoted run `../evidence-phase-e-post-commit-build-20261204-182137/support-group-summary.txt`; decision `OWNER-DECISION-RECORD-D2-D3-D5.md` |
| Actual / result | **NOT TESTED — D5 Option C adopted** — live UI denial not executed; FreeBuff review **pack** provided (independent sign-off not recorded as complete in repo) |
| Defect / observation | No Active `CompanyId ≠ 1094` fixture on AnmolDristiDev |

## UAT-13 — IR resolution and closure

| Field | Content |
|---|---|
| Steps | On an IR assigned to the processing agent: Resolve with resolution text → requester (or entitled closer) Close. |
| Expected result | Resolved then Closed; resolution text retained; audits StatusChange; SLA clocks stop as designed. |
| Evidence | `../evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-13-fulfilment.md`; `UAT-13-step1-ir-create.md`; `UAT-13-step2-switch-user-AHO523.md`; `UAT-13-step3-open-verify-IR26120022.md`; screenshots `UAT-13-IR26120022-InProgress.png`; `UAT-13-IR26120022-Resolved.png`; `UAT-13-IR26120022-Closed.png`; `UAT-13-IR26120022-Closed-audit.png` |
| Actual / result | **PASS** — **IR26120022**; New → In Progress → Resolved → Closed; resolution text retained; SLA clocks stopped |
| Defect / observation | |

## UAT-14 — Audit completeness

| Field | Content |
|---|---|
| Steps | For each newly created IR/SR in this UAT, open Audit / history UI (and optional read-only DB). |
| Expected result | Created + subsequent Approval/Rejection/Reassignment/StatusChange rows present; ActorCode matches session; no missing critical transitions. |
| Evidence | Dedicated captures: `screenshots/UAT-14-IR26120018-audit.png`; `UAT-14-IR26120019-audit.png`; `UAT-14-IR26120020-audit.png`; `UAT-14-SR26120014-audit.png`. Additional per-case audits exist under UAT-07/08/09/10/11/13 screenshot sets. No dedicated UAT-14 write-up markdown. |
| Actual / result | **PARTIAL — owner acceptance pending** — dedicated UAT-14 screenshot set covers IR26120018–20 and SR26120014 only; not a complete per-ticket UAT-14 inventory for all session tickets |
| Defect / observation | Missing dedicated UAT-14 audit captures for SR26120015–17 and IR26120021–22 (audits exist under case packs, not the UAT-14 set) |

## UAT-15 — CompanyId 1094 tenant isolation

| Field | Content |
|---|---|
| Steps | Confirm all new UAT tickets show CompanyId 1094 / tenant Anmol Industries Ltd; queue does not show other-tenant data (DB currently has only 1094). |
| Expected result | New tickets CompanyId = 1094; no cross-tenant leakage in UI. |
| Evidence | `screenshots/UAT-15-ticket-queue-AllOpen.png`; `screenshots/UAT-15-ticket-queue-PendingApprovals.png`; tenant banners on ticket-detail captures in session pack. No dedicated UAT-15 write-up markdown. |
| Actual / result | **PARTIAL — owner acceptance pending** — UI tenant banners + queue screenshots; no conclusive other-tenant negative live proof |
| Defect / observation | DB baseline recorded only CompanyId 1094 tickets historically; live other-tenant fixture not available |

## UAT-16 — Historical data and orphan-unassigned preservation

| Field | Content |
|---|---|
| Steps | Before and after UAT session: record orphan-unassigned count; spot-check SupportGroupId=1 historical tickets still present; do **not** bulk-edit orphans. |
| Expected result | Orphan count remains **32**; historical Group 1 tickets unchanged; only **new** tickets from this UAT appear. |
| Evidence | Baseline: `uat-db-baseline-snapshot.md` (orphan count **32**). After-count: **Execution result reported in conversation; no repository evidence artifact located.** Predicate used (conversation): `itsm.Tickets` where `(AssigneeCode IS NULL OR LTRIM(RTRIM(AssigneeCode)) = '') AND SupportGroupId IS NULL AND CompanyId = 1094`. |
| Actual / result | **PASS — count 32; privileged identity qualification** — Baseline **32**; After-count **32**; Difference **0**; CompanyId **1094**; Database **AnmolDristiDev**; Server **MUMANMOAPP01\SQLEXPRESS**; SQL identity **sa / dbo**; Operational connection label **ANMOLDRISTI_UAT_SQL_USER**; Count operation **SELECT only**; no database records or schema changed |
| Defect / observation | **Security exception:** privileged SQL identity; **not** least-privilege read-only. Formal owner acceptance of this exception remains **pending**. Do not describe the session as a read-only SQL identity. Historical SupportGroupId=1 spot-check was not re-executed in the after-count step |

---

## Session log (tester)

| Date/time | Tester | Accounts used | Notes |
|---|---|---|---|
| 2026-12-05 ~04:41–10:32 IST | Controlled Appsuat session (AHO445 / Switch User AHO540, AHO523) | AHO445, AHO540, AHO523, S522 (reassign target) | Session pack `evidence-phase-e-appsuat-uat-session-20261205-043851`; UAT-16 after-count conversation-only |
| | | | Supplementary `4-12-26UATITSM.docx` **not** folded into UAT-01–16 |

## End-of-UAT confirmation

- [x] No CR tickets created (session evidence)  
- [x] Orphan count recorded before (**32**) / after (**32**, conversation)  
- [x] Group 3 company default left intact (D2)  
- [x] No temporary OD-05 dual maps created (D3)  
- [x] UAT-04 / UAT-06 / UAT-12 left **NOT TESTED** with decision citations (not marked PASS)  
- [x] Evidence pack path: `../evidence-phase-e-appsuat-uat-session-20261205-043851/`  
- [ ] Overall IR/SR UAT verdict: **not recorded** — Phase E remains OPEN pending UAT-14/15/16 owner acceptance, FreeBuff artifacts, and Stage 2+ evidence work  
