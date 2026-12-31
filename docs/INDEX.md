# Documentation index — Anmol Digitization

**Purpose.** A map of the governance documents in `docs/` (and the release
artifacts that live under `Database/` and `AnmolDristi/`), with a status column
and explicit pointers to the places where documents disagree.

**What this file is not.** It invents no authority, grants no approval, and
resolves no conflict. Where two sources disagree, both are named and the decision
is marked **pending**. Nothing here should be read as a decision by the release
owner, a Business Process Owner, Finance, Audit, IT/DB, CAB, or Ops/DBA.

Companion file: [`AGENTS.md`](../AGENTS.md) — how to work in this repository.

**Status vocabulary**

| Status | Meaning |
| --- | --- |
| `authoritative-spec (unsigned)` | The document that defines the agreed workflow, but its own approval block is not signed |
| `certified-evidence` | Evidence recorded against a release tag |
| `execution-record` | A log of what an operator ran; a quoted record, not an independent verification |
| `as-is-capture` | A point-in-time capture of deployed behaviour at a stated date |
| `superseded` | Kept for history; no longer describes the current intent |
| `unapproved-candidate` | Present in the repository but not authorized |
| `open-conflict` | Contradicted elsewhere; decision pending — see §8 |
| `blocked` | Cannot proceed; a gate is closed |
| `not-in-git` | Referenced by a document but never committed, or absent from `HEAD` |

---

## 1. Authoritative specifications

| Path | Status | Note |
| --- | --- | --- |
| `docs/FunctionalSpecification_MonthlySalesClaims_Phase1_v1.0.md` | `authoritative-spec (unsigned)` · `open-conflict` | FS-MSC-P1, "Issued for approval". §1.3 approval table (L29–37) has five rows with blank name/signature/date. Rules H-1/H-2/H-3 at L373/375/377; transitions T-09/T-10/T-11 at L413–415; forbidden set F-02…F-11 at L436–445; G-05 (Critical) at L1301. See §8. |
| `docs/TechnicalDesignSpecification_MonthlySalesClaims_Phase1_v1.0.md` | `authoritative-spec (unsigned)` · `open-conflict` | TDS-MSC-P1, "Issued for technical review". `usp_MarkRequestReadyForPayment` contract §4.7 (L766–790); transition matrix §6.5 (L1134–1136, `Pending → Completed` marked **Forbidden — [G-05]**); §6.6 (L1192–1204) on `ReadyForPayment`/`Completed`. |
| `docs/Production_Hardening_Review_MonthlySalesClaims.md` | reference | Hardening review referenced by the FS as R1. |
| `docs/PolicyException_Integrity_Review.md`, `docs/PolicyException_Operational_Experience.md` | reference | Policy-exception module reviews. |
| `docs/05-data-architecture/phase-1-schema.md`, `docs/05-data-architecture/compliance-and-security.md` | reference | Data architecture and controls. |
| `docs/06-implementation/technical-guidelines.md` | reference ("Accepted") | **Scoped to ITSM (`~/ITSM/`)**, not to Sales TA/DA. Not a TA/DA rule source. |
| `docs/04-adrs/0001-itsm-architecture-strategy.md`, `0002-identity-bridge-sso.md`, `0003-itsm-data-store-strategy.md` | reference | ADRs. |

## 2. Release and certification records (Sales TA/DA)

| Path | Status | Note |
| --- | --- | --- |
| `docs/releases/TA_DA_GoLive_2026/TA_DA_GoLive_Certification.md` | `certified-evidence` | RC-001–RC-013 against tag `tada-v1.0-go-live-2026` (`94bc2089`). |
| `docs/releases/TA_DA_GoLive_2026/TA_DA_Smoke_Test_Execution.md` | `certified-evidence` | Smoke and Forward-UX run, 2026-09-15 (UAT). |
| `docs/releases/TA_DA_GoLive_2026/TA_DA_PostGoLive_Consolidated_Certification.md` | `certified-evidence` · `open-conflict` | Absorbs RC-001–RC-015G for tag `tada-v1.1-postgolive-fsot-2026` (`3779d185`); §8 adds RC-023/RC-024. Predates the 2026-09-28 checkpoint change and the 2026-10-13 L2-R19 candidate. See §8. |
| `docs/releases/TA_DA_GoLive_2026/TA_DA_Deployment_Checklist.md` | `execution-record` | The most current record. Contains the L2-R19 UAT execution gate (from L386), the 2026-10-14 Production promotion records (from L800), catalog/backup reads (L837–869), and the Sign-off table (L186–208, owner/time/result cells blank). |
| `docs/release/security-admin-v2.3-switch-user/UAT_RESULTS.md` | `certified-evidence` | Switch User feature UAT. |

## 3. Post-go-live review and evidence packs

| Path | Status | Note |
| --- | --- | --- |
| `docs/reviews/Post_GoLive/Post_GoLive_Baseline.md` | `execution-record` · `open-conflict` | Declares itself the frozen reference point and the Sprint 3 starting line. Its certified SQL registry spans UAT `modify_date` **2026-07-28 through 2026-09-15** (`TA_DA_PostGoLive_Consolidated_Certification.md` §3.4). Predates RC-017–RC-024 and the 2026-09-28/10-13 changes. See §8. |
| `docs/reviews/Post_GoLive/Release_Traceability_RC014.md` | `execution-record` | Tag-vs-RC-014 gap. |
| `docs/reviews/Post_GoLive/Sprint3_FSOT_Design.md` | design | FSOT roll-up and `FinalApprovedAmount` ownership design. |
| `docs/reviews/Post_GoLive/Sprint3_Reporting_Reconciliation.md` | `execution-record` | Pre-FSOT money audit. |
| `docs/reviews/Post_GoLive/RC015E_Payroll_Proof.md` | `execution-record` | Pre-deploy payroll proof (FAIL at that time). |
| `docs/reviews/Post_GoLive/RC015F_FSOT_Deployment_Readiness.md` | `execution-record` | Deployment runbook for the FSOT objects. |
| `docs/reviews/Post_GoLive/RC015G_FSOT_UAT_Execution.md` | `certified-evidence` | FSOT deployment proof, 2026-09-15 (UAT). |
| `docs/reviews/Post_GoLive/RC017C_SoftDelete_Face_Refresh.md` | `execution-record` | RC-017C. Companion raw capture: `RC017C_UAT_Evidence_1136.txt`. |
| `docs/reviews/Post_GoLive/RC018/RC018_Execution_Closeout_20260927.md` | `execution-record` | The only RC-018 artifact left in this directory at `HEAD`. The rest of the RC-018 pack is **`not-in-git`** at `HEAD` — see §9. |
| `docs/reviews/Post_GoLive/SubmittedTravelBaseline_UAT_Execution.md` | `execution-record` · untracked | Kilometre-deduction UAT, verdict **HOLD**. States it does not amend `RC015G` or any RC-017 artifact. |
| `docs/reviews/Post_GoLive/Recovered_Conflict_Register_20261015.md` | `recovered-evidence` · `open-conflict` | Preserves the review's `F-01`–`F-18` conflict register verbatim from its recovered source, with the counts reconciled from its own `Status` column: `RESOLVED` 4 · `NOTICE ADDED` 4 · `DOCUMENTED` 1 · `BLOCKED` 8 · `NO ACTION` 1 = **18**. It also carries the recovered `D-1`–`D-9` decision register. No decision is made there. See §8 and §9. |

