# IR/SR UAT Deployment Readiness Assessment

| | |
| :--- | :--- |
| **Executive verdict** | **CONDITIONAL** |
| **Target** | `https://appsuat.anmolindustries.com` |
| **Scope** | Incident (IR) and Service Request (SR) only — **CR parked / out of scope** |
| **Branch** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| **HEAD** | `783846816e7c4b8617c743f97be82e576ab73843` |
| **Assessed** | 04-Dec-2026 (read-only; no deploy, no DB write, no Git mutation) |

## Executive summary

Application and automated routing rules for Phase E company-wide IR/SR create/dispatch are present in the working tree; Release DLL SHA matches the approved identity; SupportGroup rule tests pass. **Controlled UAT deployment is not READY** until: (1) F1.3 DBA SQL is applied under maintenance, (2) Phase E app is published to appsuat, and (3) F2 operator gates (backup, IIS quiet window) are confirmed. CR remains parked.

---

## 1. Repository verification

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Branch | **PASS** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | **PASS** | `783846816e7c4b8617c743f97be82e576ab73843` |
| No overwrite of prior work | **PASS** | Assessment did not stage/commit/reset/stash/clean; `Web.config` still modified |
| Modified tracked (sample) | Recorded | Phase E ITSM BLL/UI/entities, `AnmolDristi.csproj`, `Web.config`, publish `.user`, `tests/.../Program.cs` |
| Untracked SQL | Recorded | `AnmolDristi/Database/itsm_company_wide_category_routing.sql` + `_ROLLBACK.sql` (F1.3) |
| Untracked EF migration | Recorded | `202612041200000_CompanyWideCategoryRouting.*` — **not** for appsuat apply |
| Untracked UAT pack | Recorded | `docs/06-implementation/phase-e-company-wide-routing-uat/` |

---

## 2. IR/SR implementation verification (source)

### Create path

| Concern | Path | Finding |
| :--- | :--- | :--- |
| UI create | `AnmolDristi/ITSM/UI/CreateTicket.aspx` (+ `.cs`) | Shared create surface for request types |
| Persist | `AnmolDristi/ITSM/BLL/TicketService.cs` `CreateTicket` | Requires Active requester + CompanyId; company-scoped `ResolveDispatch`; fail-closed before number/audit/approval persist |
| Dispatch | `AnmolDristi/ITSM/BLL/DispatchService.cs` + `SupportGroupRules.cs` | Phase E: eligible agent → eligible group → company default → fail; no BranchId routing input |
| Branch storage | `TicketService.CreateTicket` | `Tickets.BranchId` retained for reporting only |

### Queues / assignment / process

| Concern | Path | Finding |
| :--- | :--- | :--- |
| List / open queue | `TicketListService.cs` | Company-scoped open list; mapping-aware visibility |
| Detail / process | `TicketDetailService.cs`, `TicketUpdateService.cs` | Process uses `CanProcessTicket`; mapped-agent / group-member checks company-scoped |
| Claim / assign / reassign | `SupportGroupRules.cs` | Claim/assign/reassign helpers; peer reassign covered by automated tests |
| State map | `TicketWorkflow.cs` | New/In Progress/On Hold/Resolved/Closed/Cancelled/Pending Approval transitions |
| Rejection | `TicketUpdateService.RejectTicket` | Mandatory non-blank reason ≤500 chars; audit + SLA hooks |
| Audit | `TicketService` create + `TicketUpdateService` mutations | `TicketAuditLogs` written with CompanyId |

### Approvals (IR/SR)

| Concern | Path | Finding |
| :--- | :--- | :--- |
| Seeding | `ApprovalAuthorityRules.ResolveSeedingFlags` | SR uses ReportingManager when flags require; IR flag-driven; **CR path exists but CR UAT parked** |
| Approve/Reject | `TicketUpdateService` | Pending `TicketApprovals` rows; terminal status via `RejectionStatusRules` |

### Tenant isolation / permissions

| Concern | Path | Finding |
| :--- | :--- | :--- |
| Ticket tenant | `Ticket.CompanyId` snapshot; detail/list filter on actor company | Present |
| Access | `ItsmTicketAccess.cs` | Mapped-agent / permission gates |

