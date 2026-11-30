# ITSM R7 SLA Config — FreeBuff Fourth Independent Review

| | |
| :--- | :--- |
| **Reviewer** | FreeBuff (independent, read-only) |
| **Date** | 2026-11-29 |
| **Branch / HEAD** | `cursor/itsm-category-order-filters` @ `babcdcb` + dirty working tree |
| **Mode** | Read-only. No edits, no commits, no SQL, no DB connection, no build, no test run. `AnmolDristi/Web.config` not read. |
| **Pass** | Fourth review: are the third-review corrections closed? |
| **Post-review note** | After this report was delivered, the implementing agent applied N1 (menu gate reorder) and N4 (checklist split-path wording). Those edits are **not** part of the evidence FreeBuff inspected. A fifth narrow pass should re-verify N1/N4 only. |

## Overall verdict: **FAIL** (narrow)

Items 1, 4, 5 and 6 are addressed in the working-tree source. Two mandatory items are not fully closed:

- **Item 3:** a user with only the View key still sees the SLA Config link, which always ends in Access Denied (N1).
- **Item 2:** the checklist calls the split permission-script path "equivalent", but that path silently skips grants when `ITSMAdmin` is missing (N4).

Both fixes are small. A fifth, narrow pass should confirm them.

No PASS is recorded for build, unit-test execution, or database concurrency. None of these were run by this reviewer.

---

## Finding-by-finding disposition

### 1. CreatePolicy pre-persist ambiguity gate — **Addressed** (with accepted limitation)

What the code does:

- **Window-aware detection.** `DetectAdminAmbiguity` skips pairs whose windows do not overlap.
  - `SlaPolicyRules.cs` L207–210 calls `ApplicabilityWindowsOverlap` (L236–246), which uses `EffectiveWindowsOverlap` (L260–269).
  - Both bounds are inclusive. This matches runtime `IsPolicyEffectiveAt` (L274–278) and the bind filter at `SlaClockService.cs` L87–89.
- **Candidate carries its window.** `SlaPolicyAdminService.cs` L532–538 builds the candidate with `PolicyId = 0`, `PolicyEffectiveFrom = now` and `PolicyEffectiveTo = null`. Existing rows carry their policy windows (`LoadActiveApplicabilityRows` L1657–1674).
- **No sentinel ids in messages.**
  - `FormatPolicyRef` (`SlaPolicyRules.cs` L252–255) maps any non-positive id to "the new policy".
  - The only remaining `MinValue` use in `ITSM/` is `DateTime.MinValue`, as the open-start default (`SlaPolicyRules.cs` L243–244). It never appears in a message.
- **Validation before persistence.**
  - The gate runs at L539–545, before `SlaPolicies.Add` / `SaveChanges` at L558–559.
  - Early `return Fail(...)` inside `using (transaction)` disposes without commit.
  - `catch { Rollback(); throw; }` is at L583–587.
  - `LockCompanyPolicies` runs first, at L491.
- **Tests.** Program.cs L533–612 cover:
  - 34: overlapping windows rejected, and the message contains neither `int.MinValue` nor a sentinel.
  - 35: disjoint windows accepted.
  - 35b: a current window that ends before a future policy starts is accepted.
  - 36 to 36c: `FormatPolicyRef`.

Caveats:

- **Tests cover the rule, not the service.** The test project compiles only `SlaPolicyRules.cs` and `SlaBusinessTimeCalculator.cs` (`ItsmSlaTests.csproj` L29–31). No test runs `CreatePolicy` itself.
- **The new gate message is unreachable for this case.** In production, the older company-wide overlap check at L511–527 runs first. It returns "An active company-wide policy already covers this effective window." So the gate's "Ambiguous … the new policy" message is never shown for company-wide versus company-wide. In `CreatePolicy`, the gate's only added effect is N3.
- **Accepted limitation: no future-dated creation.** `CreatePolicy` always sets `EffectiveFrom = now` and `EffectiveTo = null` (L553), and `UpdatePolicy` never edits either field. "Disjoint" creation is therefore only reachable against windows that have already expired (`EffectiveTo < now`, set outside the app). An existing future-dated open-ended policy correctly blocks creation. Creating a future-dated policy is not a feature. If it is required, the owner must decide that (see Owner decisions).

### 2. Deployment checklist — **Partially addressed**