## 4. L2 Auditor As-Is pack

| Path | Status | Note |
| --- | --- | --- |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_AsIs_Flow.md` | `as-is-capture` | Flow capture, 2026-09-15. |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_CallGraph.md` | `as-is-capture` | Call graph. |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_SQL_Matrix.md` | `as-is-capture` | SQL dependency matrix. |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_Status_Transitions.md` | `as-is-capture` · `open-conflict` | Captured 2026-09-15, **before RC-014B**. See the conflict notice at the foot of the file and §8. |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_Finalization_Contract.md` | `as-is-capture` · `open-conflict` | Contains a historical FAIL verdict, a 2026-10-12 supersession note, and a 2026-10-13 "proposed candidate (not an approved contract)". Status recorded there: L2-R19 BLOCKED — OWNER APPROVAL REQUIRED. |
| `docs/reviews/L2_Auditor_AsIs/L2_Auditor_Risk_Register.md` | `open-conflict` | Open risks; **L2-R19** (stale approved totals / finalization) and **L2-R25** ("SQL provenance: repository ≠ deployed ≠ certified baseline") are the load-bearing entries. |
| `docs/reviews/L2_Auditor_AsIs/RC014A_UAT_Validation.md` | `execution-record` | RC-014A FAIL, superseded by RC-014B. |
| `docs/reviews/L2_Auditor_AsIs/RC014B_RC014D_UAT_Request97.md` | `certified-evidence` | Request 97 proof for RC-014B/RC-014D. |
| `docs/reviews/L2_Auditor_AsIs/RC014B_definition_shape_readonly_2026-10-10T230407.8740319.txt` | `execution-record` | RC-014B read-only definition-shape capture. |
| `docs/reviews/L2_Auditor_AsIs/RC014B_definition_shape_readonly_2026-10-10T232601.2660244.txt` | `execution-record` | RC-014B read-only definition-shape capture. |
| `docs/reviews/L2_Auditor_AsIs/RC014B_catalog_readonly_2026-10-11T083006.7022388.txt` | `execution-record` | RC-014B read-only catalog capture. |
| `docs/reviews/L2_Auditor_AsIs/RC014B_catalog_readonly_2026-10-11T083600.4916002.txt` | `execution-record` | RC-014B read-only catalog capture. |
| `docs/reviews/L2_Auditor_AsIs/RC014C_MarkReady_Contract.md` | `superseded` | Positional history INSERT (error 213), superseded by RC-014D. |
| `docs/reviews/L2_Auditor_AsIs/RC014D_Deployment_Validation.md` | `execution-record` | RC-014D named history INSERT. |
| `docs/reviews/L2_Auditor_AsIs/L2R19_preflight_readonly_2026-10-13T070445Z.txt` | `execution-record` | Read-only preflight output. |
| `docs/reviews/L2_Auditor_AsIs/L2R19_preimage_export_2026-10-13T071700Z/` | `execution-record` | Preimage export: four `.utf16le.bin` bodies, `HASH_VERIFICATION.txt` (all four `match=True`), `Assemble-L2R19Preimages.ps1`. Gates recorded there remain closed. |
| `docs/reviews/L2_Auditor_AsIs/screenshots/` | `execution-record` | Image evidence. |

## 5. RC-019 gate and templates

| Path | Status | Note |
| --- | --- | --- |
| `docs/reviews/RC019/RC019_Foundation_Gate.md` | `execution-record` · `open-conflict` | Gate record. Its constraints reference RC-018 packaging that is absent at `HEAD`. See the notice at the foot of the file and §9. |
| `docs/reviews/RC019/templates/README.md` and the three `RC019_*_Template.md` files | template | Prescribe destinations `docs/reviews/RC019/executions/` and `docs/reviews/RC019/evidence/`, both of which **do not exist yet by design** ("It starts empty"). Not broken links. |

## 6. Deployment packages, tests, and working-tree artifacts

| Path | Status | Note |
| --- | --- | --- |
| `Database/Deployments/L2R19_UAT/` (`README.md`, `A_`–`E_`) | `unapproved-candidate` · `blocked` | Apply/rollback gates shipped closed. See the notice in that `README.md`. |
| `Database/Deployments/MarkReadyAuditorRow/` (`Production_A_`–`Production_D_`, `B_`, `D_`, `R100_`, `R121_`) | `execution-record` · `open-conflict` | Eleven files. Two `*_preimage*.txt` captures (`..._AnmolDristi_preimage.txt`, `..._AnmolDristiDev_preimage.txt`) plus `usp_MarkRequestReadyForPayment_expected_stored.txt`, which is an **expected-body capture, not a preimage**. `Production_B_Apply.sql` ships with `@Execute = 0` (L39–42). See §8. The cross-reference label `D-3` formerly written at the end of this row matches no entry in that register and is recorded as **unresolved** in §9. |
| `Database/Deployments/RC014B/`, `ReturnClaimToEmployee_UAT/`, `AuditorKmFinancial/`, `KmModificationDefault/`, `SubmitSalesDailyActivities_TotalExpenseEntries/`, `HRMS_*` | `execution-record` | Per-RC apply/rollback scripts. |
| `Database/Tests/RC014B/`, `Database/Tests/MarkReadyAuditorRow/`, `Database/Tests/AuditorReturnToL1/` | test plan | Read-only verification plans. `MarkReadyAuditorRow/02_regression_plan_not_run.sql` is explicitly **not run**. |
| `Database/Scripts/001`–`014`, `020`, `020b`, `030`–`031c`, `Diagnostics/` | mixed | Numbering is not contiguous: `015`–`019` and `021`–`029` are absent at `HEAD` — see §9. |
| `Database/Scripts/032_Add_SubmittedClaimBaseline.sql`, `032b_Rollback_SubmittedClaimBaseline.sql` | untracked | Not executed as part of the deduction UAT filing. `032b` is explicitly **not** the rollback for that package. |
| `AnmolDristi/sql/changes/`, `AnmolDristi/sql/diagnostics/` | untracked | Local change/recovery scripts. `20261015_M2562_1493_ReadyForPayment_Return.sql` ships with `@CommitChanges = 0`. |

## 7. Other documentation sets in this repository

`docs/HRMS_Import_Module/` (30+ module documents), `docs/Sprint1-VMS_SelfLogin/`,
`docs/Sprint2-Task01-ProcessApprovalAction/`,
`docs/Sprint2-Task02-ForwardApprovalRequest/` are module- or sprint-scoped and
are not indexed row-by-row here. `AnmolDristi/Resources/**/CONTRIBUTING.md` files
are third-party vendor documents and are not project instructions.

**Additive ITSM notification-origin note (2026-12-08, RC-scoped).** Evidence for
the ITSM notification URL remediation (UAT + LIVE publish transforms only):
`docs/06-implementation/itsm-notification-url-remediation-20261208/REMEDIATION-AND-INDEPENDENT-REVIEW-EVIDENCE.md`
(developer note: `docs/06-implementation/technical-guidelines.md` §5.3). Status:
`execution-record`. RC origins: UAT `https://appsuat.anmolindustries.com`, LIVE
`https://apps.anmolindustries.com`. Development profile/transform is **out of
this RC**. That evidence record **does not authorize deployment**.

