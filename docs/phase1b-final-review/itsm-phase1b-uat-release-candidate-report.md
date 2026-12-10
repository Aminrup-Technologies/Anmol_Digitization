# ITSM Phase 1B – UAT Release Candidate Report

**Classification:** Read-only preparation. No commit, push, merge, SQL, migration, configuration edit, or deployment was performed while producing this report.

**Worktree audited:** `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval`  
**Report date:** 2026-12-03

---

## Phase 1 – Repository audit

### 1. Branch, HEAD, working-tree status

| Item | Value |
|------|-------|
| Branch | `cursor/itsm-r6-final-approval-status-22da` |
| Upstream | **None** configured |
| HEAD | `677a87c51098bfe0386686bb191fe31570a86f30` |
| HEAD subject | Fix mapped approver queue visibility (2026-12-01) |
| Dirty tree | **Yes** — R6/R7/TAT corrections uncommitted |
| `git diff --check HEAD` | Clean (exit 0) |

`git status -sb` at audit time:

```
## cursor/itsm-r6-final-approval-status-22da
 M AnmolDristi/AnmolDristi.csproj
 M AnmolDristi/ITSM/BLL/SlaClockService.cs
 M AnmolDristi/ITSM/BLL/SupportGroupRules.cs
 M AnmolDristi/ITSM/BLL/TicketDetailService.cs
 M AnmolDristi/ITSM/BLL/TicketUpdateService.cs
 M AnmolDristi/ITSM/UI/TicketDetail.aspx
 M AnmolDristi/ITSM/UI/TicketDetail.aspx.cs
 M tests/ITSM.ApprovalRulesTests/ItsmApprovalRulesTests.csproj
 M tests/ITSM.ApprovalRulesTests/Program.cs
 M tests/ITSM.SlaTests/ItsmSlaTests.csproj
 M tests/ITSM.SlaTests/Program.cs
 M tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj
 M tests/ITSM.SupportGroupTests/Program.cs
?? AnmolDristi/ITSM/BLL/FinalApprovalStatusRules.cs
?? AnmolDristi/ITSM/BLL/SlaApprovalCompletionRules.cs
?? AnmolDristi/ITSM/BLL/SlaClockPolicyOwnershipRules.cs
?? AnmolDristi/ITSM/BLL/SlaClockResumeRules.cs
?? AnmolDristi/ITSM/BLL/SlaRejectionClockRules.cs
?? AnmolDristi/ITSM/BLL/TicketTatRules.cs
?? AnmolDristi/ITSM/BLL/TicketTatService.cs
?? docs/itsm-r7-tat-metrics-completion.md
?? docs/phase1b-final-review/
```

### 2. Inventory — modified and untracked

**Modified (13 paths vs HEAD):**

| Path | Role |
|------|------|
| `AnmolDristi/AnmolDristi.csproj` | Compile includes for new BLL |
| `AnmolDristi/ITSM/BLL/SlaClockService.cs` | Ownership, resume, multi-clock, calendar consistency |
| `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` | Support-group rule helpers |
| `AnmolDristi/ITSM/BLL/TicketDetailService.cs` | Detail/TAT surface |
| `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` | Lifecycle abort / approval / status |
| `AnmolDristi/ITSM/UI/TicketDetail.aspx` | Label: Response TAT → Closure TAT |
| `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs` | TAT / SLA display wiring |
| `tests/ITSM.ApprovalRulesTests/*` | Release props + tests |
| `tests/ITSM.SlaTests/*` | Release props + ownership/TAT/SC tests |
| `tests/ITSM.SupportGroupTests/*` | Release props + tests |

**Untracked application sources (7):**

- `FinalApprovalStatusRules.cs`
- `SlaApprovalCompletionRules.cs`
- `SlaClockPolicyOwnershipRules.cs`
- `SlaClockResumeRules.cs`
- `SlaRejectionClockRules.cs`
- `TicketTatRules.cs`
- `TicketTatService.cs`

**Untracked docs:** `docs/itsm-r7-tat-metrics-completion.md`, `docs/phase1b-final-review/*` (evidence packages + this report).

**Working-tree diffstat vs HEAD (tracked only):** 13 files, +2294 / −82.

### 3. Complete R6/R7 diff

Authoritative full diff artifact (includes untracked content via evidence packaging):

| Artifact | Path | SHA-256 | Bytes |
|----------|------|---------|-------|
| Latest consistency diff | `docs/phase1b-final-review/itsm-phase1b-snapshot-calendar-consistency.diff` | `02B0D3CD93D69892921F8D2CAB249F05AFB62DB033D54F4DA96D7976C005EA01` | 214327 |

