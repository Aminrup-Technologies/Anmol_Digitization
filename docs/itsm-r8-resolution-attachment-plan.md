# ITSM R8 — Resolution Attachment Plan

| | |
| :--- | :--- |
| **When** | 27 November 2026. Corrected the same day against `docs/itsm-r8-r10-freebuff-review.md`. |
| **Branch observed** | `cursor/itsm-category-order-filters` @ `fdb3cf64a07ce7256b96def765d2e81a4e357d5d` |
| **Tree** | Working tree, including uncommitted R1–R7 files. This plan does not treat that work as tester-accepted. |
| **Review** | FreeBuff, 27 November 2026. Verdict: **PASS WITH CONDITIONS**. Not ready to implement as first written. Finding IDs below are the review’s. They are not owner-decision IDs. |
| **This document** | Planning only. No source, schema, or data change is authorized by it. |

## Labels

| Kind | Meaning |
| :--- | :--- |
| **Inspected** | Present in the working tree cited below |
| **Approved** | Stated in the R8 planning request |
| **Specified** | Written in `docs/05-data-architecture/` or `docs/06-implementation/`. May differ from code |
| **Proposed** | Design in this plan. Not implemented |
| **Open** | Not settled by the approved text, the repository, or the FreeBuff review |

The first draft said a permitted filename always fits the audit row. That claim was wrong for `NewValue` (finding R8-2). The correction is in §5.

## 1. Requirement and scope

**Approved.** During resolution, the agent may upload one optional resolution summary file or supporting document.

In scope for a later implementation:

- Optional file on the resolve path only.
- Reuse of the creation-attachment controls that this plan verifies as safe to reuse.
- Tenant, type, size, path, and download checks.
- A failure that does not undo a valid resolution.
- Display and download of that file next to the existing attachment list.
- Audit of a successfully stored file, without putting the storage path in the audit text.

Out of scope is listed in section 12. R1–R7 behaviour stays as it is until a later, separate implementation.

The file is optional in the approved text. A Resolved ticket with no resolution file is therefore not, by itself, a broken requirement. What must not be silent is a failure of a file the user did submit, and a second resolution row if decision R8-1-RULE makes “one file” a hard rule (finding R8-3, decision R8-1-RULE).

## 2. Current repository findings

### 2.1 Creation upload is real, and it is not a generic attachment API

**Inspected.** `CreateTicket.aspx` posts optional files through `fuAttachments` (`AllowMultiple="true"`). After `TicketService.CreateTicket` commits, `CreateTicket.aspx.cs` calls `TicketAttachmentService.SaveAfterCreate`. The ticket transaction does not include the file. Failures are stored in session under `ItsmAttachmentFeedback.FailureSessionKey` (`"ItsmAttachmentFailures"`) and shown once on `TicketDetail`.

**Inspected.** `TicketAttachmentService.Insert` refuses the row unless `UploadedByCode` equals `Tickets.RequesterCode`. An agent upload that called `SaveAfterCreate` unchanged would be rejected with *"Attachment uploader does not match the ticket requester."* The file would then be deleted by `AttachmentUploadService` (compensating delete). This method is not reusable for R8 as it stands.

**Inspected. Finding R8-5.** `Insert` does not filter `Tickets.CompanyId`. The requester check is the only authorization on the creation write. That limitation stays on the creation path. R8 does not “fix” it by widening `Insert`. Download authorization is separate and does check the tenant.

**Inspected. Finding R8-1.** `Insert` has no uniqueness guard. `AttachmentUploadService.WriteOne` calls `TryInsert` per file. Two concurrent requests can both pass a “no row yet” check. The compensating delete removes only the file from the request that failed. It does not remove another request’s committed row.

### 2.2 Validation, storage, and download that are reusable