**Additive ITSM R9 auto-close Batch 2 note (2026-12-10).** Design and hosting
runbook (implementation workspace / integration branch; not a LIVE activation):
`docs/06-implementation/ITSM_R9_AUTO_CLOSE_BATCH2_DESIGN_20261210.md`,
`docs/06-implementation/ITSM_R9_AUTO_CLOSE_HOSTING_RUNBOOK_20261210.md`. Status:
`unapproved-candidate` until owner review. Conflict notice inside the design:
R9 plan proposes `AutoCloseDue`; shipped BLL uses `ResolvedOn + 72` with no
migration in Batch 2. LIVE Express has **no SQL Server Agent**; production host
documented as **Windows Task Scheduler**. ACTOR-1 / SCHED-1 / LATE-1 remain
pending in `docs/itsm-r8-r10-owner-decision-register.md`. These files **do not
authorize deployment or host activation**.

**Additive ITSM R10 owner-decision / implementation-delta note (2026-12-11).**
Register addenda and FreeBuff source-gap status:
`docs/itsm-r8-r10-owner-decision-register.md` (KEY-1…R10-7; D1 / QUEUE-1 /
CR-ELIG-1 / R10-SCOPE / TAX-DISP-1; final owner decisions **C1–C6**). Planning
delta: `docs/itsm-r10-consolidated-implementation-delta-20261211.md` (P0–P2
workstreams incl. C1–C6 / TAX-DISP-1; GAP-01…GAP-08). Related plan:
`docs/itsm-r10-configurable-approval-plan.md`. UAT evidence pack pointer:
`docs/06-implementation/evidence-r10-uat-localhost-20261211/`. Confirmed
decisions do **not** authorize implementation, provisioning, or deployment.

**Additive TAX-DISP-1 notice (2026-12-14).** The 2026-12-11 delta still says the taxonomy mapping was not designed and that C1–C6 / TAX-DISP-1 / IT Team schema were not implemented. Those sentences stay. Later, commit `8015a07` implements request-type availability on `itsm.MST_RequestTypeTaxonomyAvailability` after the user executed the 2026-12-14 create and unique-index scripts on AnmolDristiDev. Company IT team and C1–C6 are not part of that commit. This note does not authorize deployment.

**Additive Company IT and Service Request fallback notice (2026-12-14).** The sentences above that leave C1–C6, the IT Team schema, GAP-01, and GAP-07 unimplemented stay. The user later executed `Database/Deployments/ITSM_CompanyItTeamMember_20261214.sql` and `Database/Deployments/ITSM_CompanyItTeamMember_Seed_20261214.sql` on AnmolDristiDev. Commit `f990746` maps `itsm.MST_CompanyItTeamMember`, offers a hidden Change Request only to an active same-company member who is not the configured Global IT Head, and omits the Manager approval on a Service Request when manager approval is required and the reporting manager is not an active employee of the requester's company. After that commit, SR26120040 (requester AHO453, inactive manager AHO257) and SR26120041 (requester 302, manager 353 with no company) each stored one ItHead row for AHO540 and were then Cancelled. A blank reporting manager and an inactive IT Head were not exercised. This note does not authorize deployment and does not close C1–C6.

**Additive next-feature note (2026-12-14).** The user named the next ITSM feature: email notification for the complete lifecycle of a ticket, with static, dynamic, and recipients. Those three recipient terms are not defined in this repository, so this note assigns them no rules. Mail that already exists is a direct insert into `dbo.NotificationQueue` from `ItsmNotification` for ticket created, approval requested, take ownership, reassignment, approval, rejection, requester hold, resolved, closed, and reopened. Each of those notices names one employee. Auto-close notification remains the open question in `docs/itsm-r8-r10-owner-decision-register.md`. This note records the feature only. It does not authorize implementation or deployment.

**Additive IR mail-check note (2026-12-14).** The user named the acceptance check for that feature: one Incident Request. Recipient addresses are read from `dbo.MST_UserMaster`. For the test, requester-side mail goes to `dgtlautomation@anmolindustries.com` and executor-side mail goes to `apps.support@anmolindustries.com`. This note does not choose which lifecycle events belong to each side, and it does not authorize implementation or a live send.

**Additive ITSM mail-mode note (2026-12-14).** `ItsmNotificationMode` is the Test/Live switch. `Test` delivers requester-side notices to `ItsmNotificationTestRequesterEmail` and executor-side notices to `ItsmNotificationTestExecutorEmail`. `Live`, and a missing key, keep the `dbo.MST_UserMaster` address. A notice to the ticket requester is requester-side; a notice to an assignee or approver is executor-side. `Web.UAT.config` sets `Test` with those two mailboxes. `Web.LIVE.config` sets `Live` and removes the mailboxes. `Web.Release.config` removes all three keys. The local `AnmolDristi/Web.config` later received `ItsmNotificationMode` = Test, the two test mailboxes, and `ItsmPublicBaseUrl` = `http://localhost:53713` for the localhost check. That file remains local configuration and is not part of the commit. This note does not authorize a live send.

**Additive notification-matrix owner decisions (2026-12-16).** The user settled the setup circle for lifecycle email on/off switches: (1) both a company-global matrix and a request-type matrix (IR / SR / CR) exist, with request-type more specific than company; (2) Auto-close has a matrix row; (3) the page first used the existing `ITSM.ApprovalConfig.Manage` permission; (4) Mail Resend ignores the switch and may still queue a stored notice. The user later asked for a dedicated permission on the ITSM Admin role: `UI.ITSM_NotificationConfig.View` and `ITSM.NotificationConfig.Manage`, granted to RoleKey `ITSMAdmin` by `Database/Deployments/ITSM_NotificationConfig_Permission_20261216.sql`. This note records those decisions. It does not by itself certify a LIVE deployment.

**Additive L2 approval mail timing owner decisions (2026-12-30).** In chat the requester chose: (1) a company with no saved setting mails the later approver only after L1 (Reporting Manager) has approved; (2) one company-level toggle on `NotificationConfig.aspx` covers any ticket with both a Manager step and a later approver (SR IT Head and MD QA owner). Parallel mail is opt-in. Approval order is unchanged: L2 still cannot approve while Manager is Pending. IR and CR mail are unchanged. Script: `Database/Deployments/ITSM_TicketApprovalMailTiming_20261230.sql`; not run on any database when this note was written. Missing table or missing row is treated as sequential so ticket create does not fail. This note does not authorize running the script, a commit, or a deployment.

**Additive SLA branch-calendar owner decisions (2026-12-30).** In chat the requester asked to restructure SLA & TAT Master against branches enrolled and activated in `CompanyBranchConfig`, chose that new clocks use `Tickets.ServiceBranchId` when it is set and otherwise `Tickets.BranchId`, and asked to proceed with per-branch configuration. Working-tree implementation: nullable `itsm.MST_SlaCalendar.BranchId`; SlaConfig scoped to company default or an enrolled active branch; enrol creates a branch calendar copied from the company default; a branch applicability rule can carry that branch's TAT. Ticket list and dashboard filters stay on the home branch. Open clocks are not rebound when reassignment changes `ServiceBranchId`. Design O-2 in `docs/itsm_branch_routing_layer_design.md` still says SLA and ticket lists use the home branch; that sentence is kept. Script: `Database/Deployments/ITSM_SlaCalendarBranchId_20261230.sql`; not run on any database when this note was written. Missing column keeps the previous company-wide bind. This note does not authorize running the script, a commit, or a deployment.

