# Database Identity Verification

**Execution date:** 2026-12-04 ~17:43–17:50 IST  
**Method:** Localhost IIS Express `http://localhost:53713` → `AnmolDristi` physical path  
**Owner instruction:** Localhost-connected database is the designated UAT database for OD-04 (supersedes appsuat IIS/Web.config access requirement).

## Effective DbConn (redacted)

| Key | Value |
| --- | --- |
| Connection name | `DbConn` |
| Data Source | `115.112.186.71` |
| Initial Catalog | **`AnmolDristiDev`** |
| Credentials | **REDACTED** (not recorded) |

Source: localhost application `AnmolDristi/Web.config` connectionStrings (values not printed beyond server/catalog).

## Runtime identity checks

| Check | Result |
| --- | --- |
| `@@SERVERNAME` (via app DbConn harness + UAT reader) | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | **`AnmolDristiDev`** |
| CompanyId scope | **1094** |
| Matches owner-designated UAT DB | **PASS** |
| Production `AnmolDristi` | **Not used** |
| Appsuat IIS | **Not used** for this execution |

IIS Express process for site `AnmolDristi` showed an established TCP session to `115.112.186.71:1433` (SQL), consistent with DbConn.

## Localhost runtime

| Item | Value |
| --- | --- |
| URL | `http://localhost:53713/login.aspx` (operator login) / Support Group Config |
| Site config | `.vs/config/applicationhost.config` → physicalPath `...\AnmolDristi` |
| Session user | **AHO445** (Kaushik Kumar Majhi) — operator confirmed login done |
| Permission | `ITSM.ApprovalConfig.Manage` present for AHO445 (and AHO540) in role grants; page loaded (RequirePermission passed) |
| Local `AnmolDristi.dll` SHA-256 | `E920F5B7990169EFB989D22161F78029EC0C9A5C65398D004643FA2451D3F19A` |

## Pre-mutation roster / default checks

| Check | Result |
| --- | --- |
| AHO540, AHO445, B0704, AHO004, AHO523 Active / Co 1094 | **PASS** |
| IT-HOD Group present before run | **No** |
| Active company-default count | **0** |
| Groups 1 & 2 baseline | Unchanged going into mutation |

**Identity gate: PASS** — proceed authorized.
