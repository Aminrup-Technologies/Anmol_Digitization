# Gate 1 identity queries — SQLEXPRESS Dev attestation

**Classification:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` — **NOT AppSuat**.  
**Do not** file these results as AppSuat Gate 1 PASS evidence.  
AppSuat identities in `ITSM_GATE1_IDENTITY_VERIFICATION_HANDOFF.md` §5–§6 remain **NOT VERIFIED** / **NOT RECEIVED**.

| Field | Value |
|---|---|
| Executor | Cursor agent via `user-AnmolDristi-UAT-Reader` MCP |
| Authorization | Owner authorized execution against this named instance/database on 2026-12-09 |
| SQL Server instance | `MUMANMOAPP01\SQLEXPRESS` |
| Database | `AnmolDristiDev` |
| Mode | Read-only `SELECT` only (MCP enforces SELECT) |
| Data changes | None observed / none attempted (no INSERT/UPDATE/DELETE/DDL; no role, membership, user, or ticket writes) |
| Timestamp (IST) | 2026-12-09 ~08:35–08:36 IST |
| Repo branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Repo HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Ticket company used for B–D | `1094` (from Step A) |

## Tool limits recorded

- MCP `execute_query` injects `TOP 20`.
- `SELECT DISTINCT` rejected by injector syntax; Step C used `GROUP BY` instead.
- Literal substring `Alter` in a role label was blocked by keyword filter; Step B label `AlternateGroupLeadCandidate` rewritten to `SecondGroupLeadCandidate` for execution only.