**Additive ITSM multi resolution-attachment note (2026-12-17).** Owner request: while Resolved and until Closed, the assignee may upload multiple resolution files or a `.zip`. This supersedes product behaviour of confirmed `R8-1-RULE` (one-active + replace, 2026-11-30); that confirmation stays in `docs/itsm-r8-r10-owner-decision-register.md` with an additive notice. Application changes land with `AttachmentValidationService` (`.zip` allowed), `ResolutionAttachmentRules` / `TicketAttachmentService` (insert-only multi rows), and Ticket Detail multi-upload UI. Index drop script: `Database/Deployments/ITSM_AllowMultipleResolutionAttachments_20261217.sql`. This note does not authorize running that script on UAT or LIVE.

**Additive branch-routing design note (2026-12-21).** The user proposed a branch layer on top of company-wide ITSM routing: the ticket creator picks a service branch (default: home branch), branch-specific agent or group mappings win first, and a Routing Policy page sets step order and applicability per request type. Design only: `docs/itsm_branch_routing_layer_design.md`. It partly reverses Phase E owner decisions R-1/R-2, so adoption is registered as `C-11` below, where the requester's chat approval of the direction is also recorded. This note does not authorize implementation, schema change, or deployment.

**Additive ITSM SKU and tare weight request note (2026-12-28).** The requester asked, in chat, for QA forms to raise an ITSM request when a SKU or its packet tare weight is missing, and approved the build of application code and SQL script files. In a chat form the requester chose to confirm the following as ITSM business owner; no name, role, signature or document reference is on this record:
- A new request type `MD` (Master Data Request) has a fixed route: Reporting Manager, then the company's QA owner (new approval level `MasterOwner`). IR, SR and CR routes are unchanged.
- One approval is enough when the Reporting Manager is also the QA owner. An invalid Reporting Manager is skipped and the reason recorded. The QA owner's own request goes to their Reporting Manager alone and is refused when that manager is not valid.
- The QA owner may delegate approvals to another employee for a period. No other approval level can be delegated.
- On final approval ITSM changes `dbo.MST_Brand_SKU`, only through `dbo.usp_ApplyApprovedSkuRequest`.
- The direct tare weight edit on `qaqc_packet_weight.aspx` is replaced by this request.

Two earlier statements differ and are kept as written: `docs/itsm-r10-configurable-approval-plan.md` §12 lists "New approval levels, escalation, delegation, or return-for-information" as out of scope, and `docs/04-adrs/0003-itsm-data-store-strategy.md` L90 says legacy `dbo` tables "must not be inserted, updated, or deleted by ITSM code". This note records one exception to each, for `MD` tickets only. Scripts: `Database/Deployments/ITSM_SkuMasterRequest_Schema_20261228.sql` and `Database/Deployments/ITSM_SkuMasterRequest_Rollback_20261228.sql`; not run on any database when this note was written. Status: `unapproved-candidate`. Open: the ITSM support group for these tickets, and the QA owner employee codes. This note does not authorize running the scripts, a commit, or a deployment.

**Additive SKU request update (2026-12-28, 14:07 IST).** The entry above is kept as written. In chat the requester (1) decided that these tickets go to the company default group, and (2) authorized running `Database/Deployments/ITSM_SkuMasterRequest_Schema_20261228.sql` on `AnmolDristiDev`. The script ran there once at 14:07:46 with no error (file SHA-256 `4704D01A3F3E77D5E8A359EB7CDEEB366243A4B84EF46E540FCF4D82538625BE`). Read back afterwards: the three `itsm` tables, `dbo.usp_ApplyApprovedSkuRequest`, request type `MD` (Id 4), category "SKU Master Data" (Id 15) and one availability row (Id 23) exist; `dbo.GetBrandSKUs` now reads the current database; the row count and checksum of `dbo.MST_Brand_SKU` and the ticket, approval and tare log counts are the same as before the run. The new procedure has not been executed. The default group on `AnmolDristiDev` is "IT-HOD Group" (Id 3). Agent mapping Id 12 (Branch Id 6, "Non-SAP Apps") is evaluated before the default group, so the routing part of decision (1) needs a routing setting for that branch. LIVE was not touched. This update does not authorize a commit, a deployment, or a run on LIVE.

**Additive SKU request routing setting (2026-12-28, after 15:18 IST).** After being shown the Corporate East mapping described above, the requester answered "You proceed" in chat. One row was added to `itsm.MST_BranchRoutingApplicability` on `AnmolDristiDev`: company 1094, request type `MD`, Parent Category "Non-SAP Apps", branch routing Off. It is the setting the Routing Policy page saves; `CreatedByCode` is empty because it was added by SQL and not by an employee on the page. To undo it, choose "Same as All types" for that cell on the page. The deployment script does not contain this row, so LIVE needs its own routing check and setting. This note does not authorize a commit, a deployment, or a run on LIVE.

**Additive QA owner and delegate note (2026-12-28, 15:30 IST).** In chat the requester named AHO521 as QA owner and M2689 as the delegate, and gave the email address for M2689. On `AnmolDristiDev` the empty `MST_UserMaster.Email` of M2689 was filled with that address by SQL (one row; the earlier value was NULL). The QA owner and the delegation are not saved yet: they are to be set on the Approval Config and Approval Delegation pages after deployment, and the delegation period and reason are pending. This note does not authorize a commit, a deployment, or a run on LIVE.

**Additive SKU request localhost test record (2026-12-28, 15:46 to 16:12 IST).** The working-tree build ran in IIS Express on a developer PC, connected to `AnmolDristiDev`. The requester performed the steps in the browser; the results below were read back from the database afterwards. The QA owner (AHO521) and a delegation to M2689 for 2026-12-28 were set on the pages by AHO445.

| Ticket | Case | Observed result |
|---|---|---|
| `MD26120001` | New SKU, approved by Manager S537 then QA owner AHO521 | `SKU1082` (74 g, tare 1.80) added; ticket Resolved |
| `MD26120002` | Tare change, approved by S537 then AHO521 | `SKU002` tare 0.00 to 1.76; one tare history row added |
| `MD26120003` | Tare change, approved by S537, rejected by AHO521 | Ticket Rejected with the reason; `SKU003` unchanged |
| `MD26120004` | Same tare change raised again, approved by S537, then by delegate M2689 | `SKU003` tare 0.00 to 2.00; trail records M2689 on behalf of AHO521 |

Limitations: every step was done by AHO445 through Switch User, so this is not acceptance by the named approvers. The ticket trail does not show the acting administrator (`ImpersonationAuditRules` exists but is not called); whether to add it is pending. The request was raised only from `qaqc_inspector_rpt.aspx` and `qaqc_packet_weight.aspx`; the other four forms were not tested. No ITSM mail delivery was observed. This record does not authorize a commit, a deployment, or a run on LIVE.

**Additive decision note (2026-12-28, after 16:12 IST).** The requester answered both open points in chat: the ticket trail stays as it is (the acting administrator is not added), and this work may be committed to the current branch, without `AnmolDristi/Web.config` and the personal publish settings. A push, a deployment, and a run on LIVE are not covered.

