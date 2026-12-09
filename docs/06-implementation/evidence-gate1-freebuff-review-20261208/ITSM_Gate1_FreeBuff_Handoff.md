# ITSM Gate 1 — FreeBuff Independent Review Handoff

**Status:** Evidence package for independent review only.  
**Do not treat this document as Gate 1 acceptance or UAT pass.**

Prepared: 2026-12-08 (evidence-preparation task).  
Operation mode for this task: **read-only** (no implementation code changes; no commit/push; no DB mutation; no deployment).

---

## 1. Repository identity

| Field | Value |
|---|---|
| Repository root | `D:/PersonalRnD/AminrupWorks/Anmol_Digitization` |
| Current branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD commit SHA | `eae4760c9b72d2e5194d342eae362c2849fd79cb` |
| Gate 1 changes committed? | **No — all Gate 1 changes are uncommitted** (modified tracked files + new untracked source) |
| Staging / commit / push during this task? | **None** |

### Working-tree status (summary)

Gate 1 work sits in the dirty tree alongside unrelated pre-existing local changes. Nothing was stashed, reset, checked out, staged, committed, or pushed during evidence preparation.

### Exact Gate 1 changed-file inventory

**New (untracked) Gate 1 source**

1. `AnmolDristi/ITSM/BLL/ItsmAgentEligibilityRules.cs`
2. `AnmolDristi/ITSM/BLL/TicketListAccessRules.cs`
3. `AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs`

**Modified Gate 1 application / project**

4. `AnmolDristi/AnmolDristi.csproj`
5. `AnmolDristi/ITSM/BLL/DispatchService.cs`
6. `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs`
7. `AnmolDristi/ITSM/BLL/ReopenOwnershipRules.cs`
8. `AnmolDristi/ITSM/BLL/SupportGroupRules.cs`
9. `AnmolDristi/ITSM/BLL/TicketListService.cs`
10. `AnmolDristi/ITSM/BLL/TicketUpdateService.cs`
11. `AnmolDristi/ITSM/UI/TicketList.aspx.cs`

**Modified Gate 1 tests**

12. `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj`
13. `tests/ITSM.SupportGroupTests/Program.cs`
14. `tests/ITSM.ReopenTests/ItsmReopenTests.csproj`
15. `tests/ITSM.ReopenTests/Program.cs`
16. `tests/ITSM.AuthorizationIntegrationTests/AuthDb.cs`
17. `tests/ITSM.AuthorizationIntegrationTests/Program.cs`

### Pre-existing dirty / untracked (not Gate 1)

Observed still present after evidence prep (non-exhaustive of entire tree; Gate 1-adjacent notable items):

| Path | Note |
|---|---|
| `AnmolDristi/Web.config` | Modified; security boundary — values not read for this package |
| `AnmolDristi/login.aspx.cs` | Modified (pre-existing) |
| `AnmolDristi/SalesMonthlyReview.aspx.cs` | Modified (pre-existing) |
| `AnmolDristi/SwitchUserHelper.cs` | Modified (pre-existing) |
| `AnmolDristi/ClaimAuditorRouting.cs` | Untracked (pre-existing) |
| `Database/Scripts/033_TransferPendingAuditToAuditOne_ByRegion.sql` | Untracked (pre-existing) |
| `AnmolDristi/Properties/PublishProfiles/...pubxml.user` | Modified (local) |
| `AnmolDristi/Properties/PublishProfiles/Development.pubxml` | Untracked |
| `AnmolDristi/Web.Development.config` | Untracked |
| `AnmolDristi/ITSM/DAL/Migrations/202611260458188_AddCatalogDisplayOrder.*` | Untracked (not Gate 1) |
| `docs/06-implementation/**`, `docs/phase1b-final-review/**`, `Output-Build.txt` | Untracked docs/evidence (pre-existing / prior sessions) |

**This evidence folder** (`docs/06-implementation/evidence-gate1-freebuff-review-20261208/`) is newly untracked documentation produced by this task.

---

## 2. Complete Gate 1 diff location