### Incomplete / blocked (not “broken code”, operational blockers)

1. **Company default / IT HOD** — no active `IsCompanyDefault` group; ROUTE-01 expects fail-closed until HOD roster approved (`04-uat-test-register.md`).
2. **Live peer-reassign UAT** — Group 1 sole member AHO523; live second-member scenario blocked; automated reassign tests PASS.
3. **Phase E schema not yet applied on appsuat** — F2 observed pure baseline (quoted); app expecting CompanyId on mappings / company-wide indexes needs DBA script first.
4. **CR** — intentionally out of scope this cycle.

No incomplete IR/SR create/dispatch code path was identified that would silently orphan tickets under Phase E rules (fail-closed before persist).

---

## 3. Build and automated tests

### Release DLL identity (this assessment)

| Item | Value |
| :--- | :--- |
| Path | `AnmolDristi\bin\AnmolDristi.dll` |
| SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` |
| Match expected | **PASS** |
| Size / stamp | 3,614,720 bytes; `2026-12-04 10:46:18` local |

### Prior Release web build (quoted record)

- Log: `docs/06-implementation/phase-e-company-wide-routing-build.log`
- Outcome: project built to `AnmolDristi\bin\AnmolDristi.dll`
- Warnings: multiple pre-existing CS0168/CS0219/MSB3305 (zkemkeeper COM) — **not treated as IR/SR blockers**
- This assessment did **not** re-run full AnmolDristi Release MSBuild (avoids touching publish/Web.config state beyond existing WT)

### Automated tests run this assessment

```text
MSBuild=C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe
msbuild tests\ITSM.SupportGroupTests\ItsmSupportGroupTests.csproj /p:Configuration=Release /v:m /nologo
→ ItsmSupportGroupTests -> ...\bin\Release\ItsmSupportGroupTests.exe