| Piece | Symbol | Inspected behaviour |
| :--- | :--- | :--- |
| Allowlist | `AttachmentValidationService` | `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.txt`, `.csv`, `.png`, `.jpg`, `.jpeg`, `.gif`. ZIP is not allowed. No MIME sniff. |
| Size | `AttachmentValidationService.MaxBytes` | 20,971,520 bytes (20 × 1024 × 1024). Declared length and streamed length are both checked. |
| Name | `AttachmentValidationService.Validate` | Rejects `..`, slash, backslash, colon, control characters, empty base name, and names longer than 255. |
| Bytes | `AttachmentUploadService.SaveFiles` / `WriteOne` | Writes `{ticketId}/{guid}{extension}` under the root. `TryCombineUnderRoot` rejects rooted paths and `..`. Metadata failure deletes that file only. |
| Root | `CreateTicket.aspx.cs`, `DownloadAttachment` | `Server.MapPath("~/UploadedFiles/ITSM")`. |
| Download | `DownloadAttachment.ProcessRequest` | Session `WORKMAN`, `USERID`, and `BRANCH` required. Missing file and denied actor both return 404 (`AttachmentAccessRules.ConcealDownload`). The gate is `CanViewTicket`. |
| View rule | `ItsmTicketAccess.CanViewTicket` | Company match first, then requester, assignee, pending approver, `ITSM.Ticket.View`, mapped agent, or active support-group member. |
| List | `TicketDetailService` → `rptAttachments` | All rows for the ticket, ordered by `UploadedOn`, then `Id`. DTO is `Id`, `FileName`, `UploadedOn` only. The list is filled for a caller who already passed ticket view. It is not a second authorization check. |

**Finding R8-4.** The plan must not treat “can view the ticket” and “can download” as one surface merely because both happen to use `CanViewTicket` today. The list shows names to anyone who loaded the detail. Download is a separate request to `DownloadAttachment.ashx`. A resolution file is not exempt from the ticket-level company gate. Whether it should be *stricter* than an ordinary attachment is open (section 6).

**Finding R8-7.** Resolution files use the same `AttachmentValidationService` limits. No tighter type list, no different size, no different 255-character name cap, unless a later owner decision says so. None is open under that heading: the approved file is “a document”, and this plan does not invent a second allowlist.

**Finding R8-8.** The resolution bytes are written only by `AttachmentUploadService.SaveFiles` / `WriteOne`. The new method must not compose a path, copy a directory, or call `FileStream` itself.

**Specified, deployment.** `docs/06-implementation/itsm-r3-attachment-deployment.md` says direct HTTP access to `~/UploadedFiles/ITSM/` must be denied in IIS, and that this denial is not proven by code review. The handler comment in `DownloadAttachment` says the same. This plan does not re-verify IIS.

**Verification limit (review §10).** `Web.config` was not read. `MaxBytes` is the application check. The ASP.NET/IIS request limit may reject the post before that check runs. That limit is unverified.

**Specified.** `docs/05-data-architecture/compliance-and-security.md` forbids full attachment paths in log messages. `AttachmentUploadService.TraceFailure` logs ticket id, display name, and exception type, not the path.

**Inspected.** `itsm.TicketAttachments` columns are `Id`, `TicketId`, `FileName`, `FilePath`, `UploadedByCode`, `UploadedOn`. Indexes: `TicketId`, `UploadedByCode`. There is no purpose column and no unique index on purpose. Schema source: `TicketAttachment` and `202608120550515_InitialItsmSchema`.

**Inspected. Finding R8-2.** `TicketAuditLog.NewValue` is `[StringLength(200)]`. `AddAudit` returns *"Audit new value is too long."* when `newValue` is longer than 200. It does not truncate. `Detail` is refused above 1000 (`AuditDetailMax`). A display name of 201–255 characters is legal for `AttachmentValidationService` and illegal as `NewValue`. The first draft’s sentence that “the name fits the audit row” was wrong for `NewValue`. A 255-character name does fit `Detail`.

### 2.3 Where a resolution file would have to appear

**Inspected.** Resolve is not a separate button.

