# Change summary — ITSM LIVE RBAC-only (FreeBuff condition closure)

**Package:** `ITSM_LIVE_RBAC_ONLY_NOT_APPROVED`  
**NOT APPROVED FOR EXECUTION**  
**Prepared:** 2026-12-10  
**Primary checkout (package authored here):** branch `docs/itsm-live-remediation-into-primary` / HEAD `4e4846f8fd673916a90be6fd3bdd707d55abab80`  
**FINAL package left unmodified** (preserves prior FreeBuff A0104 aggregate identity).

## Purpose

Close FreeBuff ACCEPT WITH CONDITIONS findings **F-02** and **F-03** for LIVE RBAC stages 07–09 / postflight RBAC verification, record **OD-RBAC-01** (`IsSystem`), and ship a self-contained RBAC-only package with a regenerated manifest.

## Files changed vs FINAL baseline copies

| File | Change |
| --- | --- |
| `07_RBAC_CreateRoles_FINAL.sql` | Package rename; **OD-RBAC-01** comments; `@IsSystem = 0` **unchanged**; `@CreatedBy` package tag |
| `08_RBAC_RegisterPermissions_FINAL.sql` | Package rename; note that `09` independently enforces F-03; `@CreatedBy` package tag |
| `09_RBAC_GrantRolePermissions_FINAL.sql` | **F-03** obsolete refuse; **F-02** exact total grants Agent=5 / Admin=12; unexpected totals roll back |
| `90_POSTFLIGHT.sql` | **F-02** expected-key counts **and** exact total RolePermission counts; unexpected grants → STRUCTURAL FAIL |
| `00_SHA256_MANIFEST.txt` | Regenerated for this package |
| `00_OWNER_DECISIONS.md` | New — OD-RBAC-01 |
| `00_usp_CreateRole_READONLY_INSPECTION.sql` | New — read-only inspection (not executed) |
| `00_FREEBUFF_REVIEW_REQUEST.md` | New — concise re-review request |
| `00_PACKAGE_IDENTITY.md` | New — identity / non-mixing controls |
| `00_CHANGE_SUMMARY.md` | This file |

## F-02 closure

- Stage `09` after apply: `@AgentTotal = 5`, `@AdminTotal = 12`, plus expected-set completeness; otherwise `ROLLBACK` + severity 16.
- Stage `90`: `@AgentExpectedGrants = 5` **and** `@AgentGrants = 5`; `@AdminExpectedGrants = 12` **and** `@AdminGrants = 12`. Extra grants fail even if expected keys are present.

## F-03 closure

- Stage `09` refuses when any required grant target is missing **or** `IsObsolete = 1` before insert.
- Insert join requires `p.IsObsolete = 0`.
- Does not rely exclusively on stage `08` having cleared obsolete keys.

## Manifest / integrity

Regenerate `00_SHA256_MANIFEST.txt` with the header recipe after any file edit. Aggregate SHA256 is **not** stored inside manifested files (avoids self-reference). The preparation stop report records entry count, per-file hashes, aggregate, and two-run reproducibility.

## Explicit non-changes

- No LIVE SQL execution
- No UserRole / employee work
- No operational seeds
- No schema DDL
- No commits / pushes / merges
- `ITSM_LIVE_FINAL_NOT_APPROVED/` bytes untouched
- Pre-existing primary dirty files (`Web.config`, etc.) untouched