| Requirement | Status | Evidence |
| :--- | :--- | :--- |
| SQL-package path requires `itsm_catalog_display_order.sql` first | Addressed | Checklist L11–17 and L21. The package really is one batch with no `GO`: SortOrder `ALTER` at L1–6 and `UPDATE … SortOrder` at L15–19 share a batch, so a fresh DB hits Msg 207. The prerequisite uses separate `GO` batches (`itsm_catalog_display_order.sql` L21–96). |
| Paths not described as interchangeable | Addressed | Checklist L19 ("not interchangeable for SortOrder"); caution table L55. |
| App-pool recycle and sign-out/sign-in | Addressed | Checklist L33–36 and L58. Matches code: the static `_permissionKeysCache` (`PermissionHelper.cs` L117–153) needs a recycle; session `PH_UserPermSet` (`PermissionHelper.cs` L26, `BasePage.cs` L15) needs re-login. |
| Explicit `ITSMAdmin` check before grants; fail closed | **Partial** | `itsm_r7_sla_tat.sql` L32–43 checks and raises `RAISERROR` severity 16, then `RETURN`, before the grants at L45–63: addressed for the companion script. But checklist L29 calls the split path "Equivalent", and `itsm_role_permissions.sql` L82–85 is `IF @AdminRoleId IS NOT NULL BEGIN … END`, which skips silently. See N4. |

### 3. View versus Manage mismatch — **Not closed** (see N1)

The chosen design is "Manage gates both menu and page". The page side is correct:

- `SlaConfig.aspx.cs` L34–37 checks Manage in `Page_Load`.
- Every handler re-checks with `EnsureManagePermission` (L48, 75, 103, 167, 183, 228, 283, 318, 344, 393, 428, 477, 529).
- `EnsureManagePermission` (L813–817) returns `HasPermission`, so no BLL call runs after the redirect.

The menu side is wrong. The gate at `Dristi.Master.cs` L266–270 reads `ITSM_SlaConfig.Visible`, which depends on the parent's visibility. The parent `ITSM_Module` is only forced visible afterwards, at L272–273. The result: a user who holds `UI.ITSM_SlaConfig.View` but not `UI.ITSM_Module.View` sees the link with no Manage check. That includes the "View-only" user the checklist smoke test describes at L63. Details are in N1.

### 4. `ExecuteManageMutation` — **Addressed** (removed)

- `git grep ExecuteManageMutation HEAD` and a working-tree `rg` both return nothing, so the helper is gone from source and tests.
- No test claims to certify a permission gate. The tests cover pure rules only.
- Production handlers call `EnsureManagePermission` directly; see item 3 for the list.

### 5. Ambient-transaction guard on `SlaCalendarConcurrency` — **Addressed** (code inspection only)

- `RequireAmbientTransaction` (`SlaCalendarConcurrency.cs` L73–88) throws `ArgumentNullException` for a null context. It throws `InvalidOperationException`, with a message naming the operation, when `Database.CurrentTransaction == null`. This happens before any `.UnderlyingTransaction` access, so there is no null-reference crash.
- Both public entry points call it first (L29 and L52).
- The ticket bind path checks before calling (`SlaClockService.cs` L135–139). Its caller runs inside a transaction (`TicketService.cs` L87, L338–339).
- No executable test covers this, because the test project does not compile EF code.
- A `TransactionScope`-only caller would throw. That is fail-closed and acceptable.

### 6. `CreateCalendar` transactional; time zone validated first — **Addressed** (residuals N5, N6)

- The time zone and default hours are validated before any `DbContext` or transaction exists (`SlaPolicyAdminService.cs` L387–397). `ValidateWorkingCalendar` resolves `FindSystemTimeZoneById` and maps `TimeZoneNotFound` / `InvalidTimeZone` to messages (`SlaBusinessTimeCalculator.cs` L95–106, L371–377).
- The calendar, version and hours inserts run in one `ReadCommitted` transaction with commit or rollback (L399–452). A failure leaves no partial calendar.
- No executable test covers this.

---

## New findings

