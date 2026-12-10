# Static Checks — Delta Package

**NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED**

| Check | Result |
|---|---|
| Baseline branch/HEAD | release/itsm-project-remediation / ff504f935a665450b3f32eb5a833f8bc968ed1d0 |
| LIVE residual revalidation | Unchanged vs reconciliation report (read-only MCP) |
| NOT APPROVED banner on all SQL | PASS (18/18) |
| @ConfirmApply default 0 | PASS |
| No USE AnmolDristiDev | PASS |
| Model hex SHA256 vs .resx Target | PASS (4/4); gzip 1F8B |
| R8 Target == Phase E Target bytes | PASS (documented Designer fact) |
| History inserts use verified Models | PASS (not 0x) |
| GO confirmation guards (temp table) | Present on 02/03/05 multi-batch stages |
| V1 package modified | NO |
| V2 package modified | NO |
| SQL executed against LIVE | NO |
| Disposable DB executed | NO |

## Model SHA256

- AddSupportGroups: 47304bc9cb8239da9d954ab410f5c4dc74e2499b27844f55ac168ff985caa5ae (10627)
- AddSlaTatMonitoring: f0952833265921967d57c1044bca854fa41daa652fb94c75be598f55e0f98b5c (14132)
- AddResolutionAttachmentPurpose: aeadc7131aff38c6eb1317821c1e7281f4c07105cdaa49070260c8e3e4aa7817 (14169)
- CompanyWideCategoryRouting: aeadc7131aff38c6eb1317821c1e7281f4c07105cdaa49070260c8e3e4aa7817 (14169)

## Limitation

No SSMS / sqlcmd parse or apply was run. Disposable execution remains a separate authorized step.
