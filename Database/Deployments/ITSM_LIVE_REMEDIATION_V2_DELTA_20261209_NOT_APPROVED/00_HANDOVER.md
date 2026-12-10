# Handover — ITSM LIVE V2 Delta Remediation

**Status:** NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED  
**Package:** `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED/`  
**Baseline branch:** `release/itsm-project-remediation`  
**Baseline HEAD:** `ff504f935a665450b3f32eb5a833f8bc968ed1d0`  
**Target (if ever authorized):** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` / CompanyId **1094**

## What this package is

A **delta-aware** residual package for gaps remaining after manual LIVE schema work and after the full V1 / V2 remediation packages were authored. It does **not** recreate Support Group tables, SLA tables, or already-applied Phase E group objects.

## What this package is not

- Not approval to run against LIVE or any shared database.
- Not a replacement for V1 (`ITSM_LIVE_NOT_APPROVED_20261209`) or V2 (`ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209`).
- Not application-source remediation (source remains schema-incompatible until LIVE catches up).
- Not owner seed data (statuses, catalog, SLA policies, groups, mappings).

## Required next authorized step

Disposable-database execution and FreeBuff independent review — **separate** authorization. Step A (this package) stops at static authoring.

## Execution order

See `00_DEPLOYMENT_ORDER.md`. Every executable stage defaults `@ConfirmApply = 0`.

## Outstanding owner inputs

See `20_SEED_PREREQUISITES.md` and seed templates `21_`–`27_`. Agent UserRole grants remain blocked in `10_AgentAssignment_Inventory_DELTA.sql`.

## Recovery

Prefer backup restore. See `99_ROLLBACK_COMPENSATION.md`.
