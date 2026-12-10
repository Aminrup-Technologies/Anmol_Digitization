# Source references and SHA256 evidence lineage — NOT APPROVED FOR EXECUTION

## Application baseline

- Branch: `release/itsm-project-remediation`
- Commit: `ff504f935a665450b3f32eb5a833f8bc968ed1d0`
- ContextKey: `AnmolDristi.ITSM.DAL.Migrations.Configuration`
- ProductVersion: `6.4.4`

## EF migrations in residual sequence

| MigrationId | Package stage | Model evidence |
|---|---|---|
| `202611261430000_AddSupportGroups` | 02 + 06 | `models/202611261430000_AddSupportGroups.hex` + `.sha256.txt` |
| `202611262145000_AddSlaTatMonitoring` | 04 + 06 | `models/202611262145000_AddSlaTatMonitoring.hex` + `.sha256.txt` |
| `202611271610000_AddResolutionAttachmentPurpose` | 03 + 06 | `models/202611271610000_AddResolutionAttachmentPurpose.hex` + `.sha256.txt` |
| `202612041200000_CompanyWideCategoryRouting` | 05 + 06 | `models/202612041200000_CompanyWideCategoryRouting.hex` + `.sha256.txt` |

Model blobs were extracted from the corresponding `.resx` Target resources under `AnmolDristi/ITSM/DAL/Migrations/` (same blobs as V2/DELTA packages). Phase E Target is byte-identical to R8 (Designer not regenerated) — repository fact, not fabricated.

## Prior packages preserved (not executed by FINAL sequence)

| Package | Path |
|---|---|
| V1 | `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` |
| V2 | `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209/` |
| V2 DELTA | `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED/` |

Their `00_SHA256_MANIFEST.txt` files remain the hash evidence for those packages.

## LIVE reconciliation (quoted)

`docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md` — read-only LIVE inventory used to scope residuals. Not re-executed during FINAL authoring.

## Scripts removed from FINAL execution path (still retained in prior packages)

- Full SupportGroup / SLA table create scripts (already present on LIVE)
- Full Phase E SupportGroup* DDL (already present on LIVE)
- Catalog SortOrder ADD (already present on LIVE)
- Blind SSMS schema-compare scripts (never used)
