# ITSM Gate 1 — Independent Review Corrections Handoff

**Status:** Implementation returned for another independent review.  
**Gate 1 is not accepted. UAT is not passed.**

## Changed files (this correction round)

| Path | Change |
|---|---|
| `AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs` | `EmployeeHoldsItsmAgentRole(..., companyId)` + `u.CompanyId = @p2` |
| `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs` | `HoldsItsmAgentAssignmentRole` / eligibility pass ticket company |
| `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` | Claim / reassign / reopen pass `ticket.CompanyId` |
| `AnmolDristi/ITSM/BLL/TicketListService.cs` | Document Session WORKMAN trust root; no independent BLL auth claimed |
| `AnmolDristi/ITSM/BLL/TicketListAccessRules.cs` | Document actorCode trust boundary |
| `AnmolDristi/ITSM/UI/TicketList.aspx.cs` | BindQueue uses Session WORKMAN only; comments |
| `AnmolDristi/Properties/AssemblyInfo.cs` | `InternalsVisibleTo(ItsmAuthorizationIntegrationTests)` for G1-7 |
| `tests/ITSM.AuthorizationIntegrationTests/AuthDb.cs` | Resolved status, company-default group, revoke/restore helpers, PK note |
| `tests/ITSM.AuthorizationIntegrationTests/Program.cs` | G1-7 / G1-8 / G1-9 tests |

Diff: `docs/06-implementation/evidence-gate1-freebuff-review-20261208/ITSM_Gate1_Review_Corrections.diff`

## Test evidence

```text
MSBuild 14.0 AnmolDristi.csproj /p:Configuration=Debug /p:Platform=AnyCPU  → exit 0
ItsmSupportGroupTests.exe  → All passed (exit 0)
ItsmReopenTests.exe        → All passed (exit 0)
ItsmAuthorizationIntegrationTests.exe → 55 passed, 0 failed (exit 0)
  including G1-7a..d company-scoped role, G1-8 actorCode trust, G1-9a/b reopen revoke
```

## Architectural limitation that remains (M-3)

The ITSM BLL is System.Web-free and trusts caller-supplied `actorCode` as the authenticated employee identity (same pattern as `TakeOwnership` / `ChangeStatus`). Production My Queue passes `Session["WORKMAN"]` only from `TicketList.aspx.cs`. A mismatched `filter.AssigneeCode` fails closed. A spoofed `actorCode` scopes the queue to that code — **independent BLL actor authentication is not implemented and is not claimed** (see G1-8).

## Constraint note (M-2 duplicate codes)

`dbo.MST_UserMaster.EmployeeCode` is the EF primary key; same-code rows in two companies are not representable. Company-scoped lookup is tested with distinct records and wrong-`companyId` calls (G1-7).

## Working tree

Pre-existing dirty/untracked work (`Web.config`, `ClaimAuditorRouting.cs`, `login.aspx.cs`, script `033_…`, etc.) was not modified. No commit, push, deploy, or UAT/Production DB mutation.