- `TicketDetail.aspx` function `itsmStatusActionSelected` reads the dropdown, and for **Resolved** opens `window.prompt` for the summary, confirms, then `__doPostBack` on `ddlTargetStatus`.
- `txtResolution` is filled by that script. `divResolution` is `display:none`.
- `TicketDetail.aspx.cs` `ddlTargetStatus_SelectedIndexChanged` calls `TicketUpdateService.ChangeStatus` with `txtResolution.Text`.
- `ChangeStatus`, when the target name is `"Resolved"`, requires non-empty text of at most 1000 characters, sets `ResolutionText` and `ResolvedOn`, and writes audit `ActionType` `"Resolution"` (when replacing a previous summary) plus `"StatusChange"`. `ChangeStatus` has no file parameter.

A `window.prompt` cannot carry a file. **Finding R8-3.** The file’s order relative to that status change is not defined until the open choice in section 4.4 is made. The prompt path for On Hold, Cancelled, and reopen stays as it is.

**Inspected. Finding R8-6.** `pnlResolution` / `lblResolution` show `ResolutionText` whenever it is non-empty, including after the ticket leaves Resolved. `TicketWorkflow` allows Resolved → Closed and Resolved → In Progress. `TicketActionPolicy` gives those two targets to the requester only. Resolved is not terminal (`Migrations/Configuration.cs`). Re-resolution is a normal path once R9 exists, not an edge case. The fate of a prior resolution file on reopen and on the next resolve is decision R8-1-RULE together with finding R8-6. It is not decided here.

**Inspected.** `CanProcessTicket` is true for the current assignee while status is not terminal. The assignee can still reassign and override priority on a Resolved ticket (`ReassignTicket` and `OverridePriority` reject terminal and Pending Approval only). Upload authorization cannot be “anyone who can see assignee tools”.

### 2.4 Transaction shape today

**Inspected.** Create commits the ticket, then saves files. Each metadata insert is its own `SaveChanges`. There is no ambient transaction around file IO. `TicketUpdateService.ChangeStatus` is its own transaction (status, audit, `SlaClockService.OnStatusChanged`, notification).

## 3. Existing components to reuse

Reuse without behaviour change:

- `AttachmentValidationService` (type, size, name). Finding R8-7: same limits for the resolution file.
- `AttachmentUploadService.SaveFiles` and `WriteOne`, `ResolveExistingFile`, and the path jail. Finding R8-8: no other writer.
- `IncomingAttachment` so the BLL stays free of `System.Web`.
- `DownloadAttachment.ashx` and `AttachmentAccessRules` for the download request.
- `ItsmAttachmentFeedback` for a one-time failure notice.
- The same root `~/UploadedFiles/ITSM/{ticketId}/`. A second folder would skip the R3 IIS deny scope.
- `rptAttachments` as the list of every file. Do not give creation files a second store.

Do not call unchanged:

- `TicketAttachmentService.SaveAfterCreate` / `Insert` (requester-only, no company check, no purpose). Finding R8-5.

## 4. Proposed UI, BLL, DAL, and database changes

### 4.1 Database — proposed

Add a column on `itsm.TicketAttachments`. Do not add a table.

| Column | Proposed shape | Notes |
| :--- | :--- | :--- |
| `AttachmentPurpose` | `nvarchar(20)` not null, default `'Create'` | Allowed values, enforced by a check constraint as well as the BLL: `Create`, `Resolution`. No other value. |

Backfill existing rows to `Create` by that default. Keep `FileName`, `FilePath`, `UploadedByCode`, `UploadedOn`. The existing `TicketId` index stays for the per-ticket list. It does **not** enforce one resolution row.

**Finding R8-1. Decision R8-1-RULE, still open.** A read-then-insert in application code is not a hard “one resolution file” rule. Two tabs, a double submit, or a retried post can both insert. The compensating file delete cannot remove the other request’s row. If “replace” is later chosen, insert-then-delete-old can delete the winner’s file. The owner has two recorded options and has not picked:

| Option | Meaning |
| :--- | :--- |
| Hard rule | Filtered unique index on `(TicketId)` where `AttachmentPurpose = 'Resolution'` and the row is not in a deleted state. This plan has no delete/soft-delete column today. The index can be `WHERE AttachmentPurpose = N'Resolution'` only if rows are never soft-deleted. A unique-index violation becomes the same user-visible “a resolution file is already stored” message, not a raw SQL error. |
| Advisory | Say so in the requirement. Two resolution rows are an accepted race outcome. Do not describe the rule as hard. |

