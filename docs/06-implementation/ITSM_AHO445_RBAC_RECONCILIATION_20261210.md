# ITSM LIVE — AHO445 RBAC deployment evidence reconciliation

**Status:** read-only reconciliation · awaiting owner approval · no remediation executed  
**Reconciliation date (local):** 2026-12-10  
**Compared sources:**
- Quoted record: `docs/06-implementation/ITSM_LIVE_ADMIN_AHO445_EXECUTION_EVIDENCE_20261210.md` (git commit `83bd715b776fad5f556317385340420892f03d47` on `docs/itsm-live-remediation-into-primary`; **not present on current checkout branch** `Aug26_AILWorks_AmimnrupSupport`)
- Prior audit: `docs/06-implementation/ITSM_AHO445_LIVE_CONFIG_ACCESS_AUDIT.md`
- Fresh LIVE reads via `user-AnmolDristi-LIVE-Reader`

**Safety:** SELECT-only. No INSERT/UPDATE/DELETE. No role or permission modifications. No source package edits. No deployment. Pre-existing working-tree changes preserved.

---

## 0. Verdict

| Question | Answer |
| --- | --- |
| Same SQL Server / database as the evidence record? | **Yes** — `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` |
| Was the earlier evidence an incorrect postflight / wrong database? | **No** — assignment to UserRoleId **984** **did occur** on this LIVE database |
| Why does current audit show no ITSMAdmin on AHO445? | **Later same-day Admin Panel REVOKE** removed UserRoleId 984 |
| Is a new ITSMAdmin assignment necessary? | **Yes, if the intended model is AHO445 holding RoleId 18.** Effective config access still works today via SuperAdmin’s twelve ITSM grants. |
| Exact safe next action | Owner-approve a **minimal re-assignment only** of `ITSMAdmin` to UserId 48. **Do not re-run** the full Admin package stages 02–04. |

---

## 1. Connection / environment identity (no credentials)