**Additive LIVE database record (2026-12-28, 16:31 IST).** The requester ran `ITSM_SkuMasterRequest_Schema_20261228.sql` on `AnmolDristi`. The first attempt stopped at the Parent Category guard and changed nothing: LIVE names that category "Non-SAP Applications" (Id 10), not "Non-SAP Apps". The apply and rollback scripts were changed to accept either name; the apply script still requires exactly one active match, and the rollback script has not been run (apply script now SHA-256 `7B1CAF36C464BB21962B36FA8C5E8731DCC22F38BDCF3572424E70E757B7AF49`; the version run on `AnmolDristiDev` was `4704D01A...`). The second run ended with "ITSM SKU and tare weight requests are in place." (output quoted by the requester). Read back afterwards with read-only queries: the three `itsm` tables (empty), `dbo.usp_ApplyApprovedSkuRequest`, request type `MD` (Id 4), category "SKU Master Data" (Id 54), one availability row (Id 185), and `dbo.GetBrandSKUs` reading the current database. LIVE has six branches enrolled for branch routing, but no `itsm.MST_BranchRoutingApplicability` rows and no active agent or group mappings on any category, so these tickets are expected to reach the default "IT HOD Group"; no LIVE ticket has been observed. The application package was built from `444dd69` and its deployment to LIVE has not been observed. No LIVE QA owner is set.

**Additive ITSM dashboard design note (2026-12-29).** Chat decisions on 2026-12-29 are planning inputs, not signed owner decisions. Design: `docs/itsm-dashboard-design-20261229.md`. Permission script: `Database/Deployments/ITSM_Dashboard_Permission_20261229.sql`. The SQL was not run. Status: `unapproved-candidate`. The 2026-11-30 flow document still records “ITSM reporting UI” as pending; that sentence stays as written. This note does not authorize a commit, a SQL run, or a deployment.

**Additive ITSM dashboard enrichment note (2026-12-29, later the same day).** The design-note sentence above stays. A later chat request asked to enrich the ITSM dashboard for IT HOD, agents, and management reviews using only masters already used by the ITSM module. The additive record is `docs/itsm-dashboard-design-20261229.md` §7: gap list, department display join (`MST_UserMaster.DepartmentId` to `MST_Department.Department_ID`, matching the HRMS insert write and existing application joins), company ops remaining company-wide for `ITSM.Queue.View`, and scoped ops following Self / Reportee / Region / Department. HRMS markdown that still says `DepartmentId` stores `MST_Department.Id` is kept. Status remains `unapproved-candidate`. This note does not authorize a commit, a SQL run, or a deployment.

