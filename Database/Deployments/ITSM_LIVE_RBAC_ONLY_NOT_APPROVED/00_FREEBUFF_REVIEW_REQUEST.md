# FreeBuff review request — ITSM LIVE RBAC-only condition closure

**Request type:** Independent read-only re-review  
**Package:** `Database/Deployments/ITSM_LIVE_RBAC_ONLY_NOT_APPROVED/`  
**Prior context:** LIVE RBAC Deployment Preparation Report + FreeBuff ACCEPT WITH CONDITIONS (F-02, F-03, IsSystem)  
**Authoring HEAD:** `4e4846f8fd673916a90be6fd3bdd707d55abab80` (`docs/itsm-live-remediation-into-primary`)  
**FINAL package:** unmodified (do not re-hash FINAL for this delta)

## Ask

Please verify that F-02 and F-03 are closed in this snapshot, that OD-RBAC-01 records `IsSystem = 0` without changing it, and that the regenerated manifest (entry count, per-file hashes, aggregate SHA256) is complete and reproducible. No LIVE SQL. No execution approval implied.

## Conditions claimed closed

| ID | Claim |
| --- | --- |
| **F-02** | `09` and `90` assert Agent total grants = 5 and Admin total grants = 12; unexpected grants fail structural |
| **F-03** | `09` refuses missing or `IsObsolete = 1` permission targets before grant; independent of `08` |

## Condition recorded, not closed by code change

| ID | Claim |
| --- | --- |
| **OD-RBAC-01** | `IsSystem` remains `0`; owner must approve `0` or authorize a revised package |

## Focus files

- `07_RBAC_CreateRoles_FINAL.sql`
- `08_RBAC_RegisterPermissions_FINAL.sql`
- `09_RBAC_GrantRolePermissions_FINAL.sql`
- `90_POSTFLIGHT.sql` (RBAC block)
- `00_SHA256_MANIFEST.txt`
- `00_OWNER_DECISIONS.md`
- `00_usp_CreateRole_READONLY_INSPECTION.sql` (prepared only; not executed)

## Out of scope for this review

Schema stages 02–06, seeds 21–27, UserRole/`10`, LIVE/UAT execution, commits.

## Integrity claim to verify independently

Recompute every body hash and the aggregate using the recipe in `00_SHA256_MANIFEST.txt` (`Array.Sort` + `StringComparer.Ordinal`, forward-slash paths, `path+LF` then bytes). Reject if any listed hash mismatches disk, if any package file is unmanifested, or if the aggregate differs from the value in the preparation stop report for this snapshot.

## Suggested verdict vocabulary

`ACCEPT` / `ACCEPT WITH CONDITIONS` / `REJECT` — LIVE cutover remains separately gated.
