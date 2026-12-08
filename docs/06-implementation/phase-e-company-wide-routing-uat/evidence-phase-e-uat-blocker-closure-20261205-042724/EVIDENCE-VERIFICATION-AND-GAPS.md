# Evidence Verification Notes and Gaps

| Field | Value |
| --- | --- |
| Verified | 2026-12-05 ~04:27 IST |
| DB reader | `user-AnmolDristi-UAT-Reader` SELECT only |
| `DB_NAME()` / server | `AnmolDristiDev` / `MUMANMOAPP01\SQLEXPRESS` (connection test) |

## Read-only UAT observations (this session)

| Check | Result |
| --- | --- |
| Group 3 `IT-HOD Group` | Active = true; `IsCompanyDefault` = true; BranchId null |
| Group 1 / Group 2 | Active/default unchanged (G1 active non-default; G2 inactive) |
| Agent map Id 11 (OD-05 temp) | IsActive = false @ 2/3/4 AHO523 |
| Group map Id 2 (OD-05 temp) | IsActive = false @ 2/3/4 Group 1 |
| Group map Id 1 (Server) | IsActive = true |
| Orphan-unassigned | **32** |
| Active users CompanyId 1094 | **2601** |
| Active users CompanyId ≠ 1094 | **0** |
| Active users CompanyId NULL | **196** (not a cross-company fixture; denied by missing CompanyId on reassign) |

## Decision ↔ evidence verdicts

| Decision | Evidence supports adoption? | Caveat |
| --- | --- | --- |
| D2 Option B | **Yes** — company default active; Fail Create on unmapped leaf is incompatible with retained Group 3; UAT-05 is the correct live proof | UAT-05 itself is **not yet executed** on Appsuat |
| D3 accept Option A + B | **Yes** — Option A report PASS IR26120014; Option B suite recorded 88 PASS | Option A was **localhost**; suite **not re-run** here |
| D5 Option C | **Yes** — code gate + unit tests + no other-company Active identity | Live UI remains **NOT TESTED** by design |

## Gaps explicitly **not** closed as PASS

1. Formal Appsuat IR/SR execution matrix (UAT-01…03, 05, 07–11, 13–16) — still pending tester.  
2. Live UAT-05 company-default create — required remaining task after D2.  
3. Live UAT-04 dual-map / UAT-06 Fail Create / UAT-12 cross-company UI — waived, not PASS.  
4. D1 / D4 / D6 documentation observations — still open.  
5. Older wording “MST_UserMaster has only CompanyId 1094” — refined: Active rows are 1094 + NULL; still **zero** other CompanyId.  

## Non-actions

No Group 3 change; no mapping change; no SQL write; no deploy; no ticket create; no git stage/commit/stash/reset.
