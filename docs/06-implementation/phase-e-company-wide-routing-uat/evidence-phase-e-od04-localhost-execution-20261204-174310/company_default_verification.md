# Company Default Verification

| Check | Result |
| --- | --- |
| Group 3 `IsCompanyDefault` | **true** |
| Group 3 `IsActive` | **true** |
| Active company-default count Co 1094 | **1** (only Id 3) |
| Groups 1 & 2 still non-default | **PASS** |
| UI message | “Company default group saved. Any other default was cleared.” |
| UI grid Company Default for IT-HOD Group | **Yes** |

## Routing mappings (must be unchanged)

| Map | Active count Co 1094 after OD-04 |
| --- | --- |
| Agent `MST_SupportMapping` | **6** (unchanged vs pre-run baseline) |
| Group `MST_SupportGroupMapping` | **1** (unchanged) |

No mapping insert/update/delete performed during OD-04.
