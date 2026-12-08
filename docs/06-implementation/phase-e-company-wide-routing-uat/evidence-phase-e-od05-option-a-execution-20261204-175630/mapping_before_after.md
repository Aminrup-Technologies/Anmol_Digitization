# Mapping Before / After

## Before (matched prep)

### Agent maps (active 5–10; no CategoryId 2)

| Id | Cat | Sub | Item | Agent | Active |
| --- | --- | --- | --- | --- | --- |
| 5 | 4 | null | null | AHO004 | true |
| 6 | 3 | null | null | AHO523 | true |
| 7 | 5 | null | null | AHO526 | true |
| 8 | 5 | 9 | 11 | BS636 | true |
| 9 | 7 | 13 | 17 | AHO489 | true |
| 10 | 8 | 14 | 18 | AHS1767 | true |

### Group maps

| Id | Cat | Sub | Item | Group | Active |
| --- | --- | --- | --- | --- | --- |
| 1 | 6 | null | null | 1 | true |

## During test (dual maps active)

| Id | Type | Cat/Sub/Item | Target | Active |
| --- | --- | --- | --- | --- |
| **11** | Agent | 2/3/4 | AHO523 | true |
| **2** | Group | 2/3/4 | Group 1 | true |
| 1 | Group | 6/−/− | Group 1 | true (unchanged) |
| 5–10 | Agent | (as before) | (as before) | true |

## After rollback

| Id | Type | Cat/Sub/Item | Target | Active |
| --- | --- | --- | --- | --- |
| 11 | Agent | 2/3/4 | AHO523 | **false** |
| 2 | Group | 2/3/4 | Group 1 | **false** |
| 1 | Group | 6/−/− | Group 1 | true |
| 5–10 | Agent | (as before) | (as before) | true |

**Permitted difference vs before:** inactive test rows Id **11** and Id **2** exist. No other active mapping changes.