“Replace” is also undecided: update the existing row in place (same `Id`, safest under concurrency) or insert a new row and soft-delete the old. This plan does not choose. Until R8-1-RULE is set, implementation of the single-file behaviour does not start. The column and the check constraint do not depend on that choice.

**Why a column is required.** Without it, a resolution file is indistinguishable from a creation file, the UI cannot label it, and neither a unique index nor an advisory count can see it. Encoding purpose in the file name would bypass `FileName` as the user’s display name.

No change to `Tickets.ResolutionText`. The typed summary remains mandatory. The file stays optional.

### 4.2 DAL and DTO — proposed

- Map `AttachmentPurpose` on `TicketAttachment`.
- EF migration under `AnmolDristi/ITSM/DAL/Migrations/`, plus a DBA script under `AnmolDristi/Database/`. Neither is run by this plan. No `USE` database name (the anti-pattern in `itsm_phase1b_permissions.sql` is not copied).
- **Shared with R9.** `TicketDetailService` and `TicketAttachmentDto` change together with any R9 detail change. The DTO gains:
  - `AttachmentPurpose`
  - uploader display name
  - the existing `Id`, `FileName`, `UploadedOn`
- `TicketDetailDto` gains `HasResolutionAttachment` (true when any row on that ticket has purpose `Resolution`). The upload panel and any “file missing” hint read this flag. They do not issue a second query with a different filter.
- Migration order with R9 is in section 7. R8’s migration is the earlier of the two EF migrations.

### 4.3 BLL — proposed

New method on `TicketAttachmentService`, `SaveResolutionFile`. It does not weaken `Insert`.

**Finding R8-5. Actor and tenant, proposed and still the working proposal:**

| Actor | Allowed to upload the resolution file? | `CompanyId` source |
| :--- | :--- | :--- |
| Current `AssigneeCode` (`CanProcessTicket`) | Proposed yes, and only while status is `Resolved` and the R9 eligibility rule in §4.4 also passes | Actor `UserMaster.CompanyId` must equal `Tickets.CompanyId`, same comparison as `LoadMutableTicket`. Mismatch returns not found. |
| Requester who is not the assignee | No | — |
| Pending approver, `ITSM.Ticket.View`, group member, “can reassign” | No | — |
| Creation upload (`SaveAfterCreate` / `Insert`) | Unchanged: requester only | Still no `CompanyId` predicate. Documented limitation of the existing path. R8 does not add one there. |

Other proposed steps:

1. Reject when `AttachmentPurpose` would not be `Resolution`.
2. Enforce decision R8-1-RULE inside the same database transaction as the insert (unique index, or the advisory behaviour). Do not use a check-then-act as the only guard if the rule is hard.
3. Call `AttachmentUploadService.SaveFiles`, which calls `WriteOne`. Metadata callback sets purpose `Resolution` and `UploadedByCode` = actor. Do not require actor = requester.
4. Do not modify `Tickets` on upload (no `RowVersion` bump from the file alone). Close and reopen stay independent of a successful upload’s ticket row. They still win the race on status: if status is no longer `Resolved` at insert time, the insert does not commit and the new file is deleted.

`SaveAfterCreate` remains requester-only and writes purpose `Create`.

### 4.4 UI — proposed, with the ordering choice left open

Do not change `itsmStatusActionSelected` for On Hold, Cancelled, or return-to-processing.

**Finding R8-3. Open choice. Not FreeBuff decision UI-1** (that ID is the R10 capability set). The approved file is optional, so option (a) below would change the requirement. This plan does not pick (b) or (c).

| Choice | What it means | Compensation owner |
| :--- | :--- | :--- |
| (a) File required before resolve | Block `ChangeStatus` to Resolved without a stored resolution file | `ChangeStatus`. Conflicts with “optional”. |
| (b) Resolve, then optional follow-up | Status commits with no file. A later `SaveResolutionFile` may add one. A submitted file that fails is visible (`ItsmAttachmentFeedback`). A ticket that never receives a file stays valid. | `SaveResolutionFile` deletes its own file if metadata/audit rolls back. It does not roll back the earlier resolve. |
| (c) One server operation | The resolve post carries the file. If status change fails after the bytes were written, that operation deletes the file. If the file fails, the status change is not committed. | One BLL operation around both, with file compensation outside the SQL transaction. |