| Artefact | Absolute path |
|---|---|
| Complete Gate 1 diff | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization\docs\06-implementation\evidence-gate1-freebuff-review-20261208\ITSM_Gate1_Review_Diff.patch` |
| Relative path | `docs/06-implementation/evidence-gate1-freebuff-review-20261208/ITSM_Gate1_Review_Diff.patch` |

Contents: **17** `diff --git` sections covering all Gate 1 new + modified files listed above (tracked `git diff` plus synthetic new-file hunks for the three untracked sources). Test project and test program changes are included in full — not summarized away.

Verification re-run log (optional companion):  
`docs/06-implementation/evidence-gate1-freebuff-review-20261208/verification-rerun-20261208.log`

---

## 3. Focused source references

Line numbers below were read from the working tree on 2026-12-08 after Gate 1 remediation and before any further code edits (none made during this task).

### H-1 / H-2 — Agent eligibility

#### `ItsmAgentEligibilityRules` (complete class)

- File: `AnmolDristi/ITSM/BLL/ItsmAgentEligibilityRules.cs`
- Class: lines **22–67**
- `AgentRoleKey = "ITSM_Agent"`: line **25**
- `RoleKeyGrantsAgentAssignment`: lines **34–45** — **ITSMAdmin does not grant**
- `IsEligibleAgentPathAssignee` (pure predicate): lines **53–66** — requires `holdsItsmAgentRole` **and** `SupportGroupRules.IsActiveEmployeeOfCompany`

#### Role lookup + EF façade

- DAL: `AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs` — complete class lines **25–80**
  - Role key literal `"ITSM_Agent"`: line **28**
  - `EmployeeHoldsItsmAgentRole`: lines **34–54** (`@p0` employee code, `@p1` role key)
  - `LoadActiveItsmAgentEmployeeCodes`: lines **60–79** (`@p0` companyId, Active filter, `@p1` role key)
- BLL façade: `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs`
  - `HoldsItsmAgentAssignmentRole`: lines **220–231**
  - `IsEligibleAgentPathAssignee(context, …)`: lines **238–253**
  - `LoadItsmAgentEmployeeCodes`: lines **259–281**

#### Callers of centralized pure predicate `ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee`

| Caller | File | Lines | Path |
|---|---|---|---|
| Automatic mapping eligibility | `SupportGroupRules.IsEligibleAgentMapping` | 338–355 | Mapping → agent win |
| Group-less claim | `SupportGroupRules.CanTakeOwnership` | 465–469 | Group-less branch |
| Group-less reassignment target | `SupportGroupRules.CheckReassignTarget` | 545–547 | Group-less branch |
| Group-less reopen retain | `ReopenOwnershipRules.IsPreviousAssigneeEligible` | 71–80 | When `SupportGroupId` null |
| EF wrapper | `ItsmTicketAccess.IsEligibleAgentPathAssignee` | 251–252 | Loads employee + role then pure predicate |

**Production service wiring (role Boolean → rules):**

- Claim: `TicketUpdateService` ~371–383 — `HoldsItsmAgentAssignmentRole` only when group-less; then `CanTakeOwnership`
- Reassign target: `TicketUpdateService` ~523–544 — `HoldsItsmAgentAssignmentRole` when group-less; then `CheckReassignTarget`
- Mapping stamp: `DispatchService.ProjectIndividuals` **257–296** — stamps `AgentHoldsItsmAgentRole` via `LoadItsmAgentEmployeeCodes` (ITSM_Agent only)

#### Eligible-agent picker

- `TicketListService.GetActiveAgents`: lines **450–483**
- UI binding: `TicketDetail.aspx.cs` line **475** — `listService.GetActiveAgents(GetActorCode())`  
  (actor company via `ItsmTenantContext`; picker filtered to ITSM_Agent codes)

---

### M-1 — Reopen ownership

#### Rules

- File: `AnmolDristi/ITSM/BLL/ReopenOwnershipRules.cs` (complete class **19–188**)
- `IsPreviousAssigneeEligible`: **42–81**
  - Inactive → false (56–59)
  - Cross-company / missing company → false (61–64)
  - Group-owned → membership only (66–69); `holdsItsmAgentRole` ignored
  - Group-less → `IsEligibleAgentPathAssignee` (71–80); revoked agent → false
- `Resolve` / `Decide`: **87–175** — fail closed to clear / company default / no-default error

#### Service path

- `ChangeStatus` reopen branch calls `ApplyReopenOwnership` before status audit/commit: `TicketUpdateService.cs` **247–252**
- `ApplyReopenOwnership`: **1171–1246**
  - Loads employee Active/CompanyId
  - Group-less: `holdsItsmAgentRole = HoldsItsmAgentAssignmentRole(...)`
  - Calls `IsPreviousAssigneeEligible` then `Decide`
  - On clear: writes Reassignment audit; assignee null; may set company-default group
  - On fail-closed no default: returns error string → status change aborted

#### Behaviour matrix (group-less)

| Prior assignee condition | Expected outcome |
|---|---|
| Active, same company, holds `ITSM_Agent` | Retain |
| Inactive | Ineligible → company default / fail closed |
| Cross-company | Ineligible → company default / fail closed |
| Active same company, **no** `ITSM_Agent` (revoked / admin-only) | Ineligible → company default / fail closed — **not silently retained** |

---

### M-2 — Role lookup DAL

#### Complete `ItsmAgentRoleLookup`

See `AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs` lines **1–81** (full file in patch).

**SQL 1 — employee holds role**

```text
SELECT TOP 1 1
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeCode = @p0
AND r.RoleKey = @p1
```

Parameters: `@p0` = employee code; `@p1` = `"ITSM_Agent"`.

**SQL 2 — company-scoped active agents**

```text
SELECT DISTINCT u.EmployeeCode
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @p0
AND u.EmployeeStatus = N'Active'
AND r.RoleKey = @p1
```

Parameters: `@p0` = companyId; `@p1` = `"ITSM_Agent"`.

#### Callers of `ItsmAgentRoleLookup`

| Method | Caller |
|---|---|
| `EmployeeHoldsItsmAgentRole` | `ItsmTicketAccess.HoldsItsmAgentAssignmentRole` only |
| `LoadActiveItsmAgentEmployeeCodes` | `ItsmTicketAccess.LoadItsmAgentEmployeeCodes` only |

Downstream of those façades: `TicketUpdateService` (claim/reassign/reopen), `DispatchService.ProjectIndividuals`, `TicketListService.GetActiveAgents`.

#### Other Role/UserRole SQL in repo

- **Inside `AnmolDristi/ITSM/` for this eligibility decision:** only `ItsmAgentRoleLookup.cs`.
- **Outside ITSM** (permission admin / BasePage loaders — **not** agent-path assignment eligibility): e.g. `BasePage.cs`, `PermissionHelper.cs`, `PermissionService.cs`, `UserRoleManager.aspx.cs`, `RoleList.aspx.cs`, etc. These are general RBAC surfaces, not Gate 1 assignment predicates.

---

### M-3 — My Queue authorization

#### `TicketListAccessRules`

- File: `AnmolDristi/ITSM/BLL/TicketListAccessRules.cs` (complete **20–62**)
- `AllowMyAssignedQueueTab`: **25–28** → always `true`
- `AllowMyAssignedQueueForActor`: **35–53** → mismatch / blank actor → `false`
- `AllowAllOpenQueueTab`: **58–61** → requires `hasQueueViewPermission`

#### `GetAgentQueue` / `GetActiveAgents`

- `GetAgentQueue`: `TicketListService.cs` **97–133**
  - Normalizes actor; resolves company; **rejects** mismatched `filter.AssigneeCode` (empty list)
  - Then forces `filter.AssigneeCode = actorCode` and `OpenOnly = true`
- `GetActiveAgents`: **450–483** — company from actor; intersect Active agent codes

#### UI

- `TicketList.aspx.cs`
  - Tab visibility: **76–89** — My Queue always visible; All Open needs `ITSM.Queue.View`
  - `IsTabAuthorized`: **265–283** — My Queue `true`; All Open permission
  - Binding: **377–378** — `GetAgentQueue(workman, filter)` where `workman` is session actor
  - `BuildFilter` (**309–340**): does **not** set `AssigneeCode` from UI (status/priority/branch/search only)

#### Evidence: cannot return another employee’s queue via AssigneeCode

1. BLL: `AllowMyAssignedQueueForActor` fails closed on mismatch → empty list (`TicketListService.cs` 117–121).
2. Pure-rule tests DB-7; LocalDB G1-6 expects `spoofIds.Count == 0`.
3. UI does not populate `AssigneeCode` in `BuildFilter`; even if a caller did, BLL rejects.

**Doc nuance for reviewers:** method comment at lines 91–93 says caller AssigneeCode is “ignored and overwritten”; implementation **fail-closes to empty** on mismatch *before* overwrite. Behaviour is stricter than the “ignore” wording; tests assert empty.

---

### M-4 — Regression tests (names, type, location)

#### Pure-rule — `tests/ITSM.SupportGroupTests/Program.cs`

| Assertion / method | Type | Covers |
|---|---|---|
| `DecisionAAgentPathAssignmentEligibility` DA-1…DA-5c (≈1190–1222) | Pure-rule | ITSM_Agent-only; Admin alone; both roles; inactive; cross-company; role alone insufficient; claim/reassign gates |
| `DecisionAIneligibleAgentMappingFailsClosed` DA-6/DA-7 | Pure-rule | Mapping fail-closed |
| `DecisionBAssignedDiscoveryWithoutQueueView` DB-6…DB-8b | Pure-rule | My Queue without Queue.View; actor mismatch; All Open requires Queue.View |
| `ReopenOwnershipEligibilityAndFallback` P3 revoked (≈893–898) | Pure-rule | Reopen after role revocation |
| `ActiveAgentLookupCompanyScoped` P2 | Pure-rule | Same-company Active filter (role filter covered in Auth G1-4) |
| `TakeOwnershipPredicate` / `ReassignPredicates` G-14, G-20–G-24 | Pure-rule | Claim/reassign agent-path |

#### Pure-rule — `tests/ITSM.ReopenTests/Program.cs`

| Assertion | Type | Covers |
|---|---|---|
| P3-1 / **P3-1b** (≈201–220) | Pure-rule | Retain eligible ITSM_Agent; **revoked agent → company default** |

#### LocalDB / service-level — `tests/ITSM.AuthorizationIntegrationTests`

| Method | Type | Covers |
|---|---|---|
| `Gate1AdminAloneDeniedOnAgentPath` G1-1/G1-2 | EF6 LocalDB service IT | Admin-only reassign/claim denied |
| `Gate1BothRolesQualifiesThroughAgent` G1-3 | EF6 LocalDB service IT | Both roles via ITSM_Agent |
| `Gate1GetActiveAgentsReturnsOnlyItsmAgents` G1-4 | EF6 LocalDB service IT | Picker same-company ITSM Agents only |
| `Gate1GetAgentQueueActorScoped` G1-5/G1-6 | EF6 LocalDB service IT | Own queue; mismatch empty |
| Existing A-* / B-* claim & reassign suite | EF6 LocalDB service IT | Broader claim/reassign auth (still green) |

Disposable catalog: `AuthDb` → `(localdb)\MSSQLLocalDB` / `AnmolDristi_ItsmAuthorizationIT`. Exit **2** = BLOCKED (no LocalDB); observed exit **0**.

---

## 4. Project inclusion and build / test evidence

### `AnmolDristi.csproj` Compile entries (new sources)

```text
ITSM\BLL\ItsmAgentEligibilityRules.cs
ITSM\BLL\TicketListAccessRules.cs
ITSM\DAL\ItsmAgentRoleLookup.cs
```

(Lines ≈1654–1656 in working-tree csproj.)

### MSBuild (exact command pattern used)

```text
"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" <project>.csproj /p:Configuration=Debug /p:Platform=AnyCPU /v:minimal
```

Projects built:

1. `AnmolDristi\AnmolDristi.csproj` → **exit 0** → `AnmolDristi\bin\AnmolDristi.dll`  
   Warnings: pre-existing CS0168/CS0219/CS0414/CS1998 in non-Gate1 pages; **no Gate 1 compile errors**.
2. `tests\ITSM.SupportGroupTests\ItsmSupportGroupTests.csproj` → exit 0
3. `tests\ITSM.ReopenTests\ItsmReopenTests.csproj` → exit 0
4. `tests\ITSM.AuthorizationIntegrationTests\ItsmAuthorizationIntegrationTests.csproj` → exit 0

**Not performed:** Web Publish, IIS deploy, package publish verification.

### Test commands and results (re-verified during evidence prep)

| Suite | Command | Result | LocalDB? | Skipped/blocked |
|---|---|---|---|---|
| SupportGroup | `tests\ITSM.SupportGroupTests\bin\Debug\ItsmSupportGroupTests.exe` | **All passed** (exit 0) | No | None |
| Reopen | `tests\ITSM.ReopenTests\bin\Debug\ItsmReopenTests.exe` | **All passed** (exit 0) | No | None |
| Auth IT | `tests\ITSM.AuthorizationIntegrationTests\bin\Debug\ItsmAuthorizationIntegrationTests.exe` | **48 passed, 0 failed** (exit 0) | **Yes** disposable LocalDB | None (not blocked) |

Full console capture: `verification-rerun-20261208.log` in this folder.

---

## 5. Read-only consistency audit

### A. `ITSMAdmin` as independent agent eligibility role

| Location | Finding |
|---|---|
| `ItsmAgentEligibilityRules.RoleKeyGrantsAgentAssignment` | **Rejects** non-`ITSM_Agent` keys including `ITSMAdmin` |
| Comments mentioning ITSMAdmin (DispatchService header, SupportGroupRules xml, ItsmTicketAccess header, ItsmAgentRoleLookup header) | Documentation that Admin alone **must not** qualify — not an eligibility grant |
| `SupportGroupConfig.aspx.cs:5` | Unrelated: admin UI permission note (“Closest existing admin permission already granted to ITSMAdmin”) — **not** agent-path assignment |
| Tests DA-1, DA-3b, DA-5c, G1-1, G1-2 | Assert Admin alone fails |

**No production assignment path found that treats ITSMAdmin alone as qualifying.**

### B. Direct Role/UserRole eligibility checks outside `ItsmAgentRoleLookup`

| Scope | Finding |
|---|---|
| `AnmolDristi/ITSM/**` | Only `ItsmAgentRoleLookup.cs` joins `dbo.Role` / `dbo.UserRole` for this decision |
| Non-ITSM RBAC admin/loaders | Present (`BasePage`, `PermissionHelper`, etc.) — **permission loading**, not Gate 1 assignee eligibility |

### C. `GetAgentQueue` with caller-controlled assignee

| Location | Finding |
|---|---|
| `TicketList.aspx.cs:378` | Passes session `workman` + `BuildFilter()` (**no AssigneeCode**) |
| `TicketListService.GetAgentQueue` | Validates/rejects mismatched `filter.AssigneeCode` |
| Auth IT G1-6 | Supplies foreign AssigneeCode → empty |

### D. Calls to `IsEligibleAgentPathAssignee`

See caller table in §3 (SupportGroupRules ×3, ReopenOwnershipRules, ItsmTicketAccess wrapper, tests).

**Note:** `TicketUpdateService` does **not** call `ItsmTicketAccess.IsEligibleAgentPathAssignee` directly; it passes a role Boolean into `CanTakeOwnership` / `CheckReassignTarget`, which call the **pure** predicate. Equivalent gate if the Boolean comes only from `HoldsItsmAgentAssignmentRole` (observed).

### E. Group-less claim / reassign / reopen bypass of centralized rule

| Path | Gate |
|---|---|
| Claim group-less | `CanTakeOwnership` → `IsEligibleAgentPathAssignee` |
| Reassign target group-less | `CheckReassignTarget` → `IsEligibleAgentPathAssignee` |
| Mapping | `IsEligibleAgentMapping` → `IsEligibleAgentPathAssignee` |
| Reopen group-less | `IsPreviousAssigneeEligible` → `IsEligibleAgentPathAssignee` |

No alternate group-less assign/retain path found that skips the predicate while accepting role alone.

### F. Assignment paths bypassing Active or CompanyId

| Path | Active / company enforcement |
|---|---|
| Central predicate | `IsActiveEmployeeOfCompany` |
| Mapping stamp list SQL | `EmployeeStatus = N'Active'` + `CompanyId = @p0` |
| `GetActiveAgents` | Tenant resolve + SQL Active/company + `ActiveAgentLookupRules.IncludeEmployee` |
| Group-owned claim/reassign | Membership + `IsActiveEmployeeOfCompany` (unchanged Decision A group semantics) |

**Audit residual / nuance (not a code change):**

1. `GetAgentQueue` summary comment (“ignored and overwritten”) vs fail-closed empty on mismatch — behaviour is fail-closed; wording slightly inconsistent.
2. `ItsmTicketAccess.IsEligibleAgentPathAssignee(context,…)` is available but production services currently prefer `Holds*` + rules Boolean; still ends in the same pure predicate when wired as implemented.
3. `EmployeeHoldsItsmAgentRole` alone does **not** check Active/company — by design; BLL must combine via centralized predicate (documented on the DAL class).

---

## 6. Known limitations

1. No UAT browser exercise in this evidence task.
2. No UAT/Production database mutation; no migrations applied.
3. No Web Publish / IIS deployment verification.
4. No commit or push; Gate 1 remains **uncommitted** on a dirty tree with unrelated local changes.
5. Auth IT depends on LocalDB availability; this run was not blocked.
6. Gate 1 acceptance / UAT pass are **not** declared.

---

## 7. Explicit non-performance statement (this evidence-preparation task)

During preparation of this package:

- **No** UAT browser test was performed.
- **No** database mutation (UAT/Production/LocalDB schema changes for product) was performed beyond disposable Auth IT create/drop that the existing test harness already executes when the suite runs.
- **No** deployment or Web Publish was performed.
- **No** commit, stage, stash, reset, checkout, or push was performed.
- **No** Gate 1 implementation source files were modified for this evidence task (only evidence artefacts under `docs/06-implementation/evidence-gate1-freebuff-review-20261208/` were written).

---

## 8. Package index

| File | Purpose |
|---|---|
| `ITSM_Gate1_FreeBuff_Handoff.md` | This handoff |
| `ITSM_Gate1_Review_Diff.patch` | Complete Gate 1 diff (17 files) |
| `verification-rerun-20261208.log` | Fresh MSBuild + three suite console evidence |

**Return for independent FreeBuff review — Gate 1 not accepted.**
