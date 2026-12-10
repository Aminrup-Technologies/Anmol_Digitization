# Deployment Order — ITSM LIVE FINAL Package

**NOT APPROVED FOR EXECUTION**

Authoritative residual sequence for the approved LIVE target after partial manual schema apply. Redundant full recreations from V1/V2 are removed from the execution path; V1/V2/DELTA packages remain on disk unchanged as source evidence.

```
01_PREFLIGHT.sql                              (read-only)
    │
    ├─► 02_R6_SupportGroups_FINAL.sql         Tickets FK + IX only
    ├─► 03_R8_ResolutionAttachment_FINAL.sql  AttachmentPurpose + DF/CK/UX
    ├─► 04_R7_SlaMetricSeeds_FINAL.sql        Response/Resolution metrics only
    └─► 05_PhaseE_SupportMapping_FINAL.sql    MST_SupportMapping only
            │
            ▼
    06_MigrationHistory_FINAL.sql             ONLY after 02–05 post-checks PASS
            │
            ▼
    07_RBAC_CreateRoles_FINAL.sql
    08_RBAC_RegisterPermissions_FINAL.sql
    09_RBAC_GrantRolePermissions_FINAL.sql
            │
            ▼
    10_AgentAssignment_Inventory_FINAL.sql    inventory; no UserRole by default
            │
            ▼
    21–27 seed TEMPLATES                      blocked until owner values
            │
            ▼
    90_POSTFLIGHT.sql                         structural vs operational report
```

## Confirmation model

Each apply stage defaults `@ConfirmApply = 0`. History has a separate confirmation after schema verification. Agent UserRole grants require a separate `@ConfirmUserRoleGrants = 0` default.

## Source package references (not executed by this sequence)

| Package | Role |
|---|---|
| `ITSM_LIVE_NOT_APPROVED_20261209` | V1 — historical; do not execute |
| `ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209` | V2 full guarded package — superseded for residual LIVE |
| `ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED` | Delta residual baseline this FINAL consolidates |

## Postconditions

`90_POSTFLIGHT.sql` must fail structural checks if residual schema/history/RBAC/metrics are incomplete. Operational BLOCKED is expected until owner seeds and agents exist — that is not structural success.
