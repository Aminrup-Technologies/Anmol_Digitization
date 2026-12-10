# Operational prerequisites — post RBAC apply (M-5)

**NOT_APPROVED_FOR_EXECUTION**  
**Package:** `ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED`

PermissionHelper caches the current user’s permission set in session. After LIVE RBAC DML succeeds, operators must refresh the process and the administrator session before treating UI access as verified. This package does **not** change application cache implementation.

## Required steps (after `06_postflight_admin_rbac.sql` PASS or PASS_WITH_CONDITIONS)

1. **Recycle** the IIS application pool that hosts AnmolDristi on the LIVE web tier (named pool per Ops runbook).  
2. Have employee **AHO445** **sign out** completely, then **sign in** again (new session).  
3. Verify fresh permissions across ITSM pages: module nav, Ticket List (Queue + Approvals tabs), Create Ticket, Ticket Detail, Approval Config, Category Config (incl. mapping), SLA Config, Support Group Config.

## Explicit non-goals

- No code changes to `PermissionHelper` / session cache.  
- No hard-coded EmployeeCode authorization.  
- UI verification is an **operational** gate, not a SQL postflight assertion.
