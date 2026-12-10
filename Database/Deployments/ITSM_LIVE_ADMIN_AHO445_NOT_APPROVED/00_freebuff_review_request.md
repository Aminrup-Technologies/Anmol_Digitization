# FreeBuff review request — Admin AHO445 (M-1…M-5 / L-1 closure)

**Request type:** Independent read-only re-review  
**Package:** `Database/Deployments/ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED/`  
**Authoring HEAD:** `4e4846f8fd673916a90be6fd3bdd707d55abab80`  
**Accepted reference (untouched):** `ITSM_LIVE_RBAC_ONLY_NOT_APPROVED` aggregate `F354D502…E289`  
**Mode:** No LIVE/UAT SQL. No execution approval implied.  
**Status:** NOT_APPROVED_FOR_EXECUTION

## Ask

Confirm MEDIUM findings **M-1…M-5** and LOW **L-1** are closed in this snapshot. Re-verify permission coverage, Admin-only scope, tenant isolation, UserRole safety, manifest integrity.

## Claimed closures

| ID | Where to verify |
| --- | --- |
| **M-1** | `01`/`05`/`06` — Active+1094 exact-1; cross-company EmployeeCode refuse |
| **M-2** | `02` post-create `IsSystem=0`; `01`/`05`/`06` refuse ≠ 0; no silent UPDATE |
| **M-3** | `01` unexpected/obsolete Admin grant refuse before Stage 04 |
| **M-4** | `01`/`05`/`06` other holders → refuse; no DELETE of others’ UserRole |
| **M-5** | `00_ops_prerequisites.md` — pool recycle + re-login + UI verify |
| **L-1** | `06` GRANT audit present / package-missing FAIL / pre-existing-missing CONDITION |

## Integrity

Recompute every body hash and the aggregate using `00_sha256_manifest.txt` recipe. Reject on mismatch or unmanifested files. Compare claimed aggregate in the preparation stop report.

## Suggested verdict vocabulary

`ACCEPT` / `ACCEPT WITH CONDITIONS` / `REJECT`
