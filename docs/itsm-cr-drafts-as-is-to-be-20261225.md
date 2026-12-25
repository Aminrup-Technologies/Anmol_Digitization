# ITSM Change Request Drafts: As-Is and To-Be

| | |
| :--- | :--- |
| **When** | 25 December 2026 |
| **Branch** | Working tree on `Q3_Oct26_Dec26_AILWorks_AminrupSupport`. Not committed. |
| **Status** | Implemented and built. Rule and attachment unit tests pass. **Runtime verification on UAT is recorded in section 7 only for what was observed.** Not deployed to LIVE. |
| **Database script** | `Database/Deployments/ITSM_CrDrafts_Schema_20261225.sql` (rollback: `ITSM_CrDrafts_Rollback_20261225.sql`). Run by the requester, never by the agent. |
| **Related decisions** | WHO-1 and QUEUE-1 in `docs/itsm-r8-r10-owner-decision-register.md` are **unchanged**. A draft is not a ticket and takes no part in routing or approval. |

## 1. Requirement

The IT Team members who raise Change Requests (CR) want to keep a CR drafted, and submit only the finalized ones, as the requirement or the schedule dictates.

## 2. As-Is

- A CR is created through the same Create Ticket form as an IR or SR. Only an active Company-Wide IT Team member or the Global IT Head is offered the CR type (`TicketMasterDataService.GetRequestTypes`, `CompanyItTeamAccess.ChangeRequestBlockReason`).
- `TicketService.CreateTicket` does everything in one step: it takes the ticket number, plans routing, seeds the approver rows, sets the status, writes the audit row, starts the SLA clock and queues the approval mail.
- Nothing can hold a half-finished CR. The form is lost on leaving it, and a ticket that was submitted too early gets a number, an approver mail and a running SLA clock.

## 3. To-Be

### 3.1 Decisions (given by the requester in the design session, not entered in the owner decision register)

| Question | Decision |
| :--- | :--- |
| How is a draft stored? | A **separate table**. A draft is not a ticket until it is submitted. |
| Who sees a draft? | **Only the person who saved it.** |
| When is the CR number assigned? | **Only on submit.** No gaps, nothing consumed by an abandoned draft. |
| Attachments? | **Drafts keep attachments.** |
| Schedule? | An optional **planned submit date**, shown on the draft list with overdue highlighted. |

### 3.2 Behaviour

- **Who**: the same people who may raise a CR. The check is `CompanyItTeamAccess.ChangeRequestBlockReason`, evaluated on every page load and save. No new permission is added, so no RBAC script is needed.
- **Create Ticket form**: when the CR type is selected, a **Save as Draft** button and a **Planned submit date** field appear. Nothing else on the form changes for IR and SR, or for anyone who is not eligible.
- **Save as Draft** needs the CR type and a title. Category, impact, urgency, branch, description and files are optional. Saving redirects to **My CR Drafts**.
- **My CR Drafts** (`ITSM/UI/CrDrafts.aspx`): the owner's drafts, dated first (earliest first), then undated. Columns: title, category, impact and urgency, planned submit date with a due label (`Due today`, `In 3 days`, `Overdue by 2 days`), file count, last saved. Actions: **Open / Submit** and **Delete** (with confirmation). Links to it are on the Create Ticket form and the Ticket Queue, for eligible users only.
- **Open / Submit**: `CreateTicket.aspx?draft={id}` fills the form from the draft, lists saved files with a tick to remove, and shows a banner. **Create Ticket** submits it. **Save as Draft** updates it. **Cancel** leaves the form and the draft stays as saved.
- **Submit runs the unchanged `TicketService.CreateTicket`.** Every gate runs at that moment on the then-current data: CR eligibility, hierarchy, request-type availability, branch routing, approver seeding. A draft can never skip a gate that a direct submit would apply. The draft is deleted only after the ticket exists.
- **Files**: stored under `UploadedFiles/ITSM/drafts/{draftId}/`. On submit they are moved to `UploadedFiles/ITSM/{ticketId}/` and recorded as the ticket's Create attachments in the same database write that deletes the draft. A file that cannot be moved is reported on the ticket page and never blocks the ticket.
- **Duplicate protection**: submit first re-reads the draft for this owner. If it is already gone (another tab submitted it) the form says so and creates nothing.

### 3.3 What a draft does not do

- No ticket number, no `StatusId`, no approval rows, no SLA clock, no queue entry, no count in a report, no mail.
- No audit row on the draft itself. The ticket's audit trail starts when the ticket is created.
- No reminder mail for the planned submit date. The date is shown and highlighted on the list only.
- No sidebar menu entry. The menu is permission-driven (`Dristi.Master`); reaching the list is by the new buttons. Adding a menu entry is a separate RBAC change.
- A draft is not shared, handed over or visible to an administrator. If the owner leaves, the draft stays unreachable. Tell the owner to delete or submit before a role change.

## 4. Data changes

`ITSM_CrDrafts_Schema_20261225.sql` creates two tables and four indexes and touches no existing object:

| Table | Purpose |
| :--- | :--- |
| `itsm.TicketDrafts` | One row per draft. Nullable selections, `PlannedSubmitDate date`, FKs to the ITSM masters and `dbo.MST_Branch`. |
| `itsm.TicketDraftAttachments` | File metadata per draft. |

The script is idempotent, runs in one transaction and refuses any database other than `AnmolDristi` or `AnmolDristiDev`. The rollback refuses while any draft exists.

**Order of deployment**: run the script, then publish the build. If the build goes first, the new pages and buttons stay hidden (`CrDraftService.IsInstalled`) and nothing else changes.

## 5. Code changes

