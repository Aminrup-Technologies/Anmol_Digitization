# Rollback Verification

## Actions

1. Deactivate agent map **Id 11** only (`Save(..., isActive: false)`).
2. Deactivate group map **Id 2** only (`DeactivateMapping`).

## Results

| Map Id | Active after rollback |
| --- | --- |
| 11 | **false** |
| 2 | **false** |
| 1 (Server) | **true** (unchanged) |
| 5–10 | **true** (unchanged) |

## Comparison to before-state

| Check | Result |
| --- | --- |
| No *active* agent map on CategoryId 2 | **PASS** |
| No *active* group map on CategoryId 2 | **PASS** |
| Server group map Id 1 | Unchanged Cat 6 → Group 1 |
| Active agent set 5–10 | Unchanged |
| Only difference | Inactive rows **11** and **2** remain (permitted) |

No broad deletes performed.
