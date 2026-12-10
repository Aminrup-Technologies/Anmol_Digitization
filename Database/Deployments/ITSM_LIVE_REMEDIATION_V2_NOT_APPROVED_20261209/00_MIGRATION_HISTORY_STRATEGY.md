# Exact migration-history strategy — NOT APPROVED FOR EXECUTION

## Policy

1. LIVE DDL authority = DBA V2 scripts.  
2. After schema stages pass, insert `itsm.__MigrationHistory` rows for:

| MigrationId | Source Model |
|---|---|
| `202611261430000_AddSupportGroups` | `.resx` Target (sha256 `47304bc9…`) |
| `202611262145000_AddSlaTatMonitoring` | `.resx` Target (sha256 `f0952833…`) |
| `202611271610000_AddResolutionAttachmentPurpose` | `.resx` Target (sha256 `aeadc713…`) |
| `202612041200000_CompanyWideCategoryRouting` | `.resx` Target (sha256 `aeadc713…`) |

3. **ContextKey:** `AnmolDristi.ITSM.DAL.Migrations.Configuration`  
4. **ProductVersion:** `6.4.4`  
5. **Model:** never `0x`. Blobs extracted from repository `.resx` files into `06_MigrationHistory_LIVE.sql` / `models/*.hex`.  
6. If a row already exists with empty Model → **refuse** (no overwrite).

## AddCatalogDisplayOrder

- Not present on `release/itsm-project-remediation`.  
- SortOrder catch-up is part of R7 (`202611262145000`).  
- **Do not** insert `202611260458188_AddCatalogDisplayOrder`.  
- Empty untracked stubs on other branches are out of scope for this LIVE chain.

## Repository fact (not fabricated)

`CompanyWideCategoryRouting.resx` Target is **byte-identical** to `AddResolutionAttachmentPurpose.resx` in this branch (Designer not regenerated for Phase E). History inserts that exact blob. This is insufficient as a Phase E *model snapshot*, but it is the repository artifact — we do not invent a new snapshot.

## Future `Update-Database` compatibility

| Action | Result |
|---|---|
| `Update-Database` after V2 history inserts | EF skips the four MigrationIds (present). New migrations after Phase E can apply if their timestamp is later. |
| `Update-Database` without history inserts | EF starts at `AddSupportGroups` and collides with DBA-created objects. |
| Relying on Phase E Model for model-diff | **Weak** — Target blob equals R8; Phase E columns may not be in the stored model hash. Prefer DBA scripts for any further LIVE DDL until Designer is regenerated on a Dev branch and re-reviewed. |
| Mixing EF Up + DBA for same ids | **Forbidden** |

## R7 history ownership

V1 R7 script embedded a history INSERT. V2 R7 does **not**. All four ids are owned solely by `06_MigrationHistory_LIVE.sql`.
