# R10 — Final Approval Status Transition Note

**Date:** 2026-12-11  
**Context:** UAT tickets SR26120030, SR26120031, CR26120010 ended in status `New` after all mandatory approvals. Earlier EF6 seeding tests expected `In Progress` in some cases.

## Rule (source)

`FinalApprovalStatusRules` / `TicketUpdateService.ApproveTicket` (final approval only):

| AssigneeCode at final approval | Lifecycle status applied |
| :--- | :--- |
| Populated (non-whitespace) | **In Progress** |
| Null / empty / whitespace | **New** |

No auto-assign. `SupportGroupId` and `AssigneeCode` are left unchanged. Partial approval leaves status at **Pending Approval**.

Rationale (R6): group-queue tickets must not enter **In Progress** with an empty assignee.

## UAT observation (CompanyId 1094 / `AnmolDristiDev`)

All three smoke tickets were **group-routed** (`SupportGroupId = 3`, IT-HOD Group) with **`AssigneeCode` null**. After final approval, persisted status and StatusChange audit were **Pending Approval → New**. UI matched the database.

## LocalDB comparison

`ITSM.ApprovalSeedingIntegrationTests` seeds `MST_SupportMapping` with a personal `MappedAgent`, so `CreateTicket` populates `AssigneeCode`. The same-employee second approve therefore lands in **In Progress**. Pure `ApprovalRulesTests` already assert both branches (assigned → In Progress; unassigned → New).

## Conclusion

UAT `New` after full approval is **correct for unassigned group-queue tickets**. It is not a UI/DB mismatch and not a mandatory-routing defect. Source correction is **not** required for this behaviour under the current R6 rule. UAT routing/config change would be needed only if product intent is personal assignment at create for those categories.