ItsmSupportGroupTests.exe
→ All ITSM Phase E support-group tests passed.
```

Failures: **none**. Coverage: group mapping shapes, TL/membership, claim/assign/reassign, cross-company denial, Pending Approval assignee rules — **not** full UI/E2E IR/SR.

---

## 4. Database readiness (no connection this assessment)

### Phase E migration artefacts

| Artefact | Role for appsuat |
| :--- | :--- |
| `AnmolDristi/Database/itsm_company_wide_category_routing.sql` (F1.3) | **Approved apply** (DBA only) |
| `..._ROLLBACK.sql` (F1.3/F1.3.1) | Rollback companion |
| EF `202612041200000_CompanyWideCategoryRouting` | **Excluded** on same DB |

F2 (quoted): live UAT DB was still **baseline** (no Phase E columns; fingerprint matched 04-Dec). Re-check immediately before apply.

### Objects IR/SR depend on (non-exhaustive)

- `itsm.Tickets`, `itsm.TicketAuditLogs`, `itsm.TicketApprovals`, `itsm.TicketStatuses`
- `itsm.MST_SupportMapping`, `MST_SupportGroup`, `MST_SupportGroupMapping`, `MST_SupportGroupMember`
- Taxonomy: `MST_Category` / `MST_SubCategory` / `MST_Item`, `MST_RequestType`, impact/urgency/priority
- `dbo.MST_UserMaster`, `dbo.MST_Branch`
- After Phase E apply: Mapping.CompanyId NOT NULL, group `IsCompanyDefault`, GroupMapping.ItemId, company-scoped unique indexes, nullable BranchId on routing tables

### Prerequisites before IR/SR cutover

1. Fresh pre-cutover checklist (`01-pre-migration-reconciliation.md`).
2. Set `@ExpectedServerName`, `@ExpectedDatabaseName`, `@ConfirmMaintenanceWindow=1`.
3. Platform backup + apply F1.3 DBA script only.
4. Post-apply checks (`03-post-migration-verification.md`).
5. Do **not** EF Update-Database / fabricate `__MigrationHistory`.

---

## 5. Deployment readiness

| Item | Finding |
| :--- | :--- |
| Site | `appsuat.anmolindustries.com` |
| Package | Deploy Release output whose DLL SHA matches above; do **not** use stale `obj\Release\Package\PackageTmp` (different hash recorded in F2) |
| `Web.Release.config` | Generic transform template only — **does not** retarget appsuat connection strings |
| `Web.config` | Local WT modified; **security boundary** — operator must ensure IIS site points at approved UAT DB without committing secrets |
| Publish profiles | `ailqaqc...pubxml` present; appsuat publish is operator-owned (not executed here) |
| Session / auth | Existing AnmolDristi login/session model (shared host) — no Phase E change claimed in this assessment |
| F2 gates | Maintenance window, IIS app-pool stop/start, DBA backup/recovery still **PENDING** |

---

## 6. IR/SR UAT test checklist (CR excluded)

Operator-owned; no PASS claimed here. Aligns with `04-uat-test-register.md`.

### IR — agent route

| ID | Check |
| :--- | :--- |
| IR-01 | Create IR Storage→NAS→New Shared Storage → Assignee `AHS1767`, SupportGroupId null |
| IR-02 | Ticket + agent CompanyId = 1094; cross-branch OK |
| IR-03 | Assignee queue visibility + process actions |
| IR-04 | Valid transitions Resolve ↔ reopen ↔ Close per `TicketWorkflow` |
| IR-05 | Ticket BranchId = requester reporting branch (not routing input) |

### SR — group route + approvals

| ID | Check |
| :--- | :--- |
| SR-01 | Create SR under Server parent → SupportGroupId `1`, Assignee null |
| SR-02 | Manager (+ IT Head if configured) approval rows seeded |
| SR-03 | Approvals complete; group ticket remains claimable |
| SR-04 | AHO523 claim → Assignee set; status not auto In Progress from claim alone |
| SR-05 | Process through resolve/close |
| SR-06 | Historical Group 1 tickets unchanged |

### Routing / rejection / audit / isolation

| ID | Check |
| :--- | :--- |
| ROUTE-01 | Unmapped taxonomy, no company default → clear error; **zero** new ticket/approval/audit |
| REJ-01 | Approver reject with blank reason → blocked |
| REJ-02 | Reject with reason → terminal status + audit |
| AUD-01 | Create/update/reject actions appear in audit history |
| ISO-01 | Actor of other company cannot open/process ticket |
| TR-01 | Invalid status jump rejected by workflow |
| TR-02 | Valid New→In Progress→Resolved→Closed path |

### Explicitly out of scope / blocked

| ID | Reason |
| :--- | :--- |
| CR-* | Parked |
| PEER-REASSIGN-LIVE | Only one Group 1 member |
| HOD-DEFAULT | Roster outstanding |
| PAN-INDIA | Group 2 must stay inactive |

---

## 7. Blocking issues and next actions

### Blocking for “READY”

1. Phase E **DBA SQL not applied** on appsuat (F2 baseline observation; re-verify before apply).
2. Phase E **app not deployed** to appsuat under this assessment.
3. F2 **operator gates** (maintenance, IIS, platform backup/recovery) still pending.
4. Owner **named-environment write authorisation** for apply + IIS publish.

### Non-blocking / known limits

- HOD company-default and live peer-reassign UAT scenarios blocked by roster/membership.
- Full web Release rebuild not re-run in this pass; DLL SHA verified on existing Release output.
- No live IR/SR ticket execution by agent (forbidden).

### Recommended next sequence

1. Owner confirms F2 gates + maintenance window.  
2. DBA applies `itsm_company_wide_category_routing.sql` (F1.3) only.  
3. Post-migration verification.  
4. Deploy matching Release DLL to appsuat.  
5. Execute IR/SR checklist above; leave CR parked.  
6. Keep `_bak_*` / `_migmeta_*` until acceptance.

---

## Confirmation

No database connection/SQL execution, IIS deployment, Git stage/commit/reset/clean/stash, application/SQL edits (other than this report), or production access were performed. CR remains parked. Pre-existing working-tree modifications were preserved.
