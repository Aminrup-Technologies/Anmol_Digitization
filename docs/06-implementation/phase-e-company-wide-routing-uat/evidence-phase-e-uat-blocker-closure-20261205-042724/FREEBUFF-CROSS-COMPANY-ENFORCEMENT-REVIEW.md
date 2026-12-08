# FreeBuff Independent Review Pack — Cross-Company Enforcement

| Field | Value |
| --- | --- |
| Audience | FreeBuff (independent review) |
| Owner standard | **D5 / OD-06 Option C** — code + unit-test evidence; live UI **NOT TESTED** |
| Environment constraint | AnmolDristiDev has **no** Active employee with `CompanyId ≠ 1094` (2601 Active @ 1094; 196 Active with `CompanyId IS NULL`) |
| Scope | Read-only pointers — no runtime mutation requested of FreeBuff |

## 1. Production enforcement (application)

### 1.1 Reassign same-tenant gate (primary)

| Item | Location |
| --- | --- |
| File | `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` |
| Method | `ReassignTicket` |
| Behaviour | Loads Active target from `UserMasters`; if `assignee.CompanyId` missing **or** ≠ `ticket.CompanyId`, returns **Fail** `"Ticket not found or access denied."` **before** mutation |
| Approx. lines | 469–483 (company compare); reason mandatory for individual / already-assigned group reassign (438–452) |

Quoted contract (reviewer should open the file; do not treat this excerpt as the sole source of truth):

- Target must be Active.
- `assignee.CompanyId.Value == ticket.CompanyId.Value` required.
- Failure path does not write AssigneeCode / Reassignment audit.

### 1.2 Ticket load tenant binding

| Item | Location |
| --- | --- |
| File | `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` |
| Helpers | Actor company resolution + ticket load requiring `ticket.CompanyId == actorCompanyId`; `RequireRecordedTenant` rejects null CompanyId tickets |
| Approx. lines | ~1128–1155 region (actor company / LoadMutableTicket path) |

### 1.3 Group membership company scope (DAL access)

| Item | Location |
| --- | --- |
| File | `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs` |
| Methods | `IsActiveGroupMember`, `IsActiveTeamLeader`, visibility helpers |
| Behaviour | Membership queries require `Employee.CompanyId == ticketCompanyId` and `SupportGroup.CompanyId == ticketCompanyId` |

### 1.4 Pure rules mirror (no DB)

| Item | Location |
| --- | --- |
| File | `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` |
| Methods | `CanGroupMemberReassignMember`, `CanGroupMemberAssignMember`, `CanClaimAsGroupMember`, `IsActiveGroupMember` |
| Behaviour | Actor/target membership predicates are company-scoped (`EmployeeCompanyId` / `ticketCompanyId`) |
| Related | `ResolveDispatch` ignores cross-company agent/group mappings (eligibility filters) |

## 2. Automated unit / rules tests

| Item | Location |
| --- | --- |
| Project | `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj` |
| Source | `tests/ITSM.SupportGroupTests/Program.cs` |
| Cross-company tests | `CrossCompanyAndCrossGroupAssignmentDenied` (~L687); `CrossCompanyAndCrossGroupReassignDenied` (~L702) |
| Related routing | `CrossCompanyAgentFallsThrough`; `AgentMappingWithWrongCompanyOrMissingAgentCompanyIgnored`; `InactiveOrWrongCompanyGroupIgnored` |
| Last recorded run (quoted) | `evidence-phase-e-post-commit-build-20261204-182137/` — exit 0; `All ITSM Phase E support-group tests passed.`; **88** PASS lines (`support-group-summary.txt`) |

**Limitation:** This closure pack did **not** re-execute the test binary. FreeBuff should rebuild/run Release `ItsmSupportGroupTests.exe` independently if a fresh green run is required for their sign-off.

## 3. Same-company positive control (context only)

| Item | Evidence |
| --- | --- |
| Localhost reassign PASS | IR26120013 AHO523 → S522 (`evidence-localhost-ir-sr-e2e-20261204-153930/` and gap-closure packs) |
| Formal Appsuat UAT-11 | Still scheduled for live retest (not claimed PASS here) |

## 4. Why live UI remains NOT TESTED

| Fact | Source |
| --- | --- |
| No Active `CompanyId ≠ 1094` identity | Read-only count this session (D5 verification) |
| Manufacturing other-company users / multi-tenant DbConn | Not authorized in this task |
| Owner D5 | Accept Option C; mark live UI **NOT TESTED** with this rationale |

NULL-`CompanyId` Active rows (**196**) are **not** valid other-tenant targets: `ReassignTicket` rejects missing `assignee.CompanyId` with the same denial message. They do not constitute a live cross-company UI fixture.

## 5. Suggested FreeBuff checklist (independent)

1. Open `TicketUpdateService.ReassignTicket` and confirm the company inequality path fails closed with no assignee write.
2. Open `ItsmTicketAccess.IsActiveGroupMember` and confirm company predicates on employee + group.
3. Run `ItsmSupportGroupTests` Release; confirm `CrossCompanyAndCrossGroupReassignDenied` and assignment twin pass.
4. Confirm AnmolDristiDev still has zero Active `CompanyId ≠ 1094` (or document a new multi-tenant fixture if owner later authorizes OD-06 A/B).
5. Record FreeBuff review outcome separately — do not amend this pack’s historical evidence.
