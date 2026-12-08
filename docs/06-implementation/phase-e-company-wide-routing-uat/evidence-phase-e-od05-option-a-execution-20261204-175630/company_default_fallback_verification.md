# Company Default Fallback Verification

Method: `DispatchService.ResolveDispatch(1094, 2, 3, 4)` after rollback (no second ticket).

| Field | Result |
| --- | --- |
| IsRoutable | true |
| AssigneeCode | (empty) |
| SupportGroupId | **3** |
| IsGroupQueue | true |
| ConfigurationError | (empty) |

## Interpretation

With temporary dual maps inactive and OD-04 complete:

- No active item-level agent map at 2/3/4.
- No active item-level group map at 2/3/4.
- Fallback is **IT-HOD Group 3** (company default).
- **Not** Fail Create.
- **Not** AHO523.

## Groups preserved

| Id | Active | IsCompanyDefault | Membership |
| --- | --- | --- | --- |
| 1 | Yes | No | AHO523 TL only |
| 3 | Yes | **Yes** | AHO540 TL + AHO445, B0704, AHO004, AHO523 |
