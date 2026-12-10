# Package identity — ITSM_LIVE_RBAC_ONLY_NOT_APPROVED

**NOT APPROVED FOR EXECUTION**

| Field | Value |
| --- | --- |
| Package directory | `Database/Deployments/ITSM_LIVE_RBAC_ONLY_NOT_APPROVED/` |
| Authoring checkout branch | `docs/itsm-live-remediation-into-primary` |
| Authoring checkout HEAD | `4e4846f8fd673916a90be6fd3bdd707d55abab80` |
| Source baseline package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` (unmodified) |
| Source baseline content origin (quoted) | FINAL files imported at the same HEAD; pre-edit SHA256 matched FINAL `00_SHA256_MANIFEST.txt` for `07`/`08`/`09`/`90` |
| Scope | RBAC stages `07`–`09` + RBAC assertions in `90` + manifest + control docs only |
| Manifest | `00_SHA256_MANIFEST.txt` — body lists every package file except itself |

## Non-mixing controls

1. SQL apply scripts in this package were copied from FINAL then edited in place under **this** directory only.
2. `ITSM_LIVE_FINAL_NOT_APPROVED` was **not** edited.
3. No files were taken from other checkouts, worktrees, or V1/V2/DELTA packages.
4. Runtime copies for any future authorized run must be taken from **this** package's hashed originals, not mixed with FINAL hashes.
