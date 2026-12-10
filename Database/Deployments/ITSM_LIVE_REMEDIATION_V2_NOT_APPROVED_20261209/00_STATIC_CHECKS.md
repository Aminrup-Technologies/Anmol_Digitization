# Static checks — NOT APPROVED FOR EXECUTION

Performed during V2 authoring (no LIVE apply).

| Check | Result |
|---|---|
| V2 `06_*` bare empty `Model = 0x` inserts | **0** (PASS) |
| V2 `06_*` gzip Model magic `0x1F8B08` | **4** (PASS) |
| `USE AnmolDristiDev` in V2 `*.sql` | **0** (PASS) |
| `@ConfirmApply` + server/db guard on stages 02–09 | **PASS** |
| Every V2 `*.sql` marked NOT APPROVED | **PASS** |
| R6 EF indexes present | **PASS** |
| Phase E `IX_ItemId` + column-based BranchId FK + CompanyId NOT NULL | **PASS** |
| V1 package still contains `Model = 0x` (preserved, unexecuted) | observed |
| V2 package absent from primary checkout | **PASS** |
| LIVE / disposable DB execution | **NOT RUN** |

Limitations: T-SQL not executed against any database. Postflight seed gates will fail until owner seeds are authorized and applied.
