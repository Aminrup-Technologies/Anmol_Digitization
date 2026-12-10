# UAT DB Verification — Read-Only (2026-12-04 15:35)

| Field | Value |
|---|---|
| Access | MCP `user-AnmolDristi-UAT-Reader` (read-only) |
| Database | `AnmolDristiDev` (owner-authorized UAT DB for prior smoke) |
| Writes | None |
| Schema / migration apply | Not executed |

## Smoke tickets (must remain untouched)

Query (read-only):

```sql
SELECT TicketNumber, RequestTypeId, StatusId, CompanyId, BranchId,
       AssigneeCode, SupportGroupId, RequesterCode
FROM AnmolDristiDev.itsm.Tickets
WHERE TicketNumber IN (N'IR26120012', N'SR26120008');
```

| TicketNumber | RequestTypeId | StatusId | CompanyId | BranchId | AssigneeCode | SupportGroupId | RequesterCode |
|---|---|---|---|---|---|---|---|
| IR26120012 | 1 | 1 | 1094 | 6 | AHS1767 | null | AHO445 |
| SR26120008 | 2 | 2 | 1094 | 6 | null | 1 | AHO445 |

Match vs prior smoke report: **Yes** (routing and tenant fields unchanged).

## Orphan-unassigned count (historical set)

```sql
SELECT COUNT_BIG(1) AS OrphanUnassignedCount
FROM AnmolDristiDev.itsm.Tickets
WHERE AssigneeCode IS NULL AND SupportGroupId IS NULL;
```

| OrphanUnassignedCount |
|---|
| 32 |

Expected historical count **32** — **unchanged**.

## Migration history (context for DEF-001)

```sql
SELECT TOP 5 MigrationId
FROM AnmolDristiDev.itsm.__MigrationHistory
ORDER BY MigrationId DESC;
```

Latest row remains `202611271610000_AddResolutionAttachmentPurpose` (no Phase E EF migration row). Consistent with prior diagnostic: T-SQL Phase E applied; EF history model blob not Phase E. Remediation path is initializer disable, not fabricated history inserts.

## Appsuat functional DB checks for new UAT tickets

**NOT PERFORMED** — no new appsuat tickets created (deploy gate blocked).

## Limitations

- Live IIS appsuat DLL hash not readable from this host.
- TicketAuditLog re-scan for smoke tickets not re-run this pack (prior smoke already recorded audits; no new mutations authorized).