The first draft recommended (b) so the R5 prompt stays. That recommendation is **withdrawn as a decision**. It remains the option that matches “optional” and avoids editing the prompt. The owner still has to name (b) or (c) before implementation. (a) needs an approved change to the requirement.

**Multipart postback, required either way.** Adding `FileUpload` makes the Web Forms post multipart for the whole page. A file left selected in `fuResolutionAttachment` is posted with comment, reassign, priority, approve, reject, and status `__doPostBack`. Only the resolution-upload command may call `SaveResolutionFile`. Every other postback ignores `PostedFiles` and does not write bytes. Empty selection on the upload command is a no-op.

Controls, if (b) is later chosen:

- New controls inside `pnlResolution`: `fuResolutionAttachment` (single file) and `btnUploadResolution`.
- Visible only when `HasResolutionAttachment` is false, status is `Resolved`, the actor is the current assignee, and the R9 window still allows the upload (section 10).
- Keep `ddlTargetStatus`, `txtResolution`, `hfTicketId`, `hfRowVersion`, `hfStatusName`, `rptAttachments`, `lblNoAttachments`.
- `rptAttachments` keeps listing creation files. Bind `AttachmentPurpose` as a text label. A second repeater is unnecessary and risks hiding creation files.
- Reuse the failure session notice, keyed by ticket id as `ShowPendingAttachmentFailures` already does.

**Finding R8-6 with R9.** Upload eligibility while the ticket is Resolved is not “for as long as the row says Resolved” until R9’s deadline rule (decision LATE-1) is set. After status leaves Resolved (Closed, or In Progress on reopen), `SaveResolutionFile` refuses. A later resolve opens a new eligibility interval. Whether the previous resolution file remains, is replaced, or blocks the new file is R8-1-RULE. Reopen does not delete the file inside R9’s status change unless that decision says so.

## 5. Proposed workflow and transaction / audit behaviour

1. Assignee resolves with the text rules that exist today. Status, `ResolutionText`, `ResolvedOn`, status audit, and the R7 resolution-clock stop commit together. The file is not inside that transaction unless choice (c) is later approved.
2. `SaveResolutionFile` writes bytes only after `AttachmentValidationService` accepts them, and only through `WriteOne`.
3. **Metadata and audit are one database transaction.** Insert the attachment row, obtain `Id`, then `AddAudit` in that same transaction. If `AddAudit` returns an error or `SaveChanges` fails, roll back the rows and delete the new file. Do not commit a file row without its audit row, and do not commit an audit row without the file row. There is no second transaction “after” the metadata commit.
4. **Finding R8-2. What the audit row stores.**
   - `ActionType` = `ResolutionAttachment` (fits the 50-character action cap).
   - `NewValue` = the attachment `Id` as digits. Never the file name. A 255-character name is a legal upload and an illegal `NewValue`.
   - `Detail` = the display file name. Under the current 255-character name cap this fits the 1000-character detail cap with the name intact.
   - If a future name were longer than 1000, the writer shortens `Detail` to 997 characters plus `...` **before** calling `AddAudit`, and prefixes `Name shortened. ` so the cut is visible. The audit row is still written. `AddAudit` itself does not shorten; it refuses. The caller must hand it a legal string.
   - `CompanyId` = `Ticket.CompanyId`. `ActorCode` = the assignee. `FilePath` is not stored in the audit row and not written to the trace.
5. If status is no longer `Resolved` when the insert runs, the transaction rolls back and the new file is deleted. The earlier status change is not undone.
6. A rejected file (type, size, name, jail, unique-index violation, company mismatch) leaves no new row and no new file. The user sees the existing failure text. There is no audit row for a file that was not stored.
7. A unique-index violation (only if R8-1-RULE chooses the hard rule) is shown as “a resolution file is already stored”, not as an unhandled SQL exception.

