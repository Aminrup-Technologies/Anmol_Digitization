# LIVE Execution Runbook — ITSM FINAL Package

**NOT APPROVED FOR EXECUTION**  
**STOP — request explicit final LIVE execution approval before the first LIVE write.**

| Field | Value |
|---|---|
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Target server | `MUMANMOAPP01\SQLEXPRESS` |
| Target database | `AnmolDristi` |
| Approved tenant | CompanyId `1094` |
| Application baseline | `release/itsm-project-remediation` |
| Expected commit | `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |

## Preconditions (must all be true)

1. Independent FreeBuff read-only review of this FINAL package completed (including N-defect closure).  
2. Disposable database restored from a **fresh LIVE backup** and this package executed successfully.  
3. Disposable evidence captured under `evidence/disposable_db/`.  
4. Owner-supplied seed values prepared **or** operational readiness explicitly deferred (schema-only / frontend seeding).  
5. Verified pre-apply LIVE backup taken; recovery point recorded.  
6. Explicit written LIVE execution approval naming this package **aggregate SHA256** and recovery point.

## Execution tool (mandatory — N-03)

Every script — including preflight and postflight — MUST be invoked as:

```text
sqlcmd -S MUMANMOAPP01\SQLEXPRESS -d AnmolDristi -b -I -i <script.sql>
```

| Flag | Required reason |
|---|---|
| `-b` | On severity ≥ 16, **abort the script file** so later batches do not run with a live gate |
| `-I` | Enable `QUOTED_IDENTIFIER` (required for filtered indexes in `03` / `05`) |

### Failure propagation and stop conditions

1. Any `RAISERROR(..., 16, ...)` or batch-abort error → **stop the stage**; do not continue to the next numbered script.  
2. Gate temp tables (`#FinalR6Ok`, `#FinalR8Ok`, `#FinalR7Ok`, `#FinalPhaseEOk`, `#FinalHistOk`) only protect intentional mid-file refusals. Unexpected errors inside a work batch still require `-b` so the next batch does not proceed.  
3. Stage `05` partial Phase E footprint is **unrecoverable by rerun** — restore from the pre-apply backup (`99_ROLLBACK_COMPENSATION.md`) before any retry.  
4. If HardFailCount ≠ 0 on `01`, or STRUCTURAL FAIL on `90`, **do not** proceed to LIVE cutover claims.  
5. Operator must capture stdout/stderr of every stage into evidence before the next stage.

### Hashed-file identity (do not edit package originals)

Package SQL files keep `DECLARE @ConfirmApply bit = 0;`. Editing them in place breaks SHA256 identity vs `00_SHA256_MANIFEST.txt`.

**Runtime-copy control (required for mutating stages `02`–`09`):**

1. Copy the hashed originals into a dated folder under `evidence/disposable_db/runtime/` or a new LIVE evidence folder.  
2. In those **copies only**: set `@ConfirmApply = 1` when authorized; retarget `@ExpectedDatabase` for disposable; keep `@CreateManager = 0`.  
3. Record SHA256 of every executed copy in a CSV beside them (Phase 2 pattern: `runtime/00_RUNTIME_COPY_HASHES.csv`).  
4. Execute the **copies** with `sqlcmd -b -I`. Leave package originals untouched at `@ConfirmApply = 0`.  
5. Preflight (`01`) and postflight (`90`) may run from hashed originals (no `@ConfirmApply`).

## Exact script order

1. `01_PREFLIGHT.sql` — expect HardFailCount = 0; residual gaps match reconciliation. **Stop if HardFailCount > 0.**  
2. `02_R6_SupportGroups_FINAL.sql` — runtime copy `@ConfirmApply = 1` only after approval. **Stop on any severity ≥ 16.**  
3. `03_R8_ResolutionAttachment_FINAL.sql`  
4. `04_R7_SlaMetricSeeds_FINAL.sql`  
5. `05_PhaseE_SupportMapping_FINAL.sql`  
6. `06_MigrationHistory_FINAL.sql` — only after 02–05 PASS  
7. `07_RBAC_CreateRoles_FINAL.sql`  
8. `08_RBAC_RegisterPermissions_FINAL.sql`  
9. `09_RBAC_GrantRolePermissions_FINAL.sql`  
10. `10_AgentAssignment_Inventory_FINAL.sql` (inventory; grants still owner-gated)  
11. Owner-authorized `21`–`27` only if seed CAB approved (optional under schema-only intent)  
12. `90_POSTFLIGHT.sql` — STRUCTURAL PASS required; OPERATIONAL may be BLOCKED under schema-only intent

## Expected preflight results (quoted from 2026-12-09 reconciliation)

- Server/DB identity PASS  
- SupportGroup* + SLA tables + SortOrder + group Phase E PRESENT  
- Tickets.SupportGroupId FK / IX MISSING  
- AttachmentPurpose MISSING  
- SupportMapping CompanyId / audit codes / nullable BranchId MISSING  
- MetricDefRows = 0  
- History missing R6/R7/R8/Phase E  
- ITSM roles/permissions absent  
- Operational tables empty  

Re-run preflight against LIVE immediately before apply; stop if unexpected drift.

## Required backup / recovery point

- Full backup of `AnmolDristi` on `MUMANMOAPP01\SQLEXPRESS` immediately before stage 02.  
- Record backup file path, timestamp (IST), and operator.  
- Recovery procedure: restore that backup (see `99_ROLLBACK_COMPENSATION.md`).

## Required owner-supplied seed data

See `20_SEED_PREREQUISITES.md`. Under schema-only intent, frontend seeding may replace templates `21`–`27`; structural postflight PASS with operational BLOCKED is then expected.

## Expected postflight results

| Class | Expected after schema/RBAC only | Expected after seeds+agents |
|---|---|---|
| STRUCTURAL | PASS | PASS |
| OPERATIONAL | BLOCKED | PASS |

Do **not** treat STRUCTURAL PASS as application-ready.

## Remaining limitations

- Disposable-DB re-proof of post-N remediation not yet produced.  
- WHO-1 Option A: `ITSM_Manager` not created/granted by default; postflight asserts no approval grants on Manager.  
- No UserRole assignments in schema package.  
- Phase E EF Target was regenerated via `tools/Ef6SnapshotRefresh` in the remediation worktree (see `00_MIGRATION_HISTORY_STRATEGY.md`).
