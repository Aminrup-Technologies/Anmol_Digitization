# ITSM — Release Project Remediation Report (Step 1)

| Field | Value |
| --- | --- |
| **What** | Isolated worktree project-file remediation: removed three dangling `AnmolDristi.csproj` references that blocked a clean Gate 1 checkout |
| **Why** | Gate 1 commit `6d764b7` registered `ClaimAuditorRouting.cs`, `Development.pubxml`, and `Web.Development.config` in the project file without committing those blobs; clean Compile/RC contract integrity required their removal without touching Sales sources or the dirty primary checkout |
| **When** | 2026-12-09 (owner-authorized Step 1 only) |
| Document type | Execution report (not a commit, not a build certificate, not a Go-Live authorization) |
| Authorization | Project owner, 9 December 2026 — Step 1 only |
| Mode | Isolated worktree edits only; no commit, push, build, publish, SQL, or primary-checkout modification |

---

## 1. Starting baseline and worktree

| Item | Value | Result |
| --- | --- | --- |
| Starting commit (approved) | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` | Confirmed present |
| Starting subject | `feat(itsm): enforce agent eligibility and queue access rules` | Match |
| Primary checkout (untouched) | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` | Branch `cursor/itsm-phase1b-controlled-uat-consolidated` @ `de8de545571e9fee990ce987ce51723b2514adfc` |
| Remediation branch | `release/itsm-project-remediation` | **Created new** (did not exist before this step) |
| Remediation worktree path | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` | Outside primary checkout |
| Worktree HEAD (start = current) | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` | Exact match; **uncommitted** csproj edit only |
| Pre-existing temp worktree at Gate 1 | `%TEMP%\itsm-rc-clean-6d764b7-20261208-181858` (detached, locally dirty csproj) | **Not reused** |

**Discrepancy check:** Primary checkout HEAD (`de8de545`) differs from the Step 1 starting commit (`6d764b7`) by design — primary tip is docs-only ahead of Gate 1. Worktree was created from the approved Gate 1 SHA, not from primary HEAD. No stop condition triggered.

---

## 2. Exact files changed

| Path | Change | In worktree? | Committed? |
| --- | --- | --- | --- |
| `AnmolDristi/AnmolDristi.csproj` | Removed 3 dangling includes (net −4 lines: one Compile + one None + one None block of 3 lines) | Yes | **No** (forbidden this step) |
| `docs/06-implementation/ITSM_RELEASE_PROJECT_REMEDIATION_REPORT.md` | This report (untracked in worktree) | Yes | **No** |

No other files were modified. No Sales routing source, SQL, migrations, `Web.config`, runtime `.cs`, or test sources were added or edited.

---

## 3. Before-and-after project-file references

### 3.1 Verified at baseline `6d764b7` (before)

| Reference as found in csproj | Blob in HEAD? | On disk in clean worktree? | Classification |
| --- | --- | --- | --- |
| `<None Include="Properties\PublishProfiles\Development.pubxml" />` | **No** | **No** | Dangling |
| `<None Include="Web.Development.config">` (+ `DependentUpon` Web.config) | **No** | **No** | Dangling |
| `<Compile Include="ClaimAuditorRouting.cs" />` | **No** | **No** | Dangling |

Note: The authorized task text abbreviated the Development profile as `Development.pubxml`. The **actual** project include is `Properties\PublishProfiles\Development.pubxml`. That is the reference that was removed.

### 3.2 After remediation (worktree working tree)

| Reference | Status |
| --- | --- |
| `Properties\PublishProfiles\Development.pubxml` | **Removed** |
| `Web.Development.config` | **Removed** |
| `ClaimAuditorRouting.cs` Compile include | **Removed** |
| `Properties\PublishProfiles\LIVE.pubxml` / `UAT.pubxml` | **Preserved** |
| `Web.LIVE.config` / `Web.UAT.config` / `Web.Release.config` / `Web.Debug.config` | **Preserved** |
| Gate 1 ITSM Compile includes (e.g. `ItsmAgentEligibilityRules.cs`) | **Preserved** |

Post-edit search for `ClaimAuditorRouting`, `Development.pubxml`, and `Web.Development.config` in the worktree csproj: **no matches**.

### 3.3 Complete diff (`git diff` in worktree)

