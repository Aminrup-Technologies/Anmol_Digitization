# Phase F1.3 — Final Pre-Deployment Verification

| | |
| :--- | :--- |
| **Verdict** | **CONDITIONAL – EVIDENCE STILL REQUIRED** |
| **Observed at (UTC)** | `2026-12-04T07:33:26.223Z` |
| **Closes gaps from** | `09-phase-f1-3-independent-post-migration-verification.md` |
| **Branch / HEAD** | `cursor/itsm-phase1b-controlled-uat-consolidated` / `783846816e7c4b8617c743f97be82e576ab73843` |
| **DB identity** | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` |
| **Writes / deploy / IIS change / Git mutation** | **None performed** |

Prior independent verification already **PASS**ed schema, indexes, routing, ticket-routing snap, migmeta/`_bak_*`, and Release DLL hash. This report addresses only the two remaining gaps: approval/audit preservation, and IIS maintenance state.

---

## Task A — Approval and audit preservation

### A.1 Evidence classes (do not conflate)

| Class | Meaning |
| :--- | :--- |
| **Script-level** | Static inspection of apply/rollback SQL: whether any statement *can* modify the table |
| **Before/after DB** | Compare a reliable pre-migration fingerprint to live post-migration state |
| **Corroborating live** | Post-only observations that are consistent with non-modification but cannot alone prove preservation |

### A.2 Script-level inventory

#### Apply — `AnmolDristi/Database/itsm_company_wide_category_routing.sql`

| Target | Statements capable of modifying data/schema | Finding |
| :--- | :--- | :--- |
| `itsm.TicketApprovals` | **None** (zero textual references) | Script cannot modify approvals |
| `itsm.TicketAuditLog` | **None** (zero textual references) | Script cannot modify audits |
| `itsm.Tickets` | SELECT / COUNT / INSERT into `_migmeta_ticket_routing_20261204` only; post-COMMIT compare | **Read + snapshot only** — no UPDATE/DELETE/INSERT into `Tickets` |
| Routing tables | `UPDATE MST_SupportMapping` (CompanyId backfill; deactivate Ids 1/4); ALTER/ADD/CREATE INDEX/FK on Mapping/Group/GroupMapping; `_bak_*` / `_migmeta_*` writes | Expected Phase E work only |

Header non-goal (apply lines 29–33): *No ticket / approval / audit rewrite*.

#### Rollback — `itsm_company_wide_category_routing_ROLLBACK.sql`

| Target | Capable modifiers | Finding |
| :--- | :--- | :--- |
| Approvals / audits | **None** (named only in comments: “NEVER rewritten”) | Rollback does not touch them |
| `itsm.Tickets` | SELECT into temp/`_rb_PhaseE_UatTickets_20261204` holding evidence only | No ticket rewrite |
| Routing tables | DELETE ADDED / UPDATE from `_bak_*` / park into `_rb_*` | Expected rollback scope |

**Rollback was not executed** (no `_rb_*` tables; quoted from report 09).

**Script-level conclusion:** F1.3 apply/rollback contain **no** DML/DDL against `TicketApprovals` or `TicketAuditLog`. This is **script evidence only**, not a before/after PASS.

### A.3 Migration metadata and pre-migration baseline hunt

| Source | Approval fingerprint? | Audit fingerprint? | Result |
| :--- | :---: | :---: | :--- |
| `itsm._migmeta_*_20261204` | No table / columns | No table / columns | Absent |
| `itsm._bak_*_20261204` | Only Mapping/Group/GroupMapping/Member | Same | Absent |
| `08-phase-f2-fresh-reconciliation.md` | Not recorded | Not recorded | Absent |
| `07-phase-f2-pre-cutover-verification.md` | Not recorded | Not recorded | Absent |
| `01-pre-migration-reconciliation.md` / evidence packs | No approval/audit counts matching this cutover | Same | Absent |
| DBA full backup `AnmolDristiDev_04Dec26.bak` | Could contain tables, but **not restored / not queried** by this agent | Same | **Not used as baseline** |

**Reliable pre-migration baseline for approvals/audits: does not exist in repository or migmeta.**

### A.4 Read-only live database checks (corroborating only)

| Check | Observed | Interpretation |
| :--- | :--- | :--- |
| `TicketApprovals` row count | **53** | Post-only; no pre-count to compare |
| `TicketAuditLog` row count | **228** | Post-only; no pre-count to compare |
| Max approval Id / max `ActionedOn` | Id 53 / `2026-12-04 00:25:16` (server local datetime serialized as Z) | Last approval action **before** apply (~12:52 IST) |
| Max audit Id / max `ActionedOn` | Id 228 / `2026-12-04 08:30:38` | Latest audits from morning UAT (~08:25–08:30 local), **before** apply |
| Audits with `ActorCode = N'DBA-CWR-20261204'` | **0** | Apply actor never wrote audit rows |
| Audits with `ActionedOn >= 2026-12-04 12:50` (local apply window) | **0** | No audit activity at/after apply |
| Approvals with `ActionedOn >= 2026-12-04 12:50` | **0** | No approval actions at/after apply |
| Ticket routing snap vs live | 91 rows, **0** divergent | Tickets still preserved (already PASS in report 09) |
| Approval/Audit table schema `MODIFIED_DATE` | Approvals `2026-08-12`; Audit `2026-08-21` | Schema objects not altered by F1.3 |

Latest four audit rows (Ids 225–228) are ordinary UAT create/reassign events by AHO445 / AHO537 / AHO523 / AHS1312 — consistent with the documented morning Corp East session, not with migration.

### A.5 Task A results

| Check | Result | Evidence type |
| :--- | :---: | :--- |
| Apply script modifies `TicketApprovals` | **PASS** (does not) | Script-level |
| Apply script modifies `TicketAuditLog` | **PASS** (does not) | Script-level |
| Rollback script modifies approvals/audits | **PASS** (does not; not executed) | Script-level |
| Before/after preservation of approval rows | **NOT VERIFIED** | **NOT VERIFIABLE** — no reliable pre-migration baseline |
| Before/after preservation of audit rows | **NOT VERIFIED** | **NOT VERIFIABLE** — no reliable pre-migration baseline |
| Corroborating: no post-apply approval/audit activity; no DBA audit actor | Recorded | Corroborating only — **not** elevated to PASS |

**Task A summary:** Script evidence is clean. Actual before/after database preservation of approvals and audits remains **NOT VERIFIABLE**. Per instruction, this is **not** claimed as PASS.

**How an operator could close this gap (optional, not done here):** query counts (and optionally CHECKSUM_AGG/Id ranges) from `AnmolDristiDev_04Dec26.bak` via `RESTORE … WITH FILELISTONLY` / read-only restore to a scratch DB, or accept script+corroboration under an explicit owner waiver. This agent does not invent either.

---

## Task B — IIS maintenance state

### B.1 Requirement

IIS website **`qaqcuat`** and application pool **`qaqcuat`** must **remain stopped** until controlled UAT deployment is authorised.

This agent:

- Did **not** start, stop, recycle, or modify IIS.
- Did **not** remotely probe the UAT IIS host (no authorised IIS evidence channel in this pass).

### B.2 Operator evidence request (required)

Please provide a timestamped capture from the UAT IIS host showing both objects **Stopped**. Suggested read-only commands (operator-run):

```powershell
Import-Module WebAdministration
Get-Website -Name 'qaqcuat' | Select-Object Name, State, PhysicalPath
Get-WebAppPoolState -Name 'qaqcuat'
Get-Date -Format 'o'
```

Or IIS Manager screenshots of site `qaqcuat` and pool `qaqcuat` in **Stopped** state, with visible clock/hostname.

Paste or attach the output to the cutover record. Until then, IIS state is **NOT VERIFIED**.

### B.3 Task B result

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Website `qaqcuat` is Stopped | **NOT VERIFIED** | Awaiting DBA/operator evidence |
| App pool `qaqcuat` is Stopped | **NOT VERIFIED** | Awaiting DBA/operator evidence |
| Agent did not alter IIS | **PASS** | No IIS commands executed this pass |

---

## Carried-forward checks (quoted from report 09; not re-litigated)

| Area | Prior result | Re-touch this pass |
| :--- | :---: | :--- |
| Schema / indexes / routing data | **PASS** | Not re-run (unchanged gap set) |
| Ticket routing snap preservation | **PASS** | Reconfirmed 0 divergent |
| `_bak_*` / `_migmeta_*` completeness | **PASS** | Objects still present (listed in 09) |
| Release DLL SHA-256 `14BF69C3…611D987D5D` | **PASS** | Not re-hashed this pass; prior evidence stands |
| EF CompanyWide history absent | **PASS** | Not re-run |

---

## Working-tree / process controls

| Control | Result |
| :--- | :---: |
| No SQL writes / DDL / apply / rollback / cleanup | **PASS** |
| No deploy / Web.config / app change | **PASS** |
| No Git stage/commit/push/reset/clean/stash | **PASS** |
| Existing WT (incl. `Web.config`, F1.3 SQL) preserved | **PASS** |
| No production access | **PASS** |
| New report only (`10-…`); did not overwrite `09-…` | **PASS** |

---

## Final recommendation

### CONDITIONAL – EVIDENCE STILL REQUIRED

**Not** “GO FOR CONTROLLED UAT DEPLOYMENT”:

1. Approval/audit **before/after** preservation is **NOT VERIFIABLE** (no pre-migration fingerprint). Script-level non-modification and post-apply quiet window are corroborating only.
2. IIS `qaqcuat` site/pool stop state is **NOT VERIFIED** until the operator supplies evidence.

**Not** “NO-GO – BLOCKING DEFECT”: no live defect was found in schema, routing, ticket snap, or script scope; gaps are **evidence gaps**, not observed corruption.

**To reach GO**, owner must either:

1. Supply before/after approval+audit proof from the pre-apply backup (or an owner-signed waiver accepting script+corroboration), **and**
2. File Stopped-state evidence for IIS site and pool `qaqcuat`,

then re-issue a short GO addendum. Deployment remains **unauthorised** until that evidence exists.
