# ITSM LIVE Remediation V2 — NOT APPROVED FOR EXECUTION

| Field | Value |
|---|---|
| Package | `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209/` |
| Worktree | `Anmol_Digitization_itsm_project_remediation` |
| Branch | `release/itsm-project-remediation` |
| Original package (unchanged) | `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` |
| Target | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` |
| Tenant | CompanyId **1094** |
| Mode | Package authoring only — **no LIVE DDL/DML**, no deploy, no commit/push |

## What V2 corrects

See `00_FREEBUFF_FINDING_MAP.md` and `TECHNICAL_REPORT.md`.

## Authority

- DDL authority on LIVE: **this DBA package only** (not EF `Update-Database` for the same MigrationIds).
- Original V1 package is preserved for audit; **do not execute V1**.
- Every `.sql` / seed template is **NOT APPROVED FOR EXECUTION** until CAB/owner authorization.

## Preferred recovery

Full database restore from the pre-change backup. See `99_ROLLBACK_COMPENSATION.md` — no incomplete executable rollback is provided.

## Proposed offline validation (not executed)

If a disposable restored copy of LIVE is available, validate V2 there in a separate exercise. Do **not** run against LIVE from this package authoring task.