```diff
diff --git a/AnmolDristi/AnmolDristi.csproj b/AnmolDristi/AnmolDristi.csproj
index aab6e24..f5beebc 100644
--- a/AnmolDristi/AnmolDristi.csproj
+++ b/AnmolDristi/AnmolDristi.csproj
@@ -447,16 +447,12 @@
     </Content>
     <Content Include="PermDump.ashx" />
     <None Include="Properties\PublishProfiles\ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml" />
-    <None Include="Properties\PublishProfiles\Development.pubxml" />
     <None Include="Properties\PublishProfiles\LIVE.pubxml" />
     <None Include="Properties\PublishProfiles\LocalDeploy.pubxml" />
     <None Include="Properties\PublishProfiles\UAT.pubxml" />
     <None Include="Web.Debug.config">
       <DependentUpon>Web.config</DependentUpon>
     </None>
-    <None Include="Web.Development.config">
-      <DependentUpon>Web.config</DependentUpon>
-    </None>
     <None Include="Web.LIVE.config">
       <DependentUpon>Web.config</DependentUpon>
     </None>
@@ -1723,7 +1719,6 @@
       <DependentUpon>SlaConfig.aspx</DependentUpon>
     </Compile>
     <Compile Include="ClaimStatuses.cs" />
-    <Compile Include="ClaimAuditorRouting.cs" />
     <Compile Include="ClaimEditabilityHelper.cs" />
     <Compile Include="SalesApprovalDetailVersionHelper.cs" />
     <Compile Include="SessionHelper.cs" />
```

---

## 4. Why each reference was removed

| Reference | Why removed |
| --- | --- |
| `ClaimAuditorRouting.cs` | Compile include with **no blob at `6d764b7`**. File is Sales TA/DA regional auditor routing, not ITSM Gate 1 runtime. Committed Gate 1 code does not call it. Including it blocks clean-checkout CoreCompile. Untracked Sales source from the primary checkout was **not** copied in. |
| `Properties\PublishProfiles\Development.pubxml` | None include with **no blob at `6d764b7`**. Development publish profile is out of the UAT/LIVE production RC. Live packaging uses `LIVE.pubxml`. |
| `Web.Development.config` | None include with **no blob at `6d764b7`**. Development transform for `ItsmPublicBaseUrl` is out of the production RC. Live packaging uses `Web.LIVE.config`. |

All three were confirmed dangling at the approved baseline before removal. No other project references were changed.

---

## 5. Notification test review

Inspected: `tests/ITSM.NotificationTests/ConfigurationTests.cs` (committed at Gate 1 ancestry via `eae4760`).

| Assertion | Expectation | Effect of this remediation |
| --- | --- | --- |
| R-3 | UAT + LIVE pubxml present; **Development.pubxml absent** from project | **Restored compliance** (include removed) |
| R-6 | Web.UAT / Web.LIVE / Web.Release present; **Web.Development.config absent** | **Restored compliance** |
| R-7 | **ClaimAuditorRouting.cs** not a Compile include | **Restored compliance** |

**Finding:** Gate 1’s project-file additions had **regressed** these notification RC contracts. Removing the three dangling includes realigns the project file with existing test assumptions.

**Test source changes:** **None.** No direct dependency requires editing test files. Tests were **not** executed this step (build/test forbidden).

**No separate test-adjustment approval stop** — adjustment is unnecessary.

---

## 6. Original checkout preservation

| Check | Result |
| --- | --- |
| Primary path | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch / HEAD before | `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545…` |
| Branch / HEAD after | Same |
| Porcelain before vs after | **Identical** — no paths missing, no paths added |
| Primary `AnmolDristi.csproj` | Still contains the three dangling includes (untouched) |
| Primary dirty/untracked Sales + docs files | Preserved |

Primary checkout was not reset, cleaned, stashed, checked out, built, or edited.

---

## 7. Git status and diff summary (remediation worktree)

```
## release/itsm-project-remediation
 M AnmolDristi/AnmolDristi.csproj
?? docs/06-implementation/ITSM_RELEASE_PROJECT_REMEDIATION_REPORT.md
```

- **HEAD:** still `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` (no commit created)
- **Diff scope:** only `AnmolDristi/AnmolDristi.csproj` (plus this untracked report)
- **Branch:** local only; not pushed

---

## 8. Discrepancies, limitations, blockers

| Item | Status |
| --- | --- |
| Clean Compile of this working tree | **NOT VERIFIED** — build forbidden in Step 1 |
| NotificationTests execution | **NOT VERIFIED** — not run |
| Commit of remediation | **Not done** — await further authorization |
| Push / tag / deploy | **Not done** |
| Pre-existing dirty Gate 1 temp worktree | Left as-is; not authoritative |
| Report location | Written **only** in the remediation worktree so the primary checkout stays unchanged |

**Blockers for later steps (informational):** owner must still authorize commit, isolated rebuild/publish, and Live package hashing. Step 1 alone does not produce a release package.

---

## 9. Completion return (Step 1)

1. **Worktree / branch:** `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` on `release/itsm-project-remediation`
2. **Starting HEAD = current HEAD:** `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` (uncommitted csproj remediation on top)
3. **Complete diff:** §3.3 above
4. **Report path:** `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation\docs\06-implementation\ITSM_RELEASE_PROJECT_REMEDIATION_REPORT.md`
5. **Original checkout:** preserved (§6)
6. **Unresolved:** no commit; build/package not run; await further authorization

---

*End of Step 1 report. Stopped pending further owner authorization.*
