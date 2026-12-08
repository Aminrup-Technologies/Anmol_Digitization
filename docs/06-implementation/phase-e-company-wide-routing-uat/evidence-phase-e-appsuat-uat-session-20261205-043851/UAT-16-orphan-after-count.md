# UAT-16 — Orphan-unassigned after-count evidence record

| Field | Value |
|---|---|
| Case | UAT-16 |
| Prepared | 2026-12-05 Stage 2A (documentation only) |
| Formal disposition (Stage 1) | **PASS — count 32; privileged identity qualification** |
| SQL re-run in Stage 2A | **No** |

## Counts

| Metric | Value |
|---|---|
| Baseline | **32** |
| After-count | **32** |
| Difference | **0** |

## Environment (as reported for the after-count)

| Field | Value |
|---|---|
| Server | `MUMANMOAPP01\SQLEXPRESS` |
| Database | `AnmolDristiDev` |
| CompanyId filter | **1094** |
| SQL identity | **sa / dbo** |
| Operational identity label | **ANMOLDRISTI_UAT_SQL_USER** |
| Count operation | **SELECT only** (reported) |
| Data / schema changes | **None reported** |

## Predicate (conversation-reported)

```sql
SELECT COUNT_BIG(1) AS OrphanUnassignedCount
FROM AnmolDristiDev.itsm.Tickets
WHERE (AssigneeCode IS NULL OR LTRIM(RTRIM(AssigneeCode)) = '')
  AND SupportGroupId IS NULL
  AND CompanyId = 1094
```

## Baseline source (repository)

| Item | Path |
|---|---|
| Pre-UAT / formal baseline orphan count **32** | `../evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/uat-db-baseline-snapshot.md` |

## After-count source (conversation)

**Execution result reported in conversation; no repository SQL execution log or database-generated evidence artifact located.**

This document records that conversation result. It does **not** constitute a captured query log, MCP transcript file, or SQL Server audit export inside the repository.

## Security qualification

| Item | Statement |
|---|---|
| Privilege | Privileged SQL identity (**sa / dbo**) |
| Least-privilege read-only | **Not** used |
| Owner acceptance of exception | **Pending** |

Do **not** describe the after-count session as having used a read-only SQL identity.

## Related gaps

| Item | Status |
|---|---|
| Historical SupportGroupId=1 spot-check during after-count | **Not re-executed** in the after-count step |
| Formal owner acceptance of privileged-identity exception | **Pending** |