**Proposed, unless choice (c) is approved.** File IO stays outside `ChangeStatus`. A disk failure must not roll back a valid resolution. A SQL failure must not leave an untracked file: `WriteOne` already deletes its own file when the metadata callback returns an error, and the callback must return that error when the transaction rolls back.

Do not append the file name to the resolution-text audit. That detail may already be 1000 characters.

## 6. Tenant and authorization controls

| Check | Rule |
| :--- | :--- |
| Session | Existing `Page_Load`: `USERID` and `BRANCH` (page also requires `WORKMAN`). Download handler keeps all three. |
| Tenant on the resolution write | Actor company must equal `Tickets.CompanyId`. |
| Tenant on the creation write | **Unchanged limitation.** `Insert` still does not filter `CompanyId`. |
| Upload actor | Proposed: current `AssigneeCode` only, and only while status is `Resolved` and R9 eligibility passes. |
| Not sufficient for upload | Requester who is not the assignee, pending approver, `ITSM.Ticket.View`, group member, or “can reassign”. |
| List | Names are shown to a caller who can open the ticket. Purpose is a label, not a second ACL. |
| Download | **Finding R8-4, open.** Today’s download uses `CanViewTicket`, so a user who can open the ticket can download. This plan does not exempt the resolution file from the company match inside that gate. Whether resolution files are *more* restricted than creation files is not decided. Do not implement a stricter rule, and do not claim list and download are the same control. |
| Path | Existing jail under `~/UploadedFiles/ITSM`, only via `WriteOne`. No new root. |
| Switch User | **Open, and not FreeBuff AUTH-1.** AUTH-1 in the review is the R10 approval-tab grant. Switch User replaces `Session["WORKMAN"]` (`docs/security/SWITCH_USER_ARCHITECTURE.md`, marker `IsImpersonating`). The approved R8 text does not mention impersonation. Pass a BLL boolean if the owner later refuses it. Do not reference `System.Web` in the BLL. Not decided. |

Direct URL denial remains an IIS prerequisite from the R3 note. This plan does not change `Web.config`. The site request-size limit was not read.

## 7. Migration considerations

- Additive column, `NOT NULL`, default `Create`, plus a check constraint for `Create` and `Resolution` only. Existing creation rows stay valid. Down migration drops the constraint and the column only.
- The filtered unique index is **not** in this migration until R8-1-RULE chooses the hard rule. Shipping the index early would decide that question.
- Do not rewrite `FilePath` values.
- No data copy between folders.
- Deploy the column before the build that writes it. Old code ignores the column; new code must not ship first.
- **Order with R9.** R8’s EF migration is applied before R9’s `AutoCloseDue` migration, so the later model snapshot contains both. Neither script contains `USE`. Parallel edits to `TicketDetailService` and `TicketDetailDto` are one change set, not two conflicting ones.
- Do not run the migration as part of planning, and do not apply it on a database the R1–R7 tester is using until that validation is finished.
- `Web.config` is already dirty in the working tree and must not be edited for this feature.

## 8. UAT scenarios