**Additive ITSM dashboard UTA note (2026-12-29, about 12:20 IST).** The design and enrichment notes above stay. A localhost UTA of the ITSM Dashboard was requested for actor AHO445. Record: `docs/itsm-dashboard-uta-20261229.md`. Status: `execution-record`. The Cursor browser was redirected to login after IIS Express on port 53713 had to be started again. Dashboard cases UTA-01 through UTA-12 are **NOT RUN**. Unauthenticated open of the dashboard was observed to redirect to login. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard UTA follow-up note (2026-12-29, about 12:22 IST).** The UTA note above stays. Later in the same UTA, `home.aspx` was observed signed in as **AHO445 / Kaushik Kumar Majhi**, and the ITSM sidebar listed **Dashboard**. IIS Express on port 53713 then stopped before Dashboard was opened. After IIS Express was started again, `home.aspx` redirected to login. Dashboard body cases remain **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md`. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard UTA signed-in run note (2026-12-29, about 12:40 IST).** The UTA notes above stay. After the user signed in again as AHO445, the localhost dashboard body was exercised. The rewritten execution record is `docs/itsm-dashboard-uta-20261229.md`. Observed: title **ITSM | Dashboard**; default Self load; scopes Self / Reportee / Region / Department; department name **Information Technology and Application Support**; region **East**; attention queue; ticket detail with tenant **Anmol Industries Ltd**. Recorded FAIL: attention/drill-down treated Resolved tickets as open; Region and Department scorecard header totals did not match the visible grid on every column. Self-only access, cross-tenant refusal, SQL catalog reads, UAT, and LIVE remain **NOT RUN**. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard UTA retest note (2026-12-29, later the same day).** The 12:40 IST signed-in note above stays, including its Region/Department grid-mismatch sentence. A later live dump of those scorecard grids, recorded in `docs/itsm-dashboard-uta-20261229.md` §9, summed Region and Department Open / Resolved / Closed / Reopens / SLA breach / Age 7+ to the same figures as the headers. That later dump is the UTA-09 observation in the current execution record. The 12:40 screenshot-sum reading is kept as a *quoted earlier reading* in the UTA file. Still observed: UTA-07 **FAIL** because Resolved tickets were listed as attention/open items; Region scoped SLA breached **22** vs header **27**; Department scoped SLA breached **19** vs header **24**. Opening ticket **IR26120016** showed an automatic 72-hour close notice and then changed dashboard counts. Self-only access, cross-tenant refusal, SQL catalog reads, UAT, and LIVE remain **NOT RUN**. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard tabular-view note (2026-12-29, later the same day).** The design, enrichment, and UTA notes above stay. A later chat request asked to add a tabular view to dashboard grids and to show values or counts wherever possible. The additive record is `docs/itsm-dashboard-design-20261229.md` §7.7. Charts and tiles remain. Tables of the same counts, and Share % on named volume series, were added. Status remains `unapproved-candidate`. This note does not authorize a commit, a SQL run, or a deployment.

**Additive ITSM dashboard tabular-view browser note (2026-12-29, later the same day).** The tabular-view note above stays. After that change, a browser open of the localhost dashboard redirected to login. `home.aspx` also redirected to login. No password was typed. Signed-in table verification is **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §10. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard tabular-view signed-in note (2026-12-29, later the same day).** The login-required tabular-view browser note above stays. A later signed-in localhost open as Kaushik Kumar Majhi observed the new count tables on Self and Region, including Share % and Total rows. Self company table Open **95**; Region scoped ops table Open **45**; AHO445 drill-down status Total **8**. Region scoped SLA breached table **22** vs scorecard **27** was still observed. Record: `docs/itsm-dashboard-uta-20261229.md` §10. Remaining §8 NOT RUN items stay **NOT RUN**. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard defect-recheck note (2026-12-29, later the same day).** The signed-in tabular-view note above stays. A later dump recorded D1 heading mojibake `â€”`, D2 Resolved attention rows, and D3 Region scoped SLA breached **22** vs scorecard **27**. Scorecard SLA counts were then aligned to non-terminal assigned tickets, and dashboard heading dashes were changed to ASCII `-`. After rebuild, the dashboard redirected to login. Post-fix signed-in retest is **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §11. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard UTA completion note (2026-12-29, later the same day).** The defect-recheck note above stays, including its **NOT RUN** post-fix sentence. After the user signed in again as AHO445 / Kaushik Kumar Majhi, a later localhost pass observed the new count tables on Self and Department, with Region as a second wider scope. Heading mojibake `â€”` was not observed. Region scoped SLA breached **22** matched the scorecard **22**. Department scoped SLA breached **19** matched the scorecard **19**. UTA-07 / D2 Resolved attention rows were still observed. D4 blank branch option and D6 pending-approval populations were still observed. Ticket detail was not reopened. Self-only access without Queue.View, cross-tenant refusal, SQL catalog reads, CSAT with scores, UAT, and LIVE remain **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §12. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard remaining-case note (2026-12-29, later the same day).** The completion note above stays, including its **NOT RUN** filter / Reportee / ticket-detail sentences. A later AHO445 localhost pass re-applied IR, P3, Network, IT-HOD Group, Corporate East, and a combined empty filter, then restored Open **95**. Reportee header **Reportee tree (includes you)** showed AHO539 and AHO445, with scoped Created **9**. Ticket **CR26120016** opened as Status **Pending Approval**, Assignee **Unassigned**, tenant **Anmol Industries Ltd**, and return reached the dashboard with Open still **95**. Attention queue still listed seven Resolved tickets. Resolved `IsTerminal` and dashboard open/unassigned definitions were not changed. Self-only access without Queue.View, cross-tenant refusal, SQL catalog reads, CSAT with scores, UAT, and LIVE remain **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §13. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard defect-and-presentation note (2026-12-29, later the same day).** The remaining-case note above stays, including its UTA-07 **FAIL** and the sentence that Resolved `IsTerminal` was not changed. A later chat request asked to address the remaining open defects and restyle the dashboard. Dashboard open work now excludes Resolved while leaving `MST_TicketStatus.IsTerminal` unchanged. Ticket Queue All Open still uses `!IsTerminal`. Blank dashboard branch labels are omitted. Pending-approval and company Unassigned figures are labelled as distinct populations. Design: `docs/itsm-dashboard-design-20261229.md` §7.9. After rebuild, the localhost dashboard redirected to login. Signed-in retest is **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §14. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard calmer-layout note (2026-12-29, later the same day).** The defect-and-presentation note above stays. A later chat request asked to restyle the dashboard because it felt clumsy. The additive record is `docs/itsm-dashboard-design-20261229.md` §7.10: compact sentence-case filters, five primary snapshot tiles, collapsed definition text, section order Snapshot → Needs attention → Trend → Breakdown → Agent performance, grouped breakdowns, and a shorter attention grid. Metric definitions, fail-closed company ops, Ticket Queue, and `IsTerminal` were not changed. After rebuild, the localhost dashboard redirected to login. Signed-in layout verification is **NOT RUN**. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard first-screen pass note (2026-12-29, later the same day).** The calmer-layout note above stays, including its §7.10 section-order sentence. A later chat request said signed-in screenshots of that restyle still felt clumsy. The additive record is `docs/itsm-dashboard-design-20261229.md` §7.11: compact company snapshot, Self scoped snapshot omitted when company ops are visible, Needs attention then Agent performance before Trend and Breakdown, visible count tables, and a 15-row default attention list with the full count kept. Metric definitions, fail-closed company ops, Ticket Queue, and `IsTerminal` were not changed. After rebuild, the localhost dashboard redirected to login. Signed-in first-screen verification is **NOT RUN**. Record: `docs/itsm-dashboard-uta-20261229.md` §18. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard multi-select filter note (2026-12-30).** The first-screen pass note above stays, including its single-select filter wording in earlier dashboard notes. A later chat request asked for Select All and Clear on each dashboard dropdown. In chat the requester chose multi-select for Request type, Priority, Home branch, Parent category, and Support group, with Scope left single-select. Empty or Clear means All. The additive record is `docs/itsm-dashboard-design-20261229.md` §7.17. After rebuild, `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` refused the connection because IIS Express was not listening. Signed-in filter verification is **NOT RUN**. Status remains `unapproved-candidate`. This note does not authorize a commit, a SQL run, a deployment, or acceptance.

**Additive ITSM dashboard multi-select signed-in observation (2026-12-30, later the same day).** The multi-select note above stays, including its earlier **NOT RUN** sentence. Later the same day IIS Express was listening on port 53713 and the dashboard was opened signed in as Kaushik Kumar Majhi. The observation is `docs/itsm-dashboard-design-20261229.md` §7.18: Request type Select All and Clear, IR+SR Apply, Reset filters, Priority Select All and Clear, and the other three lists opening with Select All and Clear. Status remains `unapproved-candidate`. This note does not authorize a SQL run, a deployment, or acceptance.

## 8. Open conflicts and pending decisions

Both sides are preserved and the decision is **pending**. No resolution is
asserted by this index.

The earlier review's `F-`-series conflict register (`F-01`–`F-18`, status
`BLOCKED` 8 · `NOTICE ADDED` 4 · `RESOLVED` 4 · `DOCUMENTED` 1 · `NO ACTION` 1) is
recovered verbatim in `docs/reviews/Post_GoLive/Recovered_Conflict_Register_20261015.md`,
whose `Status` column — not the original summary, which claimed "10 conflicts
registered" — is the authority for those counts. That series is distinct from the
`C-1`–`C-10` register above and from the Functional Specification's unrelated
`F-01`–`F-11` forbidden-transition table; cite the source when citing an `F-` ID.

| ID | Conflict | Sources | Decision owner |
| --- | --- | --- | --- |
| C-1 | **Which procedure pair owns Auditor finalization.** At tag `tada-v1.1-postgolive-fsot-2026` (`3779d185`) `usp_ProcessApprovalAction` writes `Completed` on the last Auditor day and `usp_MarkRequestReadyForPayment` requires `Completed`. At `HEAD` and tag `tada-post-rc019-2026-09-28` (`bc87682f`) the first leaves the header `Pending`, while the second still requires `Completed` at `bc87682f` and additionally accepts `Pending` at `HEAD`. | `Database/Stored Procedures/Approval/usp_ProcessApprovalAction.sql`; `.../usp_MarkRequestReadyForPayment.sql`; the two tags | Release owner / IT Application Owner |
| C-2 | **Is `Completed` allowed to be an approval-engine state?** Phase 1 says no (H-2; TD "Forbidden — [G-05]"), yet both candidate pairs write it. The specification's own approval table is unsigned. | `docs/FunctionalSpecification_MonthlySalesClaims_Phase1_v1.0.md` L373–377, L436–445, L1301; `docs/TechnicalDesignSpecification_MonthlySalesClaims_Phase1_v1.0.md` L1134–1136; the two procedures | BPO (Sales), BPO (Finance), Audit |
| C-3 | **Two definitions write the same payable column.** `Approval/usp_RecalculateApprovalRequest.sql` (L162/L181) and `Utilities/usp_RecalculateApprovalRequest.sql` (L193/L229) both write `FinalApprovedAmount`. | those two files | IT / DB owner |
| C-4 | **Repository vs deployed bodies.** Documented as BLOCKED in L2-R25: repository, UAT, and LIVE bodies differ for several procedures. | `L2_Auditor_Risk_Register.md` (L2-R25); `TA_DA_Deployment_Checklist.md` L837–851 | IT / DB owner, with live-environment evidence |
| C-5 | **The candidate is labelled unauthorized yet recorded as promoted.** `usp_MarkRequestReadyForPayment.sql` L13 says "Not authorized for UAT or LIVE execution"; the checklist records a Production promotion of a body matching that catalog hash on 2026-10-14 07:59. | both files | CAB / IT Application Owner |
| C-6 | **The as-is capture contradicts the certified tag.** | `L2_Auditor_Status_Transitions.md` vs `3779d185` | Release owner (follows C-1) |
| C-7 | **The Post-Go-Live baseline predates RC-017–RC-024** while declaring itself the frozen reference point. | `Post_GoLive_Baseline.md` vs `TA_DA_PostGoLive_Consolidated_Certification.md` §8 and later records | Release owner |
| C-8 | **RC-018 release evidence and scripts are absent at `HEAD`.** 36 files in `docs/reviews/Post_GoLive/RC018/` and 42 scripts `Database/Scripts/016`–`029*` exist at `9ab2e588` and 35/… at `main` `13e1694`, but 1 file and 23 scripts at `HEAD`. | §9 below | Release owner / CAB |
| C-9 | **`.gitattributes` line-ending policy differs from the certified baseline.** | `.gitattributes` at `9ab2e588` vs `HEAD` | IT / DB owner |
| C-10 | **Auditor→L1 routing is implemented in SQL but disabled in the UI.** `usp_ReturnApprovalRequestToL1.sql` exists; `ClaimsApproval_v2.aspx.cs` L1206–1208 refuses the action. | both files | BPO (Sales) + Audit |
| C-11 | **Is branch a routing input for ITSM tickets?** Phase E (R-1/R-2, 2026-12-04) says branch is for location and reporting only and retires branch routing. The 2026-12-21 proposal adds a branch layer that wins before company-wide mappings. | `docs/itsm_company_wide_category_routing_design.md` §0, §D.2; `docs/itsm_branch_routing_layer_design.md` §3, §8 | ITSM business owner. **Update 2026-12-21:** the requester answered "Approve the design direction for build planning" in chat. That is not a signed owner decision and does not authorise a build; the Phase E record is unchanged and the owner's confirmation on the record is still outstanding. |
| C-12 | **May the Global IT Head (IT HOD) raise a Change Request?** C3 (2026-12-11) says no: "Global IT Head raises CR → prohibited", and HEAD refuses it (`ApprovalSeedingRules.GlobalItHeadCrProhibitedMessage`; `f990746` hides CR from the Global IT Head). On 2026-12-23 at about 11:32 IST the requester stated in chat an approval baseline under which an IT HOD may raise a CR and the IT HOD's Reporting Manager approves it. | `docs/itsm-r10-consolidated-implementation-delta-20261211.md` §2.3a, §4 P0; `docs/itsm-flyer-and-sop-source-20261215.md` §5; chat 2026-12-23 | ITSM business owner. **Not implemented.** Both sources are kept. Open before any build: whether the IT HOD must also be an active Company-Wide IT Team member, what happens when the IT HOD's Reporting Manager is not a valid approver, and the same signature/role question as D-2. **Update 2026-12-23 (chat):** the requester answered that the IT HOD may raise a CR without Company-Wide IT Team membership, and that the create is refused when the IT HOD's Reporting Manager is missing, inactive, or in another company. The signature/role question stays open. **Update 2026-12-23 (later):** implemented in the working tree on top of `6f0472a`, uncommitted (`ApprovalSeedingRules`, `CompanyItTeamRules`, tests). Approval rule tests pass and the two new LocalDB integration cases pass. **Update 2026-12-23 (UAT):** observed on `AnmolDristiDev` with test tickets 168 to 171: a CR by the IT HOD seeds one Manager row for the IT HOD's Reporting Manager and no IT Head row; approve and reject both work; an IT team member's CR and the IT HOD's SR behave as before; a non-member does not see CR. The invalid-manager refusal was not run on UAT. Detail: `docs/itsm_branch_routing_layer_commit_and_golive_readiness_20261223.md` §5.5. Not signed off by an owner; the signature/role question stays open. |

**Additive C-11 update (2026-12-23).** Asked to confirm D-2 of `docs/itsm_branch_routing_layer_build_plan.md` §2 (adoption of the branch layer as a partial reversal of Phase E decisions R-1/R-2, the C-11 question above), the requester answered in chat at 10:16 IST: "D-2 : Yes, Accepted." The two earlier entries above are kept as written. This is a second chat answer. No signature, role, or document reference was supplied with it, and the repository does not state whether the requester is the ITSM business owner, so whether it satisfies "confirmation on the record" is for the ITSM business owner / release owner to say. It does not authorise a deployment: a named LIVE authorisation, backup confirmation and the other gates in `docs/itsm_branch_routing_layer_commit_and_golive_readiness_20261223.md` §6 remain open. The Phase E record is unchanged.

**Additive approval-baseline record (2026-12-23).** The requester stated this approval baseline in chat at about 11:32 IST: "1. IR - No Approvals 2. SR - Requestor's Manager Approval (L1) followed by IT HOD Approval (L2) 3. CR - Only IT HOD Approval. In cases IT HOD is Requestor than his L1 or Reporting Manager Should be mapped for Approvals". The requester then answered four follow-up questions in chat:
- An SR whose Reporting Manager is the IT HOD gets one approval row, which is the current `skipDuplicateItHead` behaviour.
- An SR whose Reporting Manager is missing, inactive, in another company, or the requester goes to the IT HOD only. This is QUEUE-1, unchanged.
- An SR raised by the IT HOD goes to the IT HOD's Reporting Manager only and is refused when that manager is not valid. This is the SR half of C3, unchanged.
- The Approval Config switches stay editable, with no lock in code.

All of this matches HEAD and the AnmolDristiDev settings read on 2026-12-23: IR Manager off and IT Head off; SR on and on; CR off and on; active IT Head AHO540. The one exception is the CR half of item 3, which is conflict C-12 above.

**Additive owner-confirmation record (2026-12-23, about 13:30 IST, chat).** After the requester was shown the C-12 and C-11 / D-2 details, the requester selected, in a chat form, to confirm both as ITSM business owner: C-12 (the IT HOD may raise a Change Request, approved by the IT HOD's Reporting Manager, with no Company IT Team membership, refused when that manager is missing, inactive or in another company) and C-11 / D-2 (the branch routing layer as a partial reversal of Phase E R-1/R-2). The form offered a field for the requester's name and role; its content was **not received**, so **no name, role, signature or document reference is on this record**. This is a chat confirmation recorded as received. It does not replace the earlier entries, which are kept, and it does not decide whether the requester is the ITSM business owner of record or whether the confirmation is enough for LIVE: that is for the release owner. It authorises no deployment; G-5, G-6, G-9, G-11 and G-12 of `docs/itsm_branch_routing_layer_commit_and_golive_readiness_20261223.md` §6 stay open. Still open on C-12: the signature/role question as for D-2.

These answers point T-1 in `docs/itsm_branch_routing_layer_commit_and_golive_readiness_20261223.md` §4 toward aligning the ApprovalSeeding tests to HEAD plus QUEUE-1. The tests have not been changed. This record does not authorise a code change or a deployment.

### C-1 detail — the two terminal procedure pairs

| Ref | `usp_ProcessApprovalAction` | `usp_MarkRequestReadyForPayment` |
| --- | --- | --- |
| tag `tada-v1.1-postgolive-fsot-2026` (`3779d185`) | last Auditor day writes `Completed` | requires `Completed` |
| tag `tada-post-rc019-2026-09-28` (`bc87682f`) | leaves the header `Pending` | requires `Completed` — no reachable writer |
| `HEAD` (`52c1f32`) | leaves the header `Pending` | review candidate; also accepts `Pending` |

Nothing in this repository resolves which pair ships; the decision is pending.
Before trusting any ref, verify the terminal **pair**, not the tree:

```
git show <ref>:"Database/Stored Procedures/Approval/usp_ProcessApprovalAction.sql"
git show <ref>:"Database/Stored Procedures/Approval/usp_MarkRequestReadyForPayment.sql"
```

**Recovery gate (not a decision, a precondition).** No state-changing UAT is
safe until a UAT full backup finishing after `2026-10-12 14:02:57.583` exists,
passes `RESTORE VERIFYONLY … WITH CHECKSUM`, and the apply/rollback gates are
opened by a named owner. As recorded in `TA_DA_Deployment_Checklist.md` L403,
the newest qualifying UAT backup finished **2026-10-08 11:02:17**, so the gate is
**BLOCKED**.

## 9. Stale or unavailable references — recorded, not "fixed"

These were checked and deliberately **left as written**, because "correcting"
them would assert a fact that the repository does not establish.

| Reference | Where | Finding |
| --- | --- | --- |
| `docs/reviews/Post_GoLive/RC018/` pack (36 files) and `Database/Scripts/016`–`029*` (42 files) | `docs/reviews/RC019/RC019_Foundation_Gate.md` L67–73, L90 | Absent at `HEAD`. Removed by commit `9fdeb78` (2026-09-28 22:29:29 +0530, "RC-017C: drop RC-018 packaging so the pull request is only the soft-delete face refresh.", 78 paths deleted). Present at `9ab2e588` and at `main` `13e1694`. Restoring them is a release/CAB decision. |
| `Database/Scripts/015*_RC018_Phase0_*.sql` | `docs/reviews/RC019/RC019_Foundation_Gate.md` L88–91, L114–117 | Correctly recorded as **untracked local-only** files. Verified: they never existed in any commit. Not a stale reference. |
| `AnmolDristi/Database/Operational/TA_DA_SQL_Reconciliation/` | `TA_DA_Deployment_Checklist.md` L289 | The path is absent from the inspected committed history and current worktree; 30 paths were found in the untracked payload of `stash@{1}^3`, reachable only through a reflog entry at the time of verification. This payload is not a committed or certified source of record. |
| `docs/reviews/RC019/executions/`, `docs/reviews/RC019/evidence/` | `docs/reviews/RC019/templates/*` | Prescribed, intentionally empty destinations. Not broken links. |
| `AnmolDristi/PolicyResolutionService.cs` | `TechnicalDesignSpecification_...` L185 | The row lists two candidate locations; the existing file is `AnmolDristi/BLL/PolicyResolutionService.cs`. Editing a specification to pick one is a design claim, not a navigation fix. |
| `See §8, D-3.` (formerly on the `Database/Deployments/MarkReadyAuditorRow/` row) | `docs/INDEX.md` §6 · source recovered 2026-10-15 | **Unresolved — target not established; mapping awaits owner confirmation.** The authoring source has since been recovered: `D-3` is not a conflict ID but decision `D-3` of the earlier authority-audit decision register (`D-1`–`D-9`), preserved verbatim in `docs/reviews/Post_GoLive/Recovered_Conflict_Register_20261015.md` §6 — "Is the 2026-10-14 07:58 Production promotion of `usp_MarkRequestReadyForPayment` (`E9097D3A…`, LEN 11181) accepted as a valid production state …", owner **CAB + IT Application Owner**. The label was written on a row that points at §8, which holds the `C-1`–`C-10` conflict register — hence it does not resolve in this file. Its subject matter corresponds to `C-5` (owner "CAB / IT Application Owner") and it cites the same repository fact (`Production_B_Apply.sql` `@Execute = 0`, L39–42), but **no source states that the label meant `C-5`, so that mapping is not asserted here**. **Required:** an owner confirmation that §8 `C-5` is the intended target, or an edit re-pointing the row. |
| `packages/**/README.md` relative links | vendored NuGet packages | Third-party content; out of scope. |

## 10. Verified baseline references

| Ref | Target | Use |
| --- | --- | --- |
| tag `tada-v1.0-go-live-2026` | `94bc2089` | RC-001–RC-013 go-live object. Historical; shipping it alone is recorded as forbidden. |
| tag `tada-v1.1-postgolive-fsot-2026` | `3779d185` | The certified application + SQL baseline (RC-014B/D + RC-015A/B/C). |
| tag `rc-017-022-uat-certified` | `369b47c` | RC-017–RC-022 UAT certification. |
| tag `rc-023-uat-certified` | `4644baf` | RC-023 UAT certification. |
| tag `tada-v1.1-rc017-live-hotfix-2026` | `47f3f65b` | RC-017 LIVE hotfix baseline. |
| tag `rc018-executed-production-20260927` | `9ab2e588` | RC-018 production **execution** closeout; holds the full RC-018 evidence pack. |
| tag `hotfix-auditor-selectall-20260928` | `55432ece` | Auditor bulk Select-All UI hotfix. Carries the **certified** procedure shapes. |
| tag `rc019-foundation-20260928` | `3f60f966` | RC-019 foundation. |
| tag `tada-post-rc019-2026-09-28` | `bc87682f` | **Do not use as a code baseline** — its two terminal procedures are mutually inconsistent (C-1). |

All nine tags are ancestors of `HEAD`. Prefer
`git merge-base --is-ancestor` over commit dates: several tags share 2026-09-28.

### Choosing a baseline

Name the question before choosing:

| Question | Baseline |
| --- | --- |
| *What was certified?* | tag `tada-v1.1-postgolive-fsot-2026` (`3779d185`) |
| *What was executed in production?* | tag `rc018-executed-production-20260927` (`9ab2e588`) plus `docs/releases/TA_DA_GoLive_2026/TA_DA_Deployment_Checklist.md` |
| *What should ship next?* | unresolved — see §8, C-1 |

Never use `tada-post-rc019-2026-09-28` as a code baseline. Do not treat a
repository note as proof of live state, and do not treat the repository as proof
of what is deployed; the two are known to differ.

**Additive HOD Team Leader handoff note (2026-12-31).** The flyer SOP line that reassignment of a group ticket stays inside the group is kept. A later chat request asked that when IT HOD reassigns a ticket to a Team Leader who has team members, that team can take ownership or reassign inside the leader's team. The working-tree implementation is recorded on `docs/itsm-flyer-and-sop-source-20261215.md`. Decision on SOP wording remains pending. This note does not authorise a deployment.

**Additive O-3 home-branch override note (2026-12-31).** Design decision O-3 remains "Yes": a branch-mapped agent must belong to that branch (`docs/itsm_branch_routing_layer_design.md` §1.1 and §3.2). A later chat request asked for a case-by-case admin override with a reason, and chose that routing keep using the overridden agent after a later home-branch move until the mapping is switched off. The working-tree implementation is recorded on that design note. Decision on changing O-3 itself remains pending. Script `Database/Deployments/ITSM_SupportMappingHomeBranchOverride_20261231.sql` was not run. This note does not authorise a deployment.
