# UAT-15 — Tenant Isolation Evidence Assessment

| Field | Value |
|---|---|
| Prepared | 2026-12-05 |
| Mode | Read-only consolidation of existing repository artifacts + source review |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Formal checklist | `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` (UAT-15) |
| Prior Stage 2A write-up | `…/evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-15-tenant-isolation-evidence.md` |
| Owner D5 | `…/evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md` — live cross-company UI → **NOT TESTED** (Option C: code + unit tests) |
| Related UAT-12 | Live cross-company assignment denial formally **NOT TESTED** under D5 |
| Source review | `ItsmTenantContext`, `TicketListService`, `TicketDetailService`, `TicketUpdateService`, `ItsmTicketAccess`, `SupportGroupRules`, `DispatchService`, `TicketDetail.aspx.cs` — **no source changes** |
| SQL / Appsuat | **Not executed** in this assessment |

Screenshot paths below are relative to  
`docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-appsuat-uat-session-20261205-043851/screenshots/`  
unless noted.

Evidence class legend:

| Class | Meaning |
|---|---|
| **UI** | Appsuat screenshot observation |
| **Case** | Session execution markdown quoting observed or expected fields |
| **Src** | Production source behaviour (not a live Appsuat observation) |
| **Unit** | Automated rules/unit test in repository (quoted; not re-run here) |
| **DB** | Direct database read — **none re-executed** in this assessment; baseline snapshot is a **quoted prior record** |

---

## 1. Executive result

**UAT-15 remains PARTIAL.**

Existing Phase E evidence demonstrates **same-company positive UI presence** (TENANT banner **Anmol Industries Ltd** on formal session ticket details; All Open / Pending Approvals queues under 1094 actors) and a **quoted historical DB baseline** that recorded only `CompanyId = 1094` tickets (`Other = 0`). It does **not** demonstrate live **cross-company** queue absence, detail denial, or assignment denial in the UI.

Cross-company denial is covered only as **Src + Unit** under owner **D5 Option C**, which already marks related live case **UAT-12** as **NOT TESTED**. Queue screenshots show **Branch** columns and impersonation banners; they do **not** display numeric `CompanyId`, and the TENANT badge prefers company **name** over numeric id when `Company_Description` resolves (`FormatTenantBadge`). A tenant name banner alone does **not** prove the underlying `CompanyId` boundary.

Do **not** mark UAT-15 **PASS** until the owner either (a) accepts PARTIAL scope under D5 for denial claims plus the positive UI/name evidence, or (b) closes the minimum additional items in §6.

---

## 2. Source behaviour (review only — not live proof)

