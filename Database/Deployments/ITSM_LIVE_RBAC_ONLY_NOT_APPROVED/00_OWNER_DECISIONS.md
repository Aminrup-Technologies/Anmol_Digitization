# Owner decisions — ITSM LIVE RBAC-only package

**Package:** `Database/Deployments/ITSM_LIVE_RBAC_ONLY_NOT_APPROVED/`  
**Status:** NOT APPROVED FOR EXECUTION  
**Baseline copied from:** `ITSM_LIVE_FINAL_NOT_APPROVED` at primary import HEAD `4e4846f8fd673916a90be6fd3bdd707d55abab80` (package content sourced from FINAL files whose hashes matched the FINAL manifest before RBAC edits)

---

## OD-RBAC-01 — `IsSystem` value for ITSM roles

| Field | Value |
| --- | --- |
| Decision ID | **OD-RBAC-01** |
| Subject | `dbo.usp_CreateRole` `@IsSystem` for `ITSM_Agent`, `ITSMAdmin` (and optional `ITSM_Manager`) |
| Current package value | **`0` (false)** |
| Changed in this snapshot? | **No** — value intentionally left as authored in FINAL |
| Why recorded | FreeBuff condition: do not change `IsSystem` without approval; decision must be explicit |
| Owner required | IT Application Owner / Security (role catalog owner) |
| Blocking? | **Yes for LIVE apply** until owner confirms `0` is accepted **or** authorizes a revised package with `1` |

### Decision text for owner

> Confirm whether ITSM roles created by stage `07` must be marked `IsSystem = 0` (current package) or `IsSystem = 1`. Until confirmed, stage `07` retains `@IsSystem = 0` and must not be edited for this flag.

### Supporting inspection (not executed)

`00_usp_CreateRole_READONLY_INSPECTION.sql` — read-only definition/parameter capture. Requires separate authorization before any LIVE run.

---

## Other decisions carried forward (not reopened here)

| ID | Topic | Package posture |
| --- | --- | --- |
| WHO-1 Option A | `ITSM_Manager` not created / no approval grants | `@CreateManager = 0`; unchanged |
| UserRole / agents | No employee assignment in this package | Unchanged |
| Operational seeds | Out of scope | Unchanged |
