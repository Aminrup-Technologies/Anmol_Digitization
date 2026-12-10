# Rollback / compensation — NOT APPROVED FOR EXECUTION

## Preferred recovery

Restore `AnmolDristi` from the **full backup taken immediately before stage 02**.  
That is the only complete recovery strategy for Express LIVE.

## Explicit non-delivery

This V2 package does **not** provide an incomplete executable rollback script.  
Do not run `itsm_company_wide_category_routing_ROLLBACK.sql` (UAT-targeted).

## Manual compensation notes (informational only — not an executable runbook)

If restore is impossible and no production ITSM tickets/mappings were created after apply, a DBA may craft reverse steps under separate authorization. High-risk items:

- Phase E nullability / unique indexes / CompanyId NOT NULL  
- Dropping R7 SLA tables in FK-safe order  
- Removing only ITSM Role/Permission/RolePermission rows created by this package  

Never silently delete or deactivate mapping survivors. Never revoke unrelated Claims/VMS/Quality RBAC.