| Case | Expected | Finding |
| :--- | :--- | :--- |
| Resolve with text and no file | Resolved, summary stored, no attachment row. Same as today. The missing file is allowed because the file is optional. | R8-3 |
| Assignee uploads one allowed file while Resolved | Row purpose `Resolution`, download works for a caller who passes the declared download rule. Audit `NewValue` is the attachment id. `Detail` is the file name. Path is absent. | R8-2, R8-5 |
| File name of 255 characters | Upload accepted. Audit row written. Download uses the stored display name. | R8-2 |
| File name of 256 characters | Rejected by validation. No row, no file, no audit. | R8-7 |
| 20 MB file | Accepted if the unverified pipeline limit allows the post. | R8-7 |
| 20 MB + 1 byte | Rejected in the UI (`ReasonSize`), not only in the trace. | R8-7 |
| Two concurrent uploads | If R8-1-RULE is the hard index: exactly one row, the other user sees the friendly message, both extra files are gone. If advisory: the plan must not promise one row. | R8-1 |
| Second upload after one row exists | Same as the race outcome above. | R8-1 |
| Requester, other agent, or `ITSM.Ticket.View` user uploads | Refused. No file left on disk. | R8-5 |
| Other company, same ticket id | Not found. No file left on disk. | R8-5 |
| Empty, ZIP, `..` or a slashed name | Same messages as creation. No file outside the root. Ticket stays Resolved. | R8-7, R8-8 |
| Declared length under 20 MB but stream larger | Stream cap rejects and deletes the partial file (`WriteOne`). | R8-8 |
| File selected, then the user posts comment, reassign, approve, or status | Those actions succeed or fail as they do today. The selected file is not saved. | Multipart |
| Upload races a requester close or reopen | Upload sees a non-Resolved status, rolls back, deletes its file. The status change is kept. | R8-3, R8-6 |
| Metadata or audit failure | File deleted. No attachment row. No audit row. Ticket still Resolved. Failure notice shown. | §5 |
| Creation attachments on the same ticket | Still listed, still downloadable, purpose remains `Create`. A failed resolution upload does not delete them. | |
| Download by a user who can open the ticket, and by a user outside the company | Matches the rule in section 6. Cross-company id returns 404. A stricter resolution-file rule is not tested until it is decided. | R8-4 |
| Reopen, then resolve again with a new file | Outcome matches R8-1-RULE (old file kept, replaced in place, or second file refused). The old file’s fate is visible in the list. | R8-6 |
| Upload after Closed, or while In Progress after reopen | Refused. | R8-6, R9 |
| Direct GET of the stored path | Still an IIS check, not an application pass. | |

## 9. Regression risks

- `SaveAfterCreate` must keep rejecting a non-requester. A shared insert helper that drops that check would let an agent attach at create, or a requester attach at resolve.
- `RemoveTicketDirectoryIfEmpty` runs when a batch keeps no file. It deletes the ticket directory only when it has no entries. A failed resolution upload must not delete creation files. UAT must put a creation file in the folder first.
- Multipart form on `TicketDetail` can affect status change, comment, reassign, priority override, approve, and reject. Those posts must still succeed with a file selected and with no file chosen, and must not store the file.
- `rptAttachments` item template is the only creation-file UI. Filtering it to `Create` without rendering `Resolution` hides one side; filtering the other way hides creation files.
- `__doPostBack` on `ddlTargetStatus` must stay the path for every non-resolve action.
- `ChangeStatus` resolution rules (text required, 1000-character cap, R7 clock stop) must stay in the status transaction and must not wait on the file, unless choice (c) is explicitly approved.
- Putting the file name in `NewValue` fails `AddAudit` for legal 201–255 character names and rolls the file back. That is a defect, not a validation success.
- A check-then-act “one file” rule will not hold under two sessions.
- Working-tree R7 SLA and R6 group files are uncommitted. An R8 edit to `TicketDetail`, `TicketDetailService`, or `TicketUpdateService` has to be based on the tree the tester accepts.

## 10. Dependencies and unresolved decisions

Decision IDs are the FreeBuff register plus the decisions this requirement already had. Finding IDs are not reused as decision IDs.

| Id | Kind | Item |
| :--- | :--- | :--- |
| **R8-1-RULE** | Open decision | Hard unique index, or advisory. Replace in place, or insert plus soft-delete. Blocks finding R8-1. |
| **R8-3 choice** | Open decision | Ordering (b) or (c). Not decision UI-1. (a) changes the approved “optional” wording. |
| **R8-4** | Open decision | Whether download of a resolution file is stricter than `CanViewTicket`. List versus download is not one control. |
| **LATE-1** | Open decision | The R9 deadline expression, including null `AutoCloseDue`. It bounds how long a Resolved ticket can still receive a file. It is not finding R8-6. |
| **R8-6** | Open with R8-1-RULE | What happens to the existing resolution file on reopen and on the next resolve. Reopen does not delete it unless R8-1-RULE says so. The earlier “whole Resolved stay, including after reassignment” note is this open interval. |
| **Switch User** | Open decision | Not FreeBuff AUTH-1. Whether an impersonated session may upload. |
| **Dependency R9** | Cross-requirement | Upload refused once status is not Resolved. R9’s job can close a ticket that has no resolution file; that is allowed while the file stays optional. Shared types: `TicketDetail.aspx`, `TicketDetail.aspx.cs`, `TicketDetailService`, `TicketDetailDto`, `TicketAttachmentDto`. |
| **Dependency R3** | Deployment | IIS deny for `~/UploadedFiles/ITSM/` must already cover the new files. No new folder. Pipeline request limit is unverified. |
| **Non-dependency** | R7 clocks | Uploading a file must not call `SlaClockService`. |
| **Dependency R10** | None on the role | Who may upload is `AssigneeCode`, not the ITSM Manager role, unless a later decision says otherwise. |

