# ITSM Stabilization — Tester Handover

| | |
| :--- | :--- |
| **Date** | 2026-11-30 |
| **Branch** | `cursor/itsm-category-order-filters` |
| **Parent / baseline** | `9183c9c` (Phase 1 Local UAT closure documentation) |
| **Stabilization commit** | **PENDING AUTHORIZATION** — fill SHA after owner-approved commit |
| **UAT status** | **Incomplete.** Do not treat Local UAT or business acceptance as closed. Baseline counts remain **28 PASS / 0 FAIL / 4 BLOCKED / 6 NOT TESTED** until the tester records fresh evidence. |

Companions:

- Consolidated flow: `docs/06-implementation/itsm-module-consolidated-flow-2026-11-30.md`
- FreeBuff stabilization review: `docs/06-implementation/itsm-stabilization-freebuff-review-2026-11-30.md`
- R7 deploy checklist: `docs/itsm-r7-sla-config-deployment-checklist.md`
- Owner register: `docs/itsm-r8-r10-owner-decision-register.md` (WHO-1 dated 2026-11-30)

---

## 1. What this checkpoint contains (source)

| Area | Change |
| :--- | :--- |
| Support Group Config | Sidebar entry; menu gated on `ITSM.ApprovalConfig.Manage` |
| SLA Config menu | Gated on `ITSM.SlaConfig.Manage` (no View-only dead link) |
| WHO-1 | SR → Reporting Manager; CR → IT Head/HOD at create; Approval Config coerces CR Manager→IT Head |
| R7 SLA admin | Calendar/policy UI + BLL; calendar concurrency helper; policy update under company lock |
| Tests | `tests/ITSM.SlaTests` pure R7 + WHO-1 rules |
| SQL packages | R7 permission/DDL companion scripts under `AnmolDristi/Database/` (not executed by this handover) |

**Not in this checkpoint:** auto-close scheduler host, ITSM reporting UI, `Web.config`, publish profiles, empty catalog display-order migration stub.

---

## 2. Tester prerequisites

1. Build/deploy **only** the stabilization commit (SHA above) to the named Local UAT or authorized host.
2. Do **not** copy developer `Web.config` / publish user files.
3. If R7 schema/permissions are not already present on the target DB, follow `docs/itsm-r7-sla-config-deployment-checklist.md` with **named-environment authorization**. Recycle app pool and re-login after permission seed.
4. Confirm active IT Head in Approval Config before CR create tests.

---

## 3. Focused verification cards (record evidence)

Mark PASS only with ticket IDs, screenshots/logs, actor codes, and timestamps. Do not inherit historical PASS without re-check where noted.

| ID | Focus | Expected |
| :--- | :--- | :--- |
| STAB-SG-1 | Admin with `ITSM.ApprovalConfig.Manage` | Support Group Config visible in ITSM sidebar; page loads |
| STAB-SG-2 | User without that Manage key | Support Group Config **not** in sidebar; direct URL → Access Denied |
| STAB-SLA-1 | User with Manage vs View-only | SLA Config menu only with `ITSM.SlaConfig.Manage` |
| STAB-WHO-SR | Create SR with Manager Approval on | Pending Manager = requester’s Reporting Manager |
| STAB-WHO-CR | Create CR (Manager and/or IT Head flags) | **No** Reporting Manager approval row; IT Head/HOD pending only |
| STAB-WHO-CFG | Save CR with Manager checkbox on | Flag coerced; message notes IT Head/HOD only; rebind shows Manager off |
| STAB-R7-1 | SLA Config calendar/policy smoke | Create/save within existing admin flows; no 500 |
| C-05A/B | Two independent sessions | Calendar concurrency cards from prior R7 run pack — still **required** if still NOT TESTED |
| R10-CR | WHO-1 CR route UAT | Fresh CR evidence under WHO-1 — required before marking R10 CR PASS |

Leave SCHED-1 / auto-close and reporting as **out of scope** for this checkpoint (known absent host / no report page).

---

## 4. Explicit non-claims

- This handover does **not** declare Phase 1 UAT complete.
- This handover does **not** declare business acceptance.
- Pure-rule test PASS on the build agent does **not** replace UI/DB UAT evidence.
- Database concurrency (UPDLOCK) remains unverified until authorized environment proof.

---

## 5. After tester run

1. Append evidence under `docs/06-implementation/evidence/` (or the Local UAT evidence tree already in use).
2. Update Local UAT results only with observed outcomes — never fabricate PASS.
3. Owner records business acceptance separately when ready.
