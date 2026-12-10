# Migration History Strategy — Delta

**NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED**

| MigrationId | Model source | SHA256 | Bytes |
|---|---|---|---|
| `202611261430000_AddSupportGroups` | `.resx` Target | `47304bc9cb8239da9d954ab410f5c4dc74e2499b27844f55ac168ff985caa5ae` | 10627 |
| `202611262145000_AddSlaTatMonitoring` | `.resx` Target | `f0952833265921967d57c1044bca854fa41daa652fb94c75be598f55e0f98b5c` | 14132 |
| `202611271610000_AddResolutionAttachmentPurpose` | `.resx` Target | `aeadc7131aff38c6eb1317821c1e7281f4c07105cdaa49070260c8e3e4aa7817` | 14169 |
| `202612041200000_CompanyWideCategoryRouting` | `.resx` Target | `aeadc7131aff38c6eb1317821c1e7281f4c07105cdaa49070260c8e3e4aa7817` | 14169 |

**ContextKey:** `AnmolDristi.ITSM.DAL.Migrations.Configuration`  
**ProductVersion:** `6.4.4`

## Phase E vs R8 model identity

Repository fact on this branch: `CompanyWideCategoryRouting.resx` Target is **byte-identical** to `AddResolutionAttachmentPurpose.resx` (Designer not regenerated for Phase E). History inserts Phase E’s **own** `.resx` Target blob (same bytes). This is documented, not fabricated, and not replaced with `0x`.

## Not included

- Empty `AddCatalogDisplayOrder` — not in `release/itsm-project-remediation` release chain.
- No history insert inside schema stages 02–05.
- No overwrite of existing history rows with empty Models (fail closed).

## Hex artifacts

`models/*.hex` and `models/*.sha256.txt` hold the extracted Target blobs used to author `06_MigrationHistory_DELTA.sql`.
