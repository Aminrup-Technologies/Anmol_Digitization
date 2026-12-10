# Group Membership Verification

## IT-HOD Group (Id = 3)

| EmployeeCode | IsTeamLeader | IsActive | Member row Id |
| --- | --- | --- | --- |
| AHO540 | **Yes** (sole) | Yes | 3 |
| AHO445 | No | Yes | 4 |
| B0704 | No | Yes | 5 |
| AHO004 | No | Yes | 6 |
| AHO523 | No | Yes | 7 |

| Check | Result |
| --- | --- |
| Exactly five intended members | **PASS** |
| AHO540 sole Team Lead | **PASS** |
| AHO539 absent | **PASS** |
| CompanyId of group | **1094** |

## Group 1 preservation

| Field | Expected | Observed |
| --- | --- | --- |
| Name | Local UAT Gap R6 Group | Unchanged |
| Active | Yes | Yes |
| Default | No | No |
| Members | AHO523 TL only | **Unchanged** (member Id 1) |

## Group 2 preservation

| Field | Expected | Observed |
| --- | --- | --- |
| Name | Pan India Infra Team | Unchanged |
| Active | No | No |
| Default | No | No |
| Members | AHO085 non-TL | **Unchanged** (member Id 2) |
