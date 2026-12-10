# Disposable restore — AnmolDristi_ITSM_FinalVal_20261210

**Date:** 2026-12-10  
**Mode:** Fresh disposable restore + full package execution. No LIVE writes. No commit/push.

## Restore

| Field | Value |
| --- | --- |
| Instance | `MUMANMOAPP01\SQLEXPRESS` (client `tcp:115.112.186.71,1433`) |
| Source backup | `D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak` (server path; backup of `AnmolDristi`) |
| Target database | `AnmolDristi_ITSM_FinalVal_20261210` |
| Prior disposable preserved | `AnmolDristi_ITSM_Validation` (database_id **15**) — not overwritten |
| LIVE | `AnmolDristi` (database_id **5**) — not targeted for writes |
| `REPLACE` | **Not** used |
| Outcome | SUCCESS — 468019 pages, 19.738 s, 185.246 MB/sec |
| `restore_date` | 2026-12-10 07:53:58.787 |
| Restored by | `sa` |
| Target database_id | **16**, ONLINE, compatibility 140 |

## Baseline metadata (restored DB before package apply)

Observed with `COL_LENGTH` / counts on `AnmolDristi_ITSM_FinalVal_20261210`:

| Object | Result |
| --- | --- |
| `itsm.MST_SlaPolicy.CompanyId` | **PRESENT** (R-02: confirmed on restored baseline — not inferred) |
| `itsm.MST_SupportGroup.CompanyId` | PRESENT |
| `itsm.MST_SupportGroupMapping.CompanyId` | PRESENT |
| `itsm.MST_SupportMapping.CompanyId` | **MISSING** (pre-Phase-E residual target) |
| `itsm.TicketAttachments.AttachmentPurpose` | **MISSING** |
| `itsm.Tickets.SupportGroupId` | PRESENT |
| `itsm.MST_SupportGroup.IsCompanyDefault` | PRESENT |
| `itsm.MST_SlaMetricDefinition.CompanyId` | PRESENT |
| SupportMapping rows | 0 |
| Ticket rows | 0 |