| ID | Severity | Finding |
| :--- | :--- | :--- |
| **N1** | **Medium** (blocks item 3) | **The Manage menu gate is skipped when the parent menu is hidden.** In `Dristi.Master.cs` L266, `ITSM_SlaConfig.Visible` is the ASP.NET `Control.Visible` getter, which returns `false` whenever any parent is invisible. `ITSM_SlaConfig` (`Dristi.Master` L657) is a server child of `ITSM_Module` (L651). `UI.ITSM_Module.View` is a registered key (`itsm_navigation_permissions.sql` L17–22), so `ApplyRecursive` (`PermissionHelper.cs` L79–89) hides `ITSM_Module` for users without it. It also sets `ITSM_SlaConfig`'s own flag to `true` when the user has `UI.ITSM_SlaConfig.View`. The L266 condition is then false, the Manage check is skipped, and L272–273 force `ITSM_Module.Visible = true`. The link renders without Manage and always ends in Access Denied. A user granted only `UI.ITSM_SlaConfig.View`, as in checklist L63, triggers this. **Fix:** move the SLA block after `ITSM_Module.Visible = true`, or compute visibility directly as View permission AND Manage permission. Page authorization is unaffected; this is a UX and spec defect, not a bypass. |
| **N2** | **Medium** | **Reactivating a policy skips the full ambiguity gate and the company lock.** `UpdatePolicy` (L640–740) checks only company-wide overlap (L699–724). It has no transaction and does not call `LockCompanyPolicies`. `LoadActiveApplicabilityRows` filters `a.Policy.IsActive` (L1645), so an inactive policy's dimension rows are invisible to `AddApplicability` for other policies. Reactivating it can introduce a same-score ambiguity between compatible rules. Ticket bind then returns null (`SlaClockService.cs` L105–110), and the ticket is created with no SLA clocks and no visible error (`TicketService.cs` L338–344). This may overlap an earlier review's scope; the owner should confirm whether it is known. |
| **N3** | Low | **The ambiguity gate is not limited to the candidate row.** `ValidateApplicabilityCandidate` runs `DetectAdminAmbiguity` over all existing rows plus the candidate (`SlaPolicyRules.cs` L322–323). Any existing ambiguity between two unrelated policies (for example from N2 or SQL-seeded data) blocks every `CreatePolicy` and `AddApplicability`. The error message names policies the admin is not editing. It fails closed, but the UX is confusing. |
| **N4** | Low (blocks item 2) | **The checklist overstates the split path and the exit-code behaviour.** Checklist L29 calls `itsm_navigation_permissions.sql` + `itsm_role_permissions.sql` "Equivalent". The role script skips silently when `ITSMAdmin` is absent (L85) and was not changed. The checklist should say plainly that this path is **not** fail-closed, or remove it. Also, the "non-zero" exit claimed at L28 depends on the client: `sqlcmd` without `-b` returns 0 after a severity-16 `RAISERROR`. Finally, permission keys are seeded in earlier batches (L14–30) before the role check, so a role-missing run leaves keys with no grants. The script's message states this honestly. |
| **N5** | Low | **Concurrent `CreateCalendar` calls can create duplicate names.** The name check (L404–407) runs under `ReadCommitted` with no lock. The DDL package has no unique index on `MST_SlaCalendar(CompanyId, Name)` (package L70–82; only `IX_MST_SlaCalendar_Company`). Policy names are protected by `LockCompanyPolicies`, but no unique index backs them either (L128–144). |
| **N6** | Low | **`EnsureGenericExample` is not atomic.** Calendar, policy and pause statuses are saved in three separate transactions (L290–347). If the process fails after the policy is created but before pause statuses are saved, a re-click returns "already on file" (L317–322) and never adds the `On Hold` pause. |
| **N7** | Low / ops | **The SQL DDL package has no transaction.** It is one batch with no `BEGIN TRAN` or `XACT_ABORT` (package L1–249). A failure partway through leaves a partial schema with no `__MigrationHistory` row. Checklist L23 says not to run it twice, but gives no recovery or rollback guidance. |
| **N8** | Info | **Checklist precision.** L47 says "Manage is the gate for both menu and page". The menu actually needs `UI.ITSM_SlaConfig.View` and Manage together: the markup defaults to `visible="false"` and is then filtered by `ApplyRecursive`. Separately, `RequirePermission` sets 403 and then redirects with 302 to `AccessDenied.aspx` (`BasePage.cs` L256–259), so the smoke test at L64 will see a redirect, not a raw 403. |

---

## Remaining risks and owner decisions

- **Database concurrency is unverified.** The `UPDLOCK, HOLDLOCK` behaviour of `LockCompanyPolicies` and `LockCalendarVersionRange` was not tested against any authorized database. That includes key-range locking on `IX_MST_SlaPolicy_Company` and `IX_CalendarId`, the plan choice (seek versus scan, which could serialize across companies), mutual exclusion between concurrent calls, and deadlock behaviour against ticket bind. **No PASS is claimed for database concurrency.**
- **Build and tests are unverified.** Building and running `ItsmSlaTests` would write `bin/` and `obj/` output, so this reviewer did not do either. Expected results for tests 34–36 are from reading the code only.
- **Owner decision: future-dated policies.** Is creating a future-dated policy a requirement? It is not currently possible (item 1 limitation).
- **Owner decision: SQL package.** Keep the SQL package as "prerequisite required", or split it into `GO` batches?
- **Owner decision: permission scripts.** Keep the split permission path, or retire it in favour of `itsm_r7_sla_tat.sql`?
- **Owner decision: reactivation.** Should `UpdatePolicy` reactivation run the full gate under the company lock (N2)?
- **Working tree contains files that must not ship.** `AnmolDristi/Web.config` and the `.pubxml.user` publish profile are modified. Neither was read or assessed, and neither belongs in this change set (AGENTS.md §3.4).

## Working-tree integrity

`git status --short` was captured before and after the review. Both runs show the same 14 modified and 6 untracked paths at HEAD `babcdcb`. This reviewer made no changes.

## Readiness recommendation

**Do not close the third-review set yet.** Required before a fifth, narrow pass:

1. Fix N1 by reordering or rewriting the menu gate in `Dristi.Master.cs`, then do the manual smoke check for a View-only user.
2. Fix N4 by rewording checklist L28–29.
3. Make an owner decision on N2.

N3 and N5–N8 can be tracked as follow-ups. Before release, the database concurrency claims need a test against a named, authorized environment.
