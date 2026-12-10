# Package identity — ITSM LIVE Admin AHO445

**Status:** NOT_APPROVED_FOR_EXECUTION

| Field | Value |
| --- | --- |
| Package path | `Database/Deployments/ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED/` |
| Authoring branch | `docs/itsm-live-remediation-into-primary` |
| Authoring HEAD | `4e4846f8fd673916a90be6fd3bdd707d55abab80` |
| Target (when authorized) | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` / CompanyId **1094** |
| Administrator | EmployeeCode **AHO445** → RoleKey **ITSMAdmin** (sole holder) |
| Reference accepted package | `ITSM_LIVE_RBAC_ONLY_NOT_APPROVED/` (untouched) |
| Reference aggregate (quoted) | `F354D50279464374F7F5584529FAFE8B7234BB000943B057EE710E80F2CAE289` |
| Revision | FreeBuff M-1…M-5 + L-1 closure (2026-12-10) |

## Non-mixing controls

1. This directory is a **separate** package identity from the accepted RBAC-only package.  
2. Admin-only: `ITSMAdmin` + 12 keys + AHO445 assignment only.  
3. Does **not** create `ITSM_Agent` or `ITSM_Manager`.  
4. Does **not** seed operational ITSM configuration.  
5. Post-apply UI verification requires **M-5** (`00_ops_prerequisites.md`).
