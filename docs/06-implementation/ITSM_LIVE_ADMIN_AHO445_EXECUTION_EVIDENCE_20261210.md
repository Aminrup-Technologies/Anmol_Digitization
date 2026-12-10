# ITSM LIVE — Admin AHO445 RBAC execution evidence

**Document type:** Documentation-only execution evidence (outside package directories)  
**Recorded for:** `docs/itsm-live-remediation-into-primary` @ HEAD `62d5646f1df760ff241079b0ce6d38cf14906e2e` (at authoring)  
**Execution calendar date:** 10-Dec-2026  

This file records LIVE database execution results for the Admin AHO445 package. It does **not** modify either deployment package directory, manifest, aggregate hash, or directory name.

---

## 1. Scope and non-claims

| Claim | Status |
| --- | --- |
| Admin AHO445 package SQL stages executed successfully in LIVE on 10-Dec-2026 | **Recorded below** |
| IIS recycle + AHO445 re-login + administrative UI verification (M-5) | **Pending** — not completed by this record |
| RBAC-only package (`ITSM_LIVE_RBAC_ONLY_NOT_APPROVED`) executed | **No — not executed** |
| FINAL / V2 / V2-delta LIVE packages are blanket LIVE execution authority | **No — remain parked** |
| Application binary/publish Go-Live complete | **Not claimed** |
| Full ITSM Go-Live complete | **Not claimed** |

---

## 2. Package identity (unchanged)

| Field | Value |
| --- | --- |
| Executed package path | `Database/Deployments/ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED/` |
| Package directory name | Unchanged (`*_NOT_APPROVED` retained as package identity) |
| Package aggregate SHA-256 | `09F292E6C06497AE12C289F4224D46AD2968A68808CFF86D366CE44E1815E5F4` |
| Package files / manifest | **Not modified** by this evidence document |
| Related RBAC-only package | `Database/Deployments/ITSM_LIVE_RBAC_ONLY_NOT_APPROVED/` — aggregate `F354D50279464374F7F5584529FAFE8B7234BB000943B057EE710E80F2CAE289` — **not executed** |
| FINAL / V2 packages | Remain parked under `Database/Deployments/`; not blanket execution authority |

The Admin package’s own control docs may still carry `NOT_APPROVED_FOR_EXECUTION` wording from authoring. That text is a frozen package artifact. **This evidence document** is the owner record that LIVE database stages for Admin AHO445 were completed successfully on 10-Dec-2026.

Do not execute this Admin AHO445 package again. Its six database stages have already been applied successfully to LIVE. This evidence record documents the completed execution; it does not authorize re-execution.

---

## 3. LIVE target

| Field | Value |
| --- | --- |
| Server | `MUMANMOAPP01\SQLEXPRESS` |
| Database | `AnmolDristi` |
| CompanyId | 1094 |
| Admin EmployeeCode | AHO445 |
| UserId | 48 |
| RoleId (ITSMAdmin) | 18 |
| UserRoleId | 984 |

---

## 4. Evidence source

| Item | Detail |
| --- | --- |
| Source | Owner-authorized LIVE Admin AHO445 package apply results, as provided for this evidence record |
| Package commit (containing executed package bytes) | `62d5646f1df760ff241079b0ce6d38cf14906e2e` — `db(itsm): add LIVE Admin AHO445 RBAC package` |
| Preceding RBAC-only commit (not executed) | `f1b229cbf5a8eb8f625cc5d53dad32765be17df8` — `db(itsm): add LIVE RBAC-only package closing F-02/F-03` |
| Operator name | **Not recorded in this document** (not supplied) |
| Per-stage SQL wall-clock timestamps | **Not recorded in this document** (not invented) |

---

## 5. Database execution result summary

**Outcome:** LIVE database execution of the six Admin AHO445 package stages completed successfully on **10-Dec-2026**.

| Stage | Result |
| --- | --- |
| Preflight | **PASS** |
| Create ITSMAdmin role | **PASS** |
| Register 12 permissions | **PASS** |
| Grant 12 permissions | **PASS** |
| Assign ITSMAdmin to AHO445 | **PASS** |
| Postflight | **PASS** |

| Check | Result |
| --- | --- |
| Required ITSM permissions registered | 12 |
| Permissions granted to `ITSMAdmin` | 12 |
| `ITSMAdmin` assigned to AHO445 | Yes (sole holder) |
| Other `ITSMAdmin` holders | None |
| `UserRole` count | 958 → 959 |
| Other user-role records | Unchanged |
| Postflight `AdminRbacResult` | **PASS** |
| Postflight `FailCount` | 0 |
| Postflight `ConditionCount` | 0 |
| Grant audit present | Yes |

Database RBAC assignment for the LIVE administrator is therefore recorded as complete. This is **not** the same as completing M-5 operational UI verification or application Go-Live.

---

## 6. Remaining M-5 (operational — not yet done)

Per Admin package `00_ops_prerequisites.md` (package file unchanged):

1. IIS application-pool recycle for the LIVE AnmolDristi site.  
2. AHO445 sign out and fresh sign in (permission session cache).  
3. Verify administrative ITSM UI access under AHO445.

Until those steps are recorded separately, treat **UI/admin-session verification as pending**.

---

## 7. Related packages — execution posture

| Package | Posture |
| --- | --- |
| `ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED` | LIVE **database stages executed** 10-Dec-2026 (this document); M-5 UI/IIS pending |
| `ITSM_LIVE_RBAC_ONLY_NOT_APPROVED` | **Not executed** |
| `ITSM_LIVE_FINAL_NOT_APPROVED` and V2 / V2-delta parked packages | **Parked** — not blanket LIVE execution authority |

Do not execute this Admin AHO445 package again. Its six database stages have already been applied successfully to LIVE. This evidence record documents the completed execution; it does not authorize re-execution.

---

## 8. Explicit exclusions

This evidence does **not** authorize or record:

- Application publish/deploy of AnmolDristi to LIVE  
- Schema/seed stages from FINAL or V2 packages  
- Agent/Manager role provisioning beyond what the Admin package contains  
- Closure of full ITSM Go-Live  

---

*End of evidence record.*
