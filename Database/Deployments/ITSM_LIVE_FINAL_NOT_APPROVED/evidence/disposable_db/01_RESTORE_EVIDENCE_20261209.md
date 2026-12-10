# Disposable restore evidence — `AnmolDristi_ITSM_Validation`

**Date (server local):** 2026-12-09  
**Mode:** Disposable restore only. No ITSM SQL stages. No LIVE writes. No commit/push/merge/deployment.

## Authorization boundary

- Instance: `MUMANMOAPP01\SQLEXPRESS`
- Source backup: `D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak`
- Target database: `AnmolDristi_ITSM_Validation` only
- LIVE `AnmolDristi` remains read-only for application/schema work

Operator-attested preflight (quoted): `RESTORE HEADERONLY` source = `AnmolDristi`; `RESTORE VERIFYONLY WITH CHECKSUM` = valid.

## Pre-restore checks (this session)

| Check | Result |
| --- | --- |
| Target `AnmolDristi_ITSM_Validation` absent | **PASS** (0 rows in `sys.databases`) |
| Destination MDF absent | **PASS** (`…\AnmolDristi_ITSM_Validation.mdf` not present) |
| Destination LDF absent | **PASS** (`…\AnmolDristi_ITSM_Validation_log.ldf` not present) |
| `RESTORE FILELISTONLY` | **PASS** (executed this session) |

### FILELISTONLY logical files

| LogicalName | Type | PhysicalName in backup |
| --- | --- | --- |
| `AnmolDristi` | D | `C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\AnmolDristi.mdf` |
| `AnmolDristi_log` | L | `C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\AnmolDristi_log.ldf` |

## Restore command (executed)

```sql
RESTORE DATABASE [AnmolDristi_ITSM_Validation]
FROM DISK = N'D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak'
WITH
  MOVE N'AnmolDristi'
    TO N'C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\AnmolDristi_ITSM_Validation.mdf',
  MOVE N'AnmolDristi_log'
    TO N'C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\AnmolDristi_ITSM_Validation_log.ldf',
  RECOVERY,
  CHECKSUM,
  STATS = 10;
```

`REPLACE` was **not** used.

## Restore result

| Field | Value |
| --- | --- |
| Outcome | **SUCCESS** |
| Pages processed | 468019 (468016 data + 3 log) |
| Duration | 24.180 s SQL reported (~25.5 s wall) |
| Throughput | 151.215 MB/sec |
| `msdb.dbo.restorehistory.restore_date` | 2026-12-09 23:43:11.463 |
| Restored by | `sa` |
| `restore_type` | D |
| `replace` | 0 |
| `recovery` | 1 |
| `backup_set_id` | 74 |
| Backup source DB | `AnmolDristi` |
| Backup finish | 2026-12-09 23:33:03.000 |
| Backup device | `D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak` |

Filename contains `AnmolDristiDev`; backup/restore provenance source database is **`AnmolDristi`**.

## Post-restore identity

| Database | database_id | state | recovery | compatibility | collation |
| --- | --- | --- | --- | --- | --- |
| `AnmolDristi` (LIVE) | **5** | ONLINE | SIMPLE | 140 | SQL_Latin1_General_CP1_CI_AS |
| `AnmolDristi_ITSM_Validation` | **15** | ONLINE | SIMPLE | 140 | SQL_Latin1_General_CP1_CI_AS |

Distinct database IDs confirmed. Connected `DB_NAME()` on target = `AnmolDristi_ITSM_Validation`.

### Physical files (no LIVE overwrite)

| Database | Logical | Physical | size_mb |
| --- | --- | --- | --- |
| LIVE | `AnmolDristi` | `…\DATA\AnmolDristi.mdf` | 3656 |
| LIVE | `AnmolDristi_log` | `…\DATA\AnmolDristi_log.ldf` | 456 |
| Validation | `AnmolDristi` | `…\DATA\AnmolDristi_ITSM_Validation.mdf` | 3656 |
| Validation | `AnmolDristi_log` | `…\DATA\AnmolDristi_ITSM_Validation_log.ldf` | 456 |

## Expected baseline smoke (not schema validation)

| Check | LIVE | Validation |
| --- | --- | --- |
| `itsm` user tables | 41 | 41 |
| Compatibility / collation / recovery | 140 / SQL_Latin1… / SIMPLE | same |

ITSM package stages, operational seed, and application regression were **not** executed in this step.

## Explicit non-actions

- No ITSM SQL stage apply
- No LIVE DDL/DML
- No business-record synchronization
- No commit / push / merge / deployment

## Stop point

Restore complete. Stop for owner/reviewer gate before disposable schema validation begins.
