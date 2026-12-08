# Supplementary tester observations — requirement-question matrix

| Field | Value |
|---|---|
| Source report | `C:\Users\ANMOL\Downloads\4-12-26UATITSM.docx` (outside Git) |
| Prepared | 2026-12-05 Stage 2A |
| Relation to UAT-01–16 | **Supplementary only — not merged** into formal checklist cases |
| Implementation / requirements | **Not changed** by this document |

## Tickets (remain out of UAT-01–16)

| Ticket | Tester observation (from report extract) |
|---|---|
| **SR26120011** | Dual approval (L1 + IT admin); Group Admin Take ownership → In Progress; resolve with **resolution attachment**; requester sees Resolved and **Reopen**; reopened ticket returns to Group Admin |
| **SR26120012** | Agent My Queue; reassign to **AHO085**; resolved by reassigned agent |
| **SR26120013** | L1 rejects; user sees Rejected |
| **IR26120015** | Routes to Group Admin; Admin solves |
| **IR26120017** | On Hold — required field given; remained on same page (validation behaviour) |

## Requirement-question matrix

| # | Topic | Open question for owner / BA | Why it matters | Formal UAT-01–16 overlap? |
|---|---|---|---|---|
| 1 | **Reopening ownership rule** | After requester Reopen from Resolved, must the ticket return to the **resolving Group Admin / prior assignee**, the **support group queue**, or another actor? Is Reopen in Phase E acceptance scope? | SR26120011 asserts reopen lands with Group Admin who solved it | Not covered by UAT-13 (Close only); no Reopen case in formal suite |
| 2 | **AHO085 reassignment eligibility and group ownership** | Is AHO085 an eligible same-company reassignment target for the ticket’s support group / company? Must reassign preserve SupportGroupId? Does My Queue visibility imply group membership? | SR26120012 used AHO085 (formal UAT-11 used S522) | Related theme to UAT-11; **different ticket/actors** — do not auto-map as UAT-11 PASS duplicate |
| 3 | **Resolution attachment behavior and access** | When is resolution-file upload required vs optional? Who can upload/view (resolver only, requester, Group Admin)? Retention and audit of attachment? | SR26120011 notes attachment option on Group Admin resolve | Not in UAT-13 resolution-text-only path |
| 4 | **On Hold valid reasons, audit and SLA** | What hold reasons are valid (Requester / Vendor / Internal or other)? Is reason mandatory? What StatusChange/audit Detail is required? How do Closure/Resolution SLA clocks behave On Hold vs resume? | IR26120017: On Hold with required field — stayed on page | **No** formal On Hold UAT ID in UAT-01–16 |

## Disposition guidance

| Action | Authorized in Stage 2A? |
|---|---|
| Record questions for owner | **Yes** (this file) |
| Fold tickets into UAT-01–16 | **No** |
| Change product requirements or code | **No** |
| Declare PASS/FAIL for these tickets against Phase E formal suite | **No** — pending separate scope decision |
