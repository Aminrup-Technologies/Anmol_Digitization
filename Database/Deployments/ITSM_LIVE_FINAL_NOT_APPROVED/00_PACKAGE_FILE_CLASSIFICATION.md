# Package file classification — ITSM_LIVE_FINAL_NOT_APPROVED

**NOT APPROVED FOR EXECUTION**

All files under this directory fall into exactly one class. Integrity: every file is listed in `00_SHA256_MANIFEST.txt` (N-05). Historical FAIL evidence is preserved byte-for-byte and never rewritten as PASS.

| Class | Meaning | Integrity |
|---|---|---|
| **EXECUTABLE** | Numbered SQL stages and templates intended for `sqlcmd -b -I` (via runtime copies when `@ConfirmApply` must flip) | Manifested |
| **CONTROL** | Runbooks, order, strategy, review request, static checks, classification, RBAC evidence, prior-package hash snapshot | Manifested |
| **MODEL** | EF `__MigrationHistory` Target hex + sha256 sidecars used to author stage `06` | Manifested |
| **EVIDENCE** | Frozen disposable Phase 2 transcripts, reports, and runtime copies from the failed Stage 05 run | Manifested; **do not edit** |

## Executable

`01_PREFLIGHT.sql`, `02`–`10` `*_FINAL.sql`, `21`–`27` `*_TEMPLATE.sql`, `90_POSTFLIGHT.sql`

## Control

`00_*.md` (except evidence), `00_SHA256_MANIFEST.txt`, `_prior_packages_hash_snapshot.csv`, `20_SEED_PREREQUISITES.md`, `99_ROLLBACK_COMPENSATION.md`

## Model

`models/*.hex`, `models/*.sha256.txt`

## Evidence (frozen)

`evidence/disposable_db/**` including `runtime/**` — Phase 2 FAIL artifacts. New LIVE/disposable runs must use a **new dated** evidence folder; do not overwrite these files.