| Field | Observed now |
| --- | --- |
| MCP namespace | `user-AnmolDristi-LIVE-Reader` |
| Named connections in MCP | none (`defaultConnection` only) |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristi` |
| SQL Server edition (test_connection) | SQL Server 2019 Express (RTM 15.0.2000.5) |
| Login / db user (identity only) | `sa` / `dbo` |
| DB status / access | `ONLINE` / `MULTI_USER` |
| Contrast (not used for this LIVE check) | `user-AnmolDristi-UAT-Reader` resolves to **`AnmolDristiDev`** on the same instance |

Evidence document §3 named the same server and database. This reconciliation is **not** a wrong-database false negative.

---

## 2. Current LIVE state (fresh read)

### 2.1 AHO445 identity

| Field | Value |
| --- | --- |
| UserId | 48 |
| EmployeeCode | AHO445 |
| CompanyId | 1094 |
| EmployeeStatus | Active |

### 2.2 Current UserRole assignments for UserId 48

| UserRoleId | RoleId | RoleKey | AssignedAtUTC |
| ---: | ---: | --- | --- |
| 15 | 1 | SuperAdmin | 2026-06-15T09:15:17.789Z |

Only one role. **No ITSMAdmin row.**

### 2.3 RoleId 18

| Field | Value |
| --- | --- |
| RoleId | 18 |
| RoleKey | ITSMAdmin |
| RoleName | ITSM Admin |
| IsSystem | true (1) |
| Current assignees (`UserRole` where RoleId=18) | **0** |

### 2.4 UserRoleId 984

| Check | Result |
| --- | --- |
| Exists in `dbo.UserRole` now? | **No** (0 rows) |
| Belongs to another user now? | **No** — id is absent, not reassigned |
| Historical owner | UserId **48** / RoleId **18** (see audit below) |

### 2.5 UserRole cardinality / identity gap

| Metric | Value |
| --- | --- |
| `COUNT(*)` | **958** (matches evidence “before” count; evidence “after” 959 is no longer true) |
| `MAX(UserRoleId)` | **983** |
| `IDENT_CURRENT('dbo.UserRole')` | **1000** |

The identity gap (984–1000 consumed, max surviving id 983) is explained by same-day Admin Panel grants that were later revoked (see §4).

### 2.6 SuperAdmin twelve ITSM grants

`RoleId = 1` currently holds all twelve non-obsolete ITSM keys:

1. `ITSM.Approval.View`  
2. `ITSM.ApprovalConfig.Manage`  
3. `ITSM.CategoryConfig.Manage`  
4. `ITSM.Queue.View`  
5. `ITSM.SlaConfig.Manage`  
6. `ITSM.Ticket.View`  
7. `UI.ITSM_ApprovalConfig.View`  
8. `UI.ITSM_CategoryConfig.View`  
9. `UI.ITSM_CreateTicket.View`  
10. `UI.ITSM_Module.View`  
11. `UI.ITSM_SlaConfig.View`  
12. `UI.ITSM_TicketList.View`  

`RolePermissionAudit` shows these twelve were **GRANTed to SuperAdmin on 2026-12-10T11:30:29–30Z** (Admin Panel; `ChangedBy` blank) — **after** the ITSMAdmin UserRole revoke.

`ITSMAdmin` (RoleId 18) still has **twelve** RolePermission rows (verified earlier / reconfirmed by assignee/grant posture). No RolePermissionAudit rows were returned for RoleId 18 by the reader query (package grant path may not have written that audit table); the live `RolePermission` rows remain.

---

## 3. Comparison to execution evidence (quoted)

Quoted from commit `83bd715` file `ITSM_LIVE_ADMIN_AHO445_EXECUTION_EVIDENCE_20261210.md`:

| Evidence claim | LIVE now | Reconciliation |
| --- | --- | --- |
| Server `MUMANMOAPP01\SQLEXPRESS` | Same | Match |
| Database `AnmolDristi` | Same | Match |
| CompanyId 1094 / UserId 48 / RoleId 18 | Same identities exist | Match |
| UserRoleId **984** assigned ITSMAdmin to AHO445 | Row **absent** | **Stale vs current** — was true, then revoked |
| Sole ITSMAdmin holder | Assignees = 0 | **Stale vs current** |
| UserRole count 958 → 959 | Count **958** | **Stale vs current** |
| 12 permissions registered / granted to ITSMAdmin | Role + grants still present | **Still true** for role/grants |
| “Do not execute package again” | Role/permissions exist; assignment missing | Re-running **full** package is still wrong; **assignment-only** repair may be needed |
| M-5 UI recycle/login | Pending in evidence | Still pending / out of this SQL reconciliation |

Evidence §4 source wording (quoted): results were “Owner-authorized LIVE Admin AHO445 package apply results, as provided for this evidence record.” Independent LIVE audit now **corroborates** the assignment event via `UserRoleAudit`, then shows a later revoke.

---

## 4. Causal timeline (LIVE audit — same database)

All times UTC from `dbo.UserRoleAudit` / `dbo.RolePermissionAudit`.

| When (UTC) | When (IST, +05:30) | Event |
| --- | --- | --- |
| 2026-12-10 **06:48:51** | **12:18:51** | **GRANT** `UserRoleId=984`, `UserId=48`, `RoleId=18` (`ITSMAdmin`). `ChangedBy=ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED`. Details: `ITSMAdmin assigned via ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED`. **AuditId 1010.** |
| 2026-12-10 ~07:29 (git) | **12:59** | Evidence commit `83bd715` records UserRoleId 984 / PASS — **consistent with LIVE at that moment** |
| 2026-12-10 **11:29:11** | **16:59:11** | Admin Panel **GRANT** of many non-ITSM roles to UserId 48 as UserRoleIds **985–1000** (Claims/Quality/Vault/VMS roles). SuperAdmin (`UserRoleId=15`) untouched. |
| 2026-12-10 **11:29:56** | **16:59:56** | Admin Panel **REVOKE** of those temporary roles **and** **REVOKE UserRoleId 984 / RoleId 18 (ITSMAdmin)**. Details: `Role removed via Admin Panel`. **AuditId 1031.** |
| 2026-12-10 **11:30:29–30** | **17:00:29–30** | Admin Panel **GRANT** of the twelve ITSM permission keys to **SuperAdmin** (`RoleId=1`) |

### Interpretation

1. The Admin package assignment stage **did execute on this LIVE database** (not a different DB, not a fabricated id).  
2. The evidence document was **correct at authoring time**.  
3. It is **incorrect as a description of current LIVE assignment state** because of a **later Admin Panel revoke**, not because the config-access audit queried the wrong environment.  
4. Current config-page access for AHO445 is explained by **SuperAdmin + twelve ITSM grants**, not by ITSMAdmin membership.

---

## 5. Necessity of the proposed ITSMAdmin assignment

| Goal | Necessary? |
| --- | --- |
| Restore intended model: AHO445 holds `ITSMAdmin` (RoleId 18) | **Yes** — assignment is currently missing |
| Restore exact UserRoleId **984** | **No** — id is free but identity counter is at 1000; forcing 984 needs `IDENTITY_INSERT` and is cosmetic |
| Enable ITSM config page permission checks | **Not strictly** — SuperAdmin already has the twelve keys |
| Re-run full Admin package (create role / register / grant / assign / postflight) | **No — unsafe / unnecessary** — role and grants exist; evidence and package both say do not re-execute full package |
| Assign ITSM_Agent / ITSM_Manager | **No** (and those roles are still absent on LIVE) |

---

## 6. Exact safe next action (for owner approval — NOT EXECUTED)

**Recommended:** approve a **minimal assignment-only** SQL change:

1. Confirm still on `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`.  
2. Confirm RoleId 18 = `ITSMAdmin` and still has the twelve grants.  
3. `INSERT` into `dbo.UserRole` (`UserId=48`, `RoleId=18`) with package-style `UserRoleAudit` GRANT row if that is the application convention.  
4. Accept the **next** identity value (expected **1001**), not 984.  
5. Do **not** re-run stages that create the role or re-register/re-grant permissions.  
6. Do **not** remove SuperAdmin unless the owner separately decides least-privilege cleanup.  
7. After apply: recycle app pool + AHO445 re-login (M-5), then optional additive note on the evidence file that assignment was revoked 2026-12-10T11:29:56Z and re-applied under a new UserRoleId.

**Not recommended without separate owner decision:**

- Re-executing `ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED` end-to-end.  
- `IDENTITY_INSERT` to recreate UserRoleId 984.  
- Stripping SuperAdmin’s twelve ITSM grants (would drop AHO445 config access until ITSMAdmin is reassigned and session refreshed).

---

## 7. Additive notice for the earlier evidence document

Keep `ITSM_LIVE_ADMIN_AHO445_EXECUTION_EVIDENCE_20261210.md` intact as a historical execution record.

**Conflict / currency notice (pending owner doc update):**

- Evidence correctly recorded LIVE package apply including `UserRoleId=984` on 10-Dec-2026 morning.  
- Current LIVE assignment state diverged the same afternoon when Admin Panel revoked that row.  
- Current authoritative assignment read: AHO445 → SuperAdmin only; ITSMAdmin assignees = 0.  
- Decision pending: whether to re-assign ITSMAdmin (recommended for role-model alignment).

---

## 8. Limitations

- Operator identity for the Admin Panel revoke/grant burst is blank in audit (`ChangedBy` empty).  
- Evidence file is not on the current working branch; content was read from git object `83bd715`.  
- No browser/UI verification in this reconciliation.  
- RolePermissionAudit returned no rows for RoleId 18; ITSMAdmin grants were verified from live `RolePermission`, not from that audit table.

---

## 9. Stop point

Reconciliation complete. **Awaiting owner approval** before any assignment SQL, evidence-doc annotation commit, app-pool recycle, or UI verification.