| Topic | Source fact | Class |
|---|---|---|
| Tenant resolution | `ItsmTenantContext.ResolveCompanyId(employeeCode)` reads live `MST_UserMaster.CompanyId`; missing/non-positive → **0** (fail closed). Session company keys are not the source. | Src |
| Queue scope | `TicketListService` queues (`GetOpenQueue`, `GetAgentQueue`, `GetMyTickets`, `GetApprovalQueue`, mapped unassigned, etc.) resolve actor company then `BuildQueueQuery(...).Where(t => t.CompanyId == actorCompanyId)`. Missing company → empty list. | Src |
| Detail access | `TicketDetailService.GetTicketDetail` requires `ResolveCompanyId(actor) == authorizedCompanyId`, then loads only `t.Id == ticketId && t.CompanyId == actorCompanyId`, then `ItsmTicketAccess.CanViewTicket` which fails if `ticketCompanyId != authorizedCompanyId`. | Src |
| Mutation load | `TicketUpdateService` loads mutable tickets with `t.CompanyId == actorCompanyId`; `RequireRecordedTenant` blocks null `CompanyId` tickets. Cross-tenant id → “Ticket not found or access denied.” | Src |
| Assignment denial | `ReassignTicket`: Active target required; if `assignee.CompanyId` missing or ≠ `ticket.CompanyId` → Fail same denial message **before** assignee write / Reassignment audit. Group membership checks also pass `ticket.CompanyId`. | Src |
| Agent / group pickers | `GetActiveAgents(actorCode)` SQL-filters `UserMasters.CompanyId == companyId` then `ActiveAgentLookupRules.IncludeEmployee`. Group membership / dispatch mappings require employee + support-group company match (`ItsmTicketAccess`, `DispatchService`, `SupportGroupRules`). | Src |
| Approvals / workflow | Approval **queue** joins pending approvals to company-scoped tickets. Approve/reject paths load via tenant-bound mutable ticket. `CanApproveTicket` itself checks pending-row + not-own-request; company binding is on the ticket load / queue, not a separate company predicate inside `CanApproveTicket`. | Src |
| TENANT UI badge | `lblTenantBadge` = `FormatTenantBadge(CompanyName, CompanyId)`: if name present → **name only**; else `"Company " + id`; else `"Tenant not recorded"`. Numeric **1094** is **not** shown when name resolves. | Src |
| Switch User | Impersonation overwrites `Session["WORKMAN"]`; subsequent `ResolveCompanyId` uses the **impersonated** employee’s `CompanyId`. Formal session used AHO445 → AHO540 (both same-company fixtures per case packs). Cross-company Switch User would change tenant scope to the target’s company — **not** exercised as a negative test. | Src |
| Unit tests | `tests/ITSM.SupportGroupTests/Program.cs`: `CrossCompanyAndCrossGroupAssignmentDenied`, `CrossCompanyAndCrossGroupReassignDenied`, `CrossCompanyAgentFallsThrough`, ActiveAgent P2 other-company / null-company exclusions. Prior quoted green run: `evidence-phase-e-post-commit-build-20261204-182137/` — **not re-run** here. | Unit |

---

## 3. Evidence inventory (existing artifacts)

### 3.1 Dedicated UAT-15 UI

| Artifact | What is visible | Limitation |
|---|---|---|
| `UAT-15-ticket-queue-AllOpen.png` | Impersonating AHO540 (original AHO445); **All Open**; count **89**; visible rows include IR26120017/16, SR26120011/05 across branches (Greater Noida Plant, Corporate East, Sales North). No Company / CompanyId column. | Single-tenant session view; cannot prove other-company tickets are filtered out |
| `UAT-15-ticket-queue-PendingApprovals.png` | Same Switch User context; queue capture with Pending Approval tickets (e.g. SR26120002, CR26110010, SR26110019/18); branches Sales East / Corporate East; count **16**. No CompanyId column. | Same limitation; proves Pending Approvals content under 1094 actor, not cross-tenant denial |

### 3.2 Same-tenant positive UI (shared with UAT-01–13)

| Artifact (examples) | What is visible |
|---|---|
| `UAT-01-ticket-detail-IR26120018.png` (and peer create/detail shots for UAT-02/03/05/07/08/10/11/13) | Banner **TENANT: Anmol Industries Ltd**; formal session ticket numbers / titles |
| Case packs `UAT-01-…` … `UAT-13-…` under session folder | Expected/actual text often states **CompanyId 1094** | Numeric id is **case assertion**, not a field visible on the TENANT badge in screenshots |

### 3.3 Quoted DB baseline (not re-read)

| Artifact | Quoted fact | Class |
|---|---|---|
| `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/uat-db-baseline-snapshot.md` | Ticket population: CompanyId **1094** = 97; **Other = 0** | DB *(quoted prior record)* |

### 3.4 Cross-company / D5 packs (not live UI PASS)

| Artifact | Role |
|---|---|
| `…/FREEBUFF-CROSS-COMPANY-ENFORCEMENT-REVIEW.md` | Points FreeBuff at `ReassignTicket` company gate, `ItsmTicketAccess`, SupportGroupTests |
| `OWNER-DECISION-RECORD-D2-D3-D5.md` | D5 Option C; UAT-12 live UI **NOT TESTED** |
| `OD-06-CROSS-COMPANY-TEST-DECISION.md` | Options A/B/C; live UI blocked without other-company Active fixture |
| `UAT-15-tenant-isolation-evidence.md` (Stage 2A) | Already **PARTIAL**; no live negative proof |

### 3.5 Explicitly absent

