# UAT-15 — Tenant isolation evidence consolidation

| Field | Value |
|---|---|
| Case | UAT-15 |
| Prepared | 2026-12-05 Stage 2A (documentation only) |
| Formal disposition (Stage 1) | **PARTIAL — owner acceptance pending** |
| Expected (checklist) | New tickets CompanyId **1094** / tenant Anmol Industries Ltd; queue does not show other-tenant data |

## Positive evidence (same-tenant / Anmol Industries Ltd)

| Source | What it shows | Limitation |
|---|---|---|
| Ticket detail **TENANT:** banners on session creates (e.g. IR/SR detail screenshots under UAT-01–13 packs) | UI label **Anmol Industries Ltd** on formal session tickets | Banner is branding/tenant label — **not** a numeric CompanyId field |
| `screenshots/UAT-15-ticket-queue-AllOpen.png` | All Open queue capture during session | Single-tenant Appsuat session; no other-company rows asserted by inspection protocol |
| `screenshots/UAT-15-ticket-queue-PendingApprovals.png` | Pending Approvals queue capture | Same as above |
| `../evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/uat-db-baseline-snapshot.md` | Historical read: CompanyId **1094** ticket population; **Other = 0** at baseline snapshot time | Baseline snapshot — **not** a live post-session DB re-read in Stage 2A; Stage 2A did **not** execute SQL |

## Negative evidence (other-tenant cannot be accessed)

| Claim | Status |
|---|---|
| Live UI proof that another tenant’s tickets are invisible / inaccessible | **Not present** in this pack |
| Live create/login as `CompanyId ≠ 1094` actor | **Not executed** (no Active other-company fixture; consistent with D5 constraint) |
| Cross-tenant denial via UI | **Not claimed** |

UI branding (“Anmol Industries Ltd”) and a queue photographed under a 1094-only session **do not** prove cross-tenant isolation.

## Distinction required for owner acceptance

| Evidence class | Supported by current pack? |
|---|---|
| Positive: session tickets show Anmol Industries Ltd tenant banner | **Yes** (UI) |
| Positive: baseline DB historically only 1094 tickets | **Yes** (quoted baseline snapshot; not re-run here) |
| Negative: other-tenant ticket access denied / absent | **No** conclusive live negative proof |

## Formal claim

**PARTIAL.** Do not claim cross-tenant isolation is fully proven by UI branding or a single-tenant queue. Owner acceptance pending.