Prior superseded packages in the same folder (correction-pass, ownership, multi-clock, final-review) remain for audit trail; **do not treat older SHAs as the candidate tip.**

### 4. Tests and Release build evidence

Present under `docs/phase1b-final-review/`. Latest verify log:

`itsm-phase1b-snapshot-calendar-consistency-verify.log`

| Suite | Exit | PASS |
|-------|------|------|
| ApprovalRulesTests | 0 | 23 |
| SupportGroupTests | 0 | 42 |
| SlaTests | 0 | 130 |
| **Combined** | | **195** |
| AnmolDristi **Release** (MSBuild 14.0.25420.1) | 0 | build |

Quoted record from package: PASS_COUNTS Approval=23 SupportGroup=42 Sla=130 TOTAL=195.

### 5. PR #257 / #258 / #259 status (observed)

| PR | Title | State | Mergeable | Base → Head | Tip OID |
|----|-------|-------|-----------|-------------|---------|
| [#257](https://github.com/Aminrup-Technologies/Anmol_Digitization/pull/257) | ITSM Phase 1: Fix Tester Findings | OPEN | MERGEABLE | `itsm-stabilization-handover-2026-11-30` → `itsm-category-order-filters` | `d9eaacdffd92ebe260fff9d47454aa883036eaea` |
| [#258](https://github.com/Aminrup-Technologies/Anmol_Digitization/pull/258) | AUTH-1: Mapped Approver Pending Approvals queue visibility | OPEN | MERGEABLE | `itsm-category-order-filters` → `itsm-auth1-approver-queue-visibility-8de5` | `677a87c51098bfe0386686bb191fe31570a86f30` |
| [#259](https://github.com/Aminrup-Technologies/Anmol_Digitization/pull/259) | Improve ITSM mobile responsiveness | OPEN | MERGEABLE | `itsm-auth1-approver-queue-visibility-8de5` → `itsm-mobile-responsive-8de5` | `1ec91ebfe7f5cd647ab529ab6c0eb862843ca275` |

Ancestry (verified):

- `d9eaacd` **is** ancestor of `HEAD` (`677a87c`) → PR #257 content is in this HEAD.
- `677a87c` **is** PR #258 tip **and** this worktree HEAD.
- `1ec91eb` parent = `677a87c`; `HEAD` **is** ancestor of `1ec91eb`; `1ec91eb` is **not** ancestor of `HEAD` → mobile tip is **one commit ahead** of current HEAD and is **absent** from the working-tree tip.

### 6. PR #259 source that must be in the final UAT candidate

Exact files (only these three):

1. `AnmolDristi/ITSM/UI/CreateTicket.aspx` (+57 / −2)
2. `AnmolDristi/ITSM/UI/TicketDetail.aspx` (+74 CSS/`@media` hunks)
3. `AnmolDristi/ITSM/UI/TicketList.aspx` (+166 / −1)

Commit: `1ec91ebfe7f5cd647ab529ab6c0eb862843ca275` — *Improve ITSM mobile responsiveness*.

### 7. Candidate scope coverage matrix

| Required scope | In HEAD `677a87c`? | In deployed tip `1ec91eb`? | In current working tree? |
|----------------|--------------------|----------------------------|---------------------------|
| Existing R1–R10 (handover lineage through stabilization) | Yes (ancestors) | Yes | Yes (on HEAD+) |
| PR #257 corrections | Yes | Yes | Yes |
| PR #258 AUTH-1 | Yes (= tip) | Yes (parent) | Yes |
| PR #259 mobile | **No** | **Yes** | **No** (aspx files lack mobile `@media`) |
| Reviewed R6/R7/TAT corrections | **No** (uncommitted) | **No** | **Yes** (dirty tree) |

**Verdict:** No single existing git SHA currently contains the full intended UAT set. Previously deployed `1ec91eb` does **not** include latest R6/R7/TAT corrections. Current HEAD does **not** include mobile. Working tree has R6/R7/TAT but not mobile.

### 8. Duplicate, conflicting, or missing changes

| Finding | Detail |
|---------|--------|
| **Missing from HEAD** | Entire PR #259 (3 aspx). |
| **Missing from `1ec91eb`** | All uncommitted R6/R7/TAT BLL, UI label, tests, csproj entries. |
| **Overlap file** | `TicketDetail.aspx` — WT renames meta-label at ~line 511 (`Response TAT` → `Closure TAT`); mobile inserts `@media` blocks near lines 14 and ~306. Regions differ; expected merge conflict risk is **low**, but a three-way integrate is still required. |
| **Branch naming** | Branch name implies R6 tip; actual committed tip is AUTH-1; R6/R7 live only in the working tree. |
| **No duplicate committed R6 bodies** | New rule types are untracked single copies; no second conflicting tracked implementation found. |
| **Schema** | WT R6/R7 introduce **no** `.sql` / Migration edits. PR #257’s `itsm_ensure_ticket_statuses.sql` and `Migrations/Configuration.cs` are already in HEAD. |

---

## Phase 2 – Deployment configuration audit (read-only)

| Check | Result |
|-------|--------|
| Target .NET Framework | **v4.8** (`AnmolDristi.csproj` `TargetFrameworkVersion`) |
| MSBuild 14 Release | MSBuild 14.0 present on audit host; latest evidence log shows Release build exit 0 |
| UAT connection / DB identity | Root `Web.config` is a **security boundary** — credentials not reproduced here. Active `DbConn` **Initial Catalog = `AnmolDristi`**. A commented alternate catalog `AnmolDristiDev` exists. Data Source host redacted; **operator must confirm the active entry targets the intended UAT instance before any publish.** |
| Root Web.config / publish profiles | Not modified by this task. Profiles: `LocalDeploy.pubxml` (FileSystem → `D:\DeployPackages`, Release, DeleteExistingFiles=True); `ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml` (MSDeploy to ailqaqc UAT host). |
| Production connection leakage | Do not copy Production secrets into packages. Publish profile sets `UpdateDestWebConfig=False` for DbConn. Still treat local `Web.config` as sensitive; never commit or paste full connection strings. |
| DB publish | **Disabled:** csproj `PublishDatabases=false`; empty `PublishDatabaseSettings` objects; MSDeploy profile `ObjectGroup DbConn Enabled="False"`. |
| Migration / schema for current R6/R7 code | **None required by uncommitted R6/R7/TAT code.** Ops must still ensure UAT already has ITSM objects expected by R1–R10 + PR #257 status ensure script (separate checklist; not re-run here). |
| Authentication / session gatekeeping | ITSM UI continues to require session keys (`WORKMAN` + `USERID` + `BRANCH` on ticket pages; config pages use `USERID`/`BRANCH`). Unchanged by this audit. |
| Application folders / permissions | Attachments resolve under `~/UploadedFiles/ITSM` (`Server.MapPath`); IIS app-pool write permission on that folder remains an ops prerequisite. |
| Attachment upload / retrieval | `AttachmentUploadService` + `TicketAttachmentService`; download via `DownloadAttachment.ashx`; path traversal guarded (`TryCombineUnderRoot`). |
| Notification configuration | `ItsmNotification` enqueues to `dbo.NotificationQueue` (`SourceModule='ITSM'`, `Status='Pending'`). Delivery depends on existing shared mail worker — not altered by R6/R7. |

**No configuration files were changed.**

---

## Phase 3 – UAT release candidate proposal

### 1. Proposed release branch and exact source SHA

| Item | Proposal |
|------|----------|
| Proposed branch name | `cursor/itsm-phase1b-uat-rc-2026-12` *(create only when owner authorizes commit/integrate)* |
| Committed base to start from | Prefer tip **`1ec91ebfe7f5cd647ab529ab6c0eb862843ca275`** (already = AUTH-1 + mobile), **then** apply/commit the current working-tree R6/R7/TAT set |
| Alternate sequence | Commit R6/R7/TAT onto `677a87c`, then cherry-pick or merge `1ec91eb` (resolve `TicketDetail.aspx` label + CSS) |
| **Exact candidate SHA today** | **Not available** — full scope is split across `1ec91eb` + uncommitted working tree. Record the post-integrate commit SHA only after an authorized commit. |
| Working tree to preserve | `Anmol_ITSM_R6_FinalApproval` dirty state must not be reset/cleaned/stashed |

### 2. PR dependency and merge sequence

Recommended merge order (do not execute in this task):

1. **#257** → base handover  
2. **#258** AUTH-1 (depends on #257 tip)  
3. **#259** mobile (depends on #258 tip = `677a87c`)  
4. **R6/R7/TAT** as a new PR/commit **after** #259 (or stacked commit on `1ec91eb`) so mobile aspx and Closure TAT label coexist  

PRs #257–#259 were **not** modified by this audit.

### 3. Full file inventory (candidate contents)

**From PR stack through `1ec91eb`:** all committed ITSM Phase 1B lineage including #257/#258/#259 files.

**Plus working-tree R6/R7/TAT (must be committed for UAT):** the 13 modified paths and 7 new BLL files listed in Phase 1 §2; optional docs under `docs/phase1b-final-review/` and `docs/itsm-r7-tat-metrics-completion.md`.

### 4. Build and test evidence

| Evidence | Reference |
|----------|-----------|
| Combined tests | 195 PASS (23+42+130) |
| Release build | MSBuild 14, exit 0 |
| Diff SHA-256 | `02B0D3CD93D69892921F8D2CAB249F05AFB62DB033D54F4DA96D7976C005EA01` |
| Package | `itsm-phase1b-snapshot-calendar-consistency-package.md` |

**Limitation:** Evidence validates the **current dirty tree on `677a87c`**, not a tree that already contains `1ec91eb` mobile hunks. After integrating mobile, re-run MSBuild Release + the three test projects before UAT sign-off.

### 5. Configuration / deployment checklist (ops)

- [ ] Confirm active `DbConn` points at **UAT** catalog `AnmolDristi` (host verified by operator; secrets not logged).
- [ ] Publish with DB publish **off**; do not enable EF migration publish.
- [ ] Prefer FileSystem package (`LocalDeploy` → `D:\DeployPackages`) or MSDeploy to **ailqaqc** only — not Production.
- [ ] Ensure `UploadedFiles/ITSM` exists and is writable by the app pool.
- [ ] Confirm `dbo.NotificationQueue` consumer is running in UAT.
- [ ] Smoke: session gate (login → Create / List / Detail), attachment upload/download, approval queue (AUTH-1), mobile layout breakpoints, Closure TAT / fail-closed SLA behaviour.
- [ ] Keep Production IIS site and Production DB untouched.

### 6. Database compatibility statement

Uncommitted R6/R7/TAT corrections are **application-layer only** (rules, clock validation, UI label/code-behind, tests). They do **not** introduce new tables, columns, or EF migrations in the working tree.

UAT must already satisfy the schema/seed expectations of the committed Phase 1B stack through AUTH-1 (including any prior application of PR #257 `itsm_ensure_ticket_statuses.sql` if that environment had not received it). **This audit did not execute SQL and did not verify live UAT schema.**

### 7. Rollback plan

1. **App-only rollback:** redeploy the last known-good UAT package (if UAT currently runs `1ec91eb`, that remains the documented prior mobile candidate; it lacks R6/R7 corrections).
2. **Do not** reverse-migrate DB for this candidate (no R6/R7 schema delta).
3. Preserve `UploadedFiles/ITSM` and `NotificationQueue` rows; rollback is binary/site swap, not data wipe.
4. Record the failed candidate SHA and package path before replacing files (`DeleteExistingFiles=True` on LocalDeploy — take a filesystem backup first).

### 8. Outstanding UAT requirements

- Authorize commit of R6/R7/TAT working-tree sources.
- Integrate PR #259 (`1ec91eb`) with that commit; resolve `TicketDetail.aspx` if needed.
- Create proposed release branch; record **exact** candidate SHA.
- Re-validate: MSBuild 14 Release + 195 (or updated) tests on the **integrated** tree.
- Operator confirmation of UAT `DbConn` identity and attachment folder ACLs.
- Functional UAT script covering AUTH-1 queue, mobile pages, final approval / rejection clock behaviour, TAT multi-clock fail-closed cases.
- Owner decision on merge of OPEN PRs #257–#259 into the long-lived integration branch (out of scope for this read-only pass).

### 9. Known limitations

- Full UAT scope is **not** on one SHA today.
- Test evidence predates mobile integrate.
- Live UAT/Production DB state was **not** queried.
- `Web.config` host is non-private-range by simple classifier; identity confirmation is an **owner** step.
- Branch has no remote upstream; push is not prepared.
- Independent review passed on R6/R7 source; this report does not re-certify product UAT sign-off.

### 10. Production untouched — confirmation

During this preparation:

- No deployment to any environment.
- No SQL execution or migration.
- No publish.
- No commit, push, merge, reset, clean, stash, or branch switch.
- No edits to PRs #257–#259.
- No modifications to `Web.config` or publish profiles.

**Production remains untouched.**

---

## Stop

Read-only UAT release-candidate report complete. Next actions require explicit owner authorization (commit / integrate / deploy).
