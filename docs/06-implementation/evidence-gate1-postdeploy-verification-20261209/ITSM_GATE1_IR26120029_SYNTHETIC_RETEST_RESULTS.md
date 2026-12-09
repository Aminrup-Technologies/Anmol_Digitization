# ITSM Gate 1 — G1-IR29 Synthetic Incident Retest Results

**Execution window (IST):** 2026-12-09 ~08:55–08:59  
**Application:** AppSuat UAT — `https://appsuat.anmolindustries.com`  
**Owner-confirmed SQL:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / CompanyId **1094**  
**Operator host:** AHO445 (interactive session)  
**Historical IR26120029:** Not modified (remains Resolved).

**Synthetic fixture created:** **IR26120032** (Id **140**) — used exclusively for G1-IR29.  
Report filename retains the owner-requested `…IR26120029_SYNTHETIC…` name; the live fixture number is **IR26120032**.

---

## 1. Synthetic incident identity

| Field | Value |
|---|---|
| TicketNumber | **IR26120032** |
| Id | **140** |
| Title | G1-IR29 Gate 1 Agent Eligibility Retest |
| CompanyId | 1094 |
| Requester | AHO343 (Jiten Das) |
| Initial / final Assignee | **AHO489** (Anindita Dam) |
| SupportGroupId | NULL (group-less) |
| Status | **New** (StatusId 1) |
| Priority | P4 - Low |
| Taxonomy | Punch > Data In/Out > In |
| Description | Synthetic UAT fixture for G1-IR29 only… |

**Final controlled state (left as-is):** New / Assignee AHO489 / group-less. No auto-close or cleanup.

---

## 2. Identity verification (pre-creation)

| Code | Active | Company 1094 | ITSM_Agent | Use |
|---|---|---|---|---|
| AHO343 | Y | Y | N | Requester — **PASS** |
| AHO489 | Y | Y | **Y** | Eligible agent — **PASS** |
| AHO445 | Y | Y | **N** | Ineligible — **PASS** |
| AHO364 | Y | Y | N | Alt ineligible — available |
| AHO523 | Y | Y | Y | Group Lead — available |

AHO450 not used as negative (holds `ITSM_Agent`).

| Environment check | Result |
|---|---|
| AppSuat UI session | **PASS** |
| Duplicate G1-IR29 title search | **None** before create |
| IR26120029 pre-state | Id 136, Resolved, Assignee AHS1767, SupportGroupId NULL — **untouched baseline** |

---

## 3. Creation actions

1. Switch User AHO445 → **AHO343**.  
2. Open `CreateTicket.aspx`.  
3. IR + Punch / Data In/Out / In + Impact Low + Urgency Low.  
4. Title `G1-IR29 Gate 1 Agent Eligibility Retest`; synthetic description.  
5. UI Create Ticket (no SQL INSERT).  
6. Redirected to `TicketDetail.aspx?id=140` → **IR26120032**.

---

## 4. Test-by-test outcomes

| Test ID | Expected (brief) | Actual | Result |
|---|---|---|---|
| **G1-IR29-01** | Record initial routing | Create-time dispatch assigned **AHO489**; SupportGroupId NULL; Status **New**; CompanyId 1094 | **PASS** |
| **G1-IR29-02** | Eligible agent assignment + My Queue + Detail + actions | Already assignee AHO489; My Queue lists **IR26120032**; Detail opens; Actions: Status / Reassign / Override | **PASS** |
| **G1-IR29-03** | Reject ineligible AHO445; assignee unchanged | Reassign picker **excludes** AHO445 (and AHO364); assignee remains AHO489 | **PASS** |
| **G1-IR29-04** | Forged ineligible postback rejected; no data change | Title `ITSM \| Request not accepted`; “No changes were made”; Assignee still AHO489; AuditCount still 1 | **PASS** |
| **G1-IR29-05** | Group Lead cannot claim group-less agent-path | As AHO523: detail visible; **no** Take ownership / Reassign / Actions panel | **PASS** |
| **G1-IR29-06** | Audit successful transitions; note rejection auditability | Created audited (Id 418). Rejected forged attempt **not** audited — limitation | **PASS** (with limitation) |

---

## 5. Before / after incident state (synthetic)

| Field | At create (01) | After negative tests |
|---|---|---|
| AssigneeCode | AHO489 | AHO489 |
| SupportGroupId | NULL | NULL |
| StatusId | 1 (New) | 1 (New) |
| Audit rows | 1 (Created) | 1 (Created) |

No successful reassignment after create (routing already set eligible agent).

---

## 6. Audit findings (`TicketId = 140`)

| AuditId | ActionType | Old → New | Detail | Actor | When |
|---|---|---|---|---|---|
| 418 | Created | → New | IR26120032 | AHO343 | 2026-12-09 08:56:55 |

- Successful create recorded.  
- Forged ineligible reassignment: **no** audit row (same limitation as G1-SR25).  
- UI Audit Trail as AHO523 matched: single Created row.

---

## 7. Evidence paths

`docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/screenshots-g1-ir29/`

| File | Content |
|---|---|
| `01-created-IR26120032.png` | Creation detail (as requester AHO343) |
| `02-AHO489-MyQueue-IR26120032.png` | My Queue includes IR26120032 |
| `03-AHO489-detail-actions-IR26120032.png` | Assignee detail + Actions |
| `04-forged-AHO445-rejected.png` | Capture around forged rejection (authoritative text also in a11y snapshot) |
| `05-AHO523-Lead-IR26120032.png` | Lead view; no claim/reassign actions |

---

## 8. Deviations / notes

1. Historical ticket for this Gate item remains **IR26120029** (Resolved); synthetic fixture number is **IR26120032**.  
2. G1-IR29-02 did not require a second reassignment — routing already assigned eligible AHO489.  
3. Forged rejection UX is ASP.NET “Request not accepted / page data was not valid”, not the BLL toast string.  
4. Rejected attempts are not audited.  
5. Impact/Urgency required explicit hidden-field set on create (UI card click was footer-intercepted once); create still completed via supported form postback.

---

## 9. IR26120029 and unrelated records

| Check | Result |
|---|---|
| IR26120029 Status | Still **Resolved** |
| IR26120029 Assignee | Still AHS1767 |
| IR26120029 SupportGroupId | Still NULL |
| Extra synthetics | Exactly **one** created (IR26120032) |
| Roles / memberships | Unchanged |
| Source / schema / register / commit | Unchanged |
| Pre-existing dirty/untracked | Preserved |

---

## 10. Git status

| Item | Value |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Working tree | Pre-existing M/?? retained; new evidence under `docs/.../evidence-gate1-postdeploy-verification-20261209/` |

---

*End of G1-IR29 synthetic retest. Fixture IR26120032 left New / AHO489. Cleanup requires separate authorization.*