| Claim | Status |
|---|---|
| Live UI: other-tenant ticket invisible in queue | **Missing** |
| Live UI: cross-company ticket detail → access denied / null | **Missing** |
| Live UI: cross-company assign/reassign denied (UAT-12) | **NOT TESTED** (D5) |
| Live create/login as `CompanyId ≠ 1094` | **Not executed** (no Active other-company fixture on AnmolDristiDev per D5 verification quotes) |
| Post-session DB CompanyId distribution re-query | **Not in this assessment** (SQL not run) |
| Fresh SupportGroupTests execution this consolidation | **Not run** |

---

## 4. Evidence matrix (UAT-15 claims)

| Claim | Required evidence | Existing evidence | Class | Assessment |
|---|---|---|---|---|
| Same-company ticket **visibility** (queue) | Queue under 1094 actor shows in-tenant tickets | `UAT-15-ticket-queue-AllOpen.png`; Pending Approvals capture | UI | **PASS** (positive presence only) |
| Same-company ticket **detail** / tenant label | Detail shows Anmol Industries Ltd | e.g. `UAT-01-ticket-detail-IR26120018.png` + peer details | UI | **PASS** for **name** banner; **PARTIAL** for numeric CompanyId **1094** (not on badge when name resolves) |
| New UAT tickets CompanyId **1094** | Numeric tenant on created tickets | Case packs assert 1094; baseline DB quoted Other=0; **no** live post-create CompanyId screenshot/DB dump in this consolidation | Case + DB*(quoted)* | **PARTIAL** — not UI-proven as numeric id |
| Cross-company queue **invisibility** | Other-company rows absent **because filtered**, not merely because DB has none | Single-tenant queues only; baseline Other=0 means absence is **ambiguous** | UI / DB*(quoted)* | **MISSING** as isolation proof |
| Cross-company **detail** denial | Attempt `?id=` (or equivalent) for other-company ticket → denied / not found | Not present | — | **MISSING** (live); **Src** encodes deny-closed load |
| Cross-company **assignment** denial | Reassign/claim to other-company Active user denied; no mutation | UAT-12 **NOT TESTED**; Src `ReassignTicket` gate; Unit CrossCompany*Denied | Src+Unit | **NOT TESTED** live; Src/Unit **present** under D5 |
| Tenant-scoped **employee** selection | Agent dropdown only same-company Active | No dedicated UAT-15 picker screenshot asserting exclusion of other-company codes; Src `GetActiveAgents` + Unit IncludeEmployee other-company false | Src+Unit | **PARTIAL** (implementation evidenced; live UI picker isolation **not** screenshot-proven) |
| Tenant-scoped **support group** selection / membership | Groups/members filtered by ticket/actor company | Src `DispatchService` / `ItsmTicketAccess` / `SupportGroupRules`; no UAT-15 negative UI | Src+Unit | **PARTIAL** same as above |
| Tenant isolation in **approval / workflow** | Approval queue company-scoped; approve/reject only same-tenant tickets | Positive: Pending Approvals screenshot + UAT-07/08 approval/rejection under same tenant; no cross-tenant approval attempt | UI+Src | **PARTIAL** (same-tenant workflow PASS; cross-tenant approval denial **MISSING** live) |
| Banner vs CompanyId boundary | Prove badge maps to `Ticket.CompanyId` filter | Badge shows name; queues lack CompanyId column; filter is Src-only | UI vs Src | Banner **alone** does **not** prove CompanyId boundary — see §5 |

---

## 5. Tenant banner vs CompanyId boundary

| Observation | Implication |
|---|---|
| Detail UI shows **TENANT: Anmol Industries Ltd** | Confirms company **description** joined for display |
| `FormatTenantBadge` omits numeric id when name is present | Screenshots **cannot** be read as “CompanyId = 1094” without separate DB/case proof |
| Queue UI shows **Branch**, not CompanyId | Multi-branch rows (Corporate East, Sales North, …) are **intra-tenant** branch diversity, not multi-tenant proof |
| Appsuat session actors are 1094-scoped; DB historically Other=0 | Empty other-tenant set means “no leakage observed” ≠ “filter denied other-tenant rows” |
| Source enforces `Ticket.CompanyId == actorCompanyId` on list/detail/mutate | Strong **Src** isolation contract — must remain classed as source evidence, not UI PASS |