| File | Change |
| :--- | :--- |
| `ITSM/BLL/CrDraftRules.cs` (new) | Pure rules: save validation, planned-date rule, due labels, list order. |
| `ITSM/BLL/CrDraftService.cs` (new) | Save, get, list, delete, add and remove files, complete submit. Every call is owner-scoped. |
| `ITSM/DAL/Entities/TicketDraft.cs` (new), `ItsmDbContext.cs` | Entities and two `DbSet`s. |
| `ITSM/BLL/AttachmentUploadService.cs` | `SaveFiles` now delegates to a folder-based core. New `SaveDraftFiles`, `DraftFolder`, `MoveStoredFile`, `RemoveFolderIfEmpty`. Ticket behaviour is unchanged. |
| `ITSM/UI/CreateTicket.aspx(.cs/.designer.cs)` | Draft tools, `btnSaveDraft_Click`, open-a-draft, submit follow-up. |
| `ITSM/UI/CrDrafts.aspx(.cs/.designer.cs)` (new) | My CR Drafts. |
| `ITSM/UI/TicketList.aspx(.cs)` | "My CR Drafts" button for eligible users. |
| `tests/ITSM.ApprovalRulesTests`, `tests/ITSM.AttachmentTests` | Rule tests and draft-file tests. |

## 6. Checks

| Check | Result |
| :--- | :--- |
| `ItsmApprovalRulesTests.exe` | Passed, including 17 new `CrDraftRules` checks. |
| `ItsmAttachmentTests.exe` | Passed, including 11 new draft-file checks and all existing ticket-file checks. |
| MSBuild of `AnmolDristi.csproj` | Succeeded. |

## 7. UAT run record

Filled in only with what was observed. Nothing is carried over from earlier records.

**Environment:** UAT database `AnmolDristiDev`; local IIS Express package `D:\Temp\LocalUAT_20261225_0825` built from the working tree (uncommitted). The schema script was run by the database owner on UAT, completing 2026-12-25 08:21 +05:30. LIVE was not touched. Signed in as AHO445 (Company-Wide IT Team); Switch User was used for the peer and non-eligible checks.

**Observed PASS (browser, UAT):**

- Save as Draft and the planned date appear only after the Change Request type is selected.
- A blank title is refused in the browser. A past planned date is refused by the server.
- Save with two valid files plus one `.exe`: the `.exe` was refused with a notice, the draft was saved with the valid files, and no ticket was created.
- Opening a draft restores every field and the stored files, and shows the draft banner.
- Editing a draft and ticking a file for removal removes the row and the file on disk.
- Submitting a draft created ticket 175, moved the file to the ticket folder, recorded it as an attachment, and deleted the draft and its draft-folder entry.
- A draft with only some fields filled saves without error.
- Deleting a draft through the confirm dialog removes the rows and the files (draft #3 cleaned up at the end of the run; 0 drafts, 0 draft files remain).
- Peer privacy: signed in as AHO539 (also IT Team), `CreateTicket.aspx?draft=<AHO445 draft>` shows "That draft was not found" with empty fields; AHO539's `CrDrafts.aspx` lists 0 drafts.
- Tampered submit: as AHO539, with the hidden draft id set to AHO445's draft, Create Ticket showed "That draft was not found" and created no ticket (max ticket id stayed 175; the draft stayed with its owner).
- Non-eligible user (AHO210): Create Ticket offers only IR and SR, with no Save as Draft control, planned date or My CR Drafts link; Ticket List shows no My CR Drafts link; `CrDrafts.aspx` shows "Only the Company IT Team or the Global IT Head can keep Change Request drafts."

- Button styling (observed on UAT after the final build): Save as Draft is solid amber with an icon; My CR Drafts is amber-outlined on Create Ticket and Ticket List. Save as Draft still posts and saves after it became a link button (draft #4 saved, then deleted).

**LIVE database:** the schema script was reported as executed on `AnmolDristi` by the database owner (quoted record, not observed by the agent). A read-only check afterwards found `itsm.TicketDrafts`, `itsm.TicketDraftAttachments` and 8 foreign keys on the two tables. No LIVE data was read or written beyond that metadata query.

**Defect found and fixed during the run:** the first submit-from-draft created the ticket but left the draft and its file, with the notice "It stayed on the draft because it could not be attached." Cause: Entity Framework had no mapped relationship between `TicketDraftAttachment` and `TicketDraft`, so it could delete the draft before its attachment rows. Fix: a `Draft` navigation property with `[ForeignKey("DraftId")]`. After republishing, the re-test (ticket 175) passed.

**Finding (by design):** a draft can be saved with a category the Change Request type does not allow (for example Network / VPN), because eligibility and taxonomy gates run only at submit. Submitting such a draft is refused with "The selected taxonomy is not available for this request type." and no ticket is created. The draft remains editable.

**Not observed / limitations:**

- No automated test covers `CrDraftService` against a database.
- The UI path for an `.exe` attached at submit time (as opposed to at save time) was not exercised; the file-handling unit tests cover the move and refusal logic.
- Not run on LIVE. Nothing is committed, tagged or published.
- UAT test data left behind: tickets 174 and 175 (Pending Approval, requester AHO540).

## 8. Known limits and open points

- Drafts are not covered by an automated database test. `CrDraftService` needs a database; the pure rules and the file handling are tested.
- The ticket page reports a file that could not be moved, but it cannot recover it.
- If the process dies between ticket creation and the draft clean-up, the draft is still listed. Submitting it again would create a second ticket. The owner should check the Ticket Queue first. A hard guard (a `SubmittedTicketId` column) was left out to keep the schema minimal and can be added.
- Impact and urgency choices on a draft are not re-validated on save, only on submit.
