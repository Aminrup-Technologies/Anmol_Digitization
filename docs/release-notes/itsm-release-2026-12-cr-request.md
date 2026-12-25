# ITSM December 2026 release notes: Change Request entry

This page is laid out to be copied into a Change Request on Create Ticket:
a **Title**, a **Description**, and an **optional attachment**. Both fields are
plain text boxes, so the blocks below use no Markdown.

Source of the content: the Git history of `AnmolDristi/ITSM` (and the files that
shipped with it) from 2026-12-01 to 2026-12-25, taken from commit subjects.
Whether each item reached LIVE was **not** checked per item. The owner confirms
that before submitting. Only the approval re-trigger and CR drafts are known to
be in a LIVE package (2026-12-24 and 2026-12-25).

## 1. Title (limit 200 characters; this one is 117)

```
ITSM December 2026 release: CR drafts, approval re-trigger, branch routing, lifecycle queue, TAT, notification matrix
```

## 2. Description (paste as is)

```
Release notes for the ITSM changes introduced in December 2026 (1 Dec to 25 Dec). Detailed list is in the attached file ITSM_Release_Notes_2026-12.txt.

TICKET CREATION AND ROUTING
- CR Drafts: IT Team members can keep Change Requests as private drafts, with files and an optional planned submit date; the CR number is assigned on submit.
- Global IT Head can raise a Change Request, approved by the Reporting Manager.
- Branch routing layer: branch mappings are checked before company-wide mappings.
- Routing Dry Run: read-only preview of where a ticket will route.
- Company-wide routing (Phase E).
- Each request type keeps its own category/item catalog; only the taxonomy valid for the request type is listed; hidden request types stay off Create Ticket.
- Change Requests are limited to Company-Wide IT Team members.

APPROVALS AND WORKFLOW
- Admin re-trigger of a ticket approval workflow; approval history ordered by step.
- Approval seeding rules, pending selection and impersonation rules.
- Automatic closure of Resolved tickets after 72 hours; manual 72 Hours Closure for the ITSM Admin; resolution notes.
- Agent eligibility and queue access rules.

QUEUE AND TICKET DETAIL
- Ticket queue by lifecycle stage with per-stage counts; Refresh button, Sl No column, sort icons; sort and filter by request type.
- Assignee and Requester details open from the ticket cards; fixed-width Detail column with Read more in the audit trail.
- Assignees can change category, impact and urgency.
- Multiple resolution files and zip download until the ticket is closed.
- Single ITSM modal replaces browser alert, confirm and prompt boxes; shared processing spinner.
- Everyone on a ticket can read the conversation.

SLA / TAT
- TAT clocks (R6/R7), closure and resolution TAT, hours already used on each clock, who acted and time since the previous step.

SHARING AND NOTIFICATIONS
- Shareable ticket sheet with TAT clocks and a share audit.
- Notices go to a Test or Live mailbox; queued mail is shown on the ticket.
- Notification on/off matrix per company and request type; independent choice of resend recipients.

OTHER
- Mobile responsiveness.
- Employee Picker on View Users and Switch User.

DATABASE: itsm.TicketDrafts and itsm.TicketDraftAttachments (script ITSM_CrDrafts_Schema_20261225.sql) are required for CR Drafts; the feature stays hidden until the script is run.
```

## 3. Attachment (optional)

Attach `ITSM_Release_Notes_2026-12.txt` (same folder as this page). The
allowed attachment types are `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.txt`
and `.csv`, up to 20 MB per file, so a `.txt` file attaches as is. Convert it to
`.pdf` or `.docx` if you prefer.

## 4. Keeping it up to date

- The `.txt` file is the detail; the Description above is its summary. Edit the
  `.txt` first, then the summary.
- For the next month, copy both files, rename them with the new month
  (`..._2027-01`), and rebuild the list from
  `git log --since=<first of month> --no-merges -- AnmolDristi/ITSM`.
- Before submitting, remove any line whose item is not yet in LIVE, or mark it
  "UAT only".
