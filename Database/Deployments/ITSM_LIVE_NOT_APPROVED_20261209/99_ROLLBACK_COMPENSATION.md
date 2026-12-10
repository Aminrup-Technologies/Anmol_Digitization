# Rollback / compensation — NOT APPROVED FOR EXECUTION

LIVE currently has **empty** ITSM operational data (0 tickets/mappings). Compensation is primarily **drop newly created ITSM objects** in reverse order — only if no dependent production data was introduced after apply.

## Do not

- Silently delete or pick survivors among duplicate `MST_SupportMapping` rows (none exist pre-apply).
- Drop unrelated `dbo.Role` / `Permission` / `RolePermission` / `UserRole` for Claims/VMS/Quality.
- Run `itsm_company_wide_category_routing_ROLLBACK.sql` (UAT-targeted).

## Reverse order (manual DBA; authorize each step)

1. **UserRole** — revoke only owner-authorized `ITSM_Agent`/`ITSMAdmin` grants created in this window (audit first).  
2. **RolePermission** — delete grants for RoleKeys `ITSM_Agent`/`ITSMAdmin` only.  
3. **Permission** — delete only keys created by this package (ITSM* / UI.ITSM*).  
4. **Role** — delete RoleKeys `ITSM_Agent`/`ITSMAdmin` only if no remaining UserRole rows.  
5. **History** — delete MigrationId rows added by `06_*` if present.  
6. **Phase E** — drop Phase E unique indexes; restore BranchId NOT NULL only if no NULL BranchId rows; drop IsCompanyDefault / SupportMapping.CompanyId / GroupMapping.ItemId columns (high risk — prefer restore from backup).  
7. **R8** — drop UX + CK + AttachmentPurpose column.  
8. **R7** — drop SLA tables in FK-safe order (mirror EF Down).  
9. **R6** — drop Tickets.SupportGroupId FK/index/column; drop GroupMapping/Member/SupportGroup.

## Preferred compensation

Restore database from **pre-change full backup** taken immediately before step 02. That is the only complete rollback for Express LIVE without inventing reverse DDL.

## Required authorizations

- DBA: backup + maintenance window  
- Owner: confirm no ITSM tickets/mappings created after apply before destructive reverse  
- Security: approve Role/UserRole revocation scope