**Conclusion:** Existing UAT-15 screenshots that show only the tenant **name** banner (or queues without a CompanyId column) are **insufficient** as sole proof of the `CompanyId` boundary. They support same-tenant branding/visibility, not cross-tenant enforcement.

---

## 6. Missing evidence and minimum additional UAT to close

### 6.1 Missing / incomplete

1. Live **negative** cross-company queue / detail / assign proof (**or** explicit owner acceptance that D5 Option C covers UAT-15 denial claims, not only UAT-12).
2. UI or retained DB evidence that formal session tickets carry numeric **CompanyId = 1094** (badge currently name-only).
3. Dedicated screenshot that agent/reassign dropdown contains only same-company employees (positive list + absence of known other-company code if fixture exists).
4. Fresh SupportGroupTests run artifact attached to this remediation pack (optional if owner accepts prior quoted 88-PASS record).
5. Post-session CompanyId distribution query (optional corroboration; **not** a substitute for negative isolation if Other remains 0).

### 6.2 Minimum additional evidence (owner choose one track)

**Track A — Accept D5 for UAT-15 denial (smallest path to owner PASS under Option C)**

| # | Evidence item | Class |
|---|---|---|
| A1 | Written owner acceptance that UAT-15 cross-company **denial** claims are satisfied by the same D5 Option C standard as UAT-12 (cite `TicketUpdateService.ReassignTicket`, `TicketListService`/`TicketDetailService` company filters, `CrossCompanyAndCrossGroup*Denied`, ActiveAgent IncludeEmployee tests) | Decision |
| A2 | One retained proof of numeric CompanyId **1094** on ≥1 formal session ticket (authorized read-only DB sample **or** temporary UI showing id) — closes name-vs-id gap | DB or UI |
| A3 | Keep UAT-12 as **NOT TESTED** live; do not relabel it PASS | Checklist hygiene |

After A1–A2, UAT-15 can move to **PASS (with D5 denial waiver)** only if the owner explicitly accepts that wording. Without A1, verdict stays **PARTIAL**.

**Track B — Live multi-tenant negative (closes without Option C waiver for isolation)**

| # | Evidence item | Class |
|---|---|---|
| B1 | Authorize OD-06 Option A or B fixture (`CompanyId ≠ 1094` Active user and/or other-company ticket) | Owner + data |
| B2 | Screenshot: other-company ticket **absent** from All Open / Pending Approvals for a 1094 actor | UI |
| B3 | Screenshot: 1094 actor opens other-company ticket detail → access denied / not found | UI |
| B4 | Screenshot: reassign/claim to other-company Active target denied; assignee unchanged (also closes UAT-12 live) | UI |
| B5 | Optional: other-company actor cannot see 1094 ticket | UI |

Track B is the only path that converts cross-company claims from **NOT TESTED / MISSING** to live **PASS**.

---

## 7. Limitations

- This assessment did **not** execute SQL, connect to Appsuat for new actions, rebuild/re-run unit tests, or modify source.
- DB baseline Other=0 is a **quoted** prep-time snapshot, not a 2026-12-05 post-session re-read in this file.
- Switch User in formal evidence is same-company impersonation; it does not stress cross-tenant `ResolveCompanyId`.
- Remediation working-tree changes to list/update services (P-1/P-2/P-3/PA) are **not** claimed as Appsuat-proven for UAT-15; Appsuat session predates or is independent of this consolidation’s remediation verification pack. Isolation claims above cite **committed HEAD** behaviour as reviewed in tree; dirty working-tree edits were not treated as certified UAT evidence.
- Do not treat Src/Unit as UI evidence.

---

## 8. Verdict

| Verdict | Status |
|---|---|
| **PASS** | **No** — denial and numeric CompanyId gaps remain |
| **PARTIAL** | **Yes** — same-tenant UI banners + queues + Src/Unit denial contract + quoted 1094-only baseline; owner acceptance still pending |
| **NOT TESTED** | Applies to **live cross-company UI denial** (aligned with UAT-12 / D5), not to the whole of UAT-15 |

**UAT-15 remains PARTIAL.** Stop for owner / FreeBuff review.