## 11. Implementation sequence

Do this only after R1–R7 tester acceptance, and only after R8-1-RULE and the R8-3 choice are recorded. R10 does not block the attachment store. The review’s suggested product order is R10, then R8, then R9. The EF migration order is still R8 then R9.

1. Column, check constraint, entity, migration, DBA script. Unique index only after R8-1-RULE. Do not execute.
2. `SaveResolutionFile`, one transaction for row plus audit, `NewValue` = id, file delete on rollback. Leave `SaveAfterCreate` requester-only.
3. DTO purpose and `HasResolutionAttachment`. `rptAttachments` label. Upload command only, with other postbacks ignoring the file.
4. Tests beside `tests/ITSM.AttachmentTests` for validation reuse, the 255-character audit case, requester-only create insert, assignee-only resolution insert, company mismatch, unique-index or advisory race, compensating delete, and “other postback does not save”. No database round-trip unless a later task authorizes one.
5. UAT section 8, including one creation file already on the ticket.

## 12. Explicit out of scope

- Replacing `ResolutionText` with the file. Text stays required.
- Virus scanning, MIME trust, ZIP, and a file-count limit on creation uploads.
- Editing `Web.config`, the site request limit, or IIS as part of this plan.
- Attachments on comments, approval, hold, or cancel.
- Deleting a resolution file, except the compensating delete of a file whose own transaction rolled back, and except whatever R8-1-RULE later says about replace.
- Storing bytes in SQL.
- Restarting or pausing R7 SLA clocks.
- Adding `CompanyId` to the creation `Insert` path.
- Any change while the R1–R7 tester is still on this tree.

## 13. Implementation readiness

**Not ready.**

### Blocking owner decisions

- R8-1-RULE
- R8-3 choice (b or c)
- R8-4 download restriction, if any
- R8-6 file fate across reopen and re-resolve, together with LATE-1
- Switch User on this upload (not AUTH-1)

### Blocking technical corrections

These are specified above and an implementation that omits them is not acceptable. They are not a second copy of the owner decisions.

- R8-1: no check-then-act as the only guard once the rule is hard
- R8-2: `NewValue` is the attachment id; `Detail` holds the name; a too-long detail is visibly shortened and the audit row is still written
- R8-5: resolution write is a separate method with a `CompanyId` predicate; `Insert` stays requester-only
- R8-7 and R8-8: same validation limits; bytes only through `WriteOne`
- Metadata and audit commit or roll back together, and the file is deleted on rollback
- A file posted with any other command is ignored
- `HasResolutionAttachment` comes from `TicketDetailService`

### Accepted documented limitations

- Creation `Insert` still has no `CompanyId` filter
- IIS direct-URL denial and the site request-size limit are unverified (`Web.config` not read)
- A Resolved ticket with no file is valid while the file stays optional
- R1–R7 in the working tree is not an accepted baseline

### Required tests before implementation approval

Section 8 rows for R8-1, R8-2, R8-3, R8-4, R8-5, R8-6, R8-7, R8-8, the multipart non-upload post, and the creation-file regression. Include a 255-character name and a two-session upload.

### R1–R7 tester acceptance

Required before any edit to `TicketDetail`, `TicketDetailService`, `TicketAttachmentService`, or `TicketUpdateService`. The tester’s tree is not the place to apply this plan.
