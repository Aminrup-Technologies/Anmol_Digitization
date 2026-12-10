# Routing Gap Test Plan — Parent / Precedence / Fail Create / HOD

Read-only configuration basis: CompanyId **1094** on `AnmolDristiDev`. No mapping or group changes in this assessment.

## 1. Company IT HOD fallback

### Current evidence

| Group Id | Name | IsActive | IsCompanyDefault |
|---|---|---|---|
| 1 | Local UAT Gap R6 Group | true | **false** |
| 2 | Pan India Infra Team | **false** | **false** |

`SupportGroupRules.ResolveDispatch` step 3 uses `companyDefaultGroupId` only when an active `IsCompanyDefault` group is supplied by `DispatchService`. None exists → HOD fallback unreachable.

### Remaining requirement

Prove Agent → Group → **Company default** → Fail Create chain includes a live company-default win.

### Dependency

**Configuration + owner decision** (not code). Must not invent HOD roster or activate Group 2 without explicit Phase E decision (Group 2 is documented as must-not-activate).

### Owner decision required

1. Designate **which** support group (new or existing Id 1 with flag change) may be `IsCompanyDefault=true` for Company 1094.
2. Name the business owner who owns that designation.
3. Authorize a **controlled, reversible** admin UI/SQL change **outside** this assessment (separate change ticket).
4. Confirm Group Id **2** remains inactive.

### Proposed test (after authorized config only)

| Step | Action | Expected |
|---|---|---|
| 1 | Choose a category with **no** agent and **no** group map (e.g. Software) | — |
| 2 | Create IR/SR | Routes to company-default group; ticket created |
| 3 | DB | `SupportGroupId` = designated default; assignee null |

### Risk / rollback

Changing `IsCompanyDefault` affects all unmapped categories. Rollback: clear flag; verify Software/Non-SAP again Fail Create or re-route as designed.

### Blocks Phase E?

**Yes** for “HOD / company-default fallback” requirement until owner designates and authorizes config. Does **not** block other routing proofs.

---

## 2. Parent-category-only routing

### Current evidence (correction)

Phase E “Parent Category” level = mapping with `CategoryId` set, `SubCategoryId` null, `ItemId` null.

| Map Id | Category | Shape | Agent |
|---|---|---|---|
| 6 | Network (3) | Parent-level | AHO523 |

`IR26120013` used Network > Wi-Fi > Unable to Connect and routed to **AHO523** via map Id 6 → **already PASS** for parent-level agent win.

Prior `ROUTING-EDGE-CASES.md` “NOT PERFORMED” for parent-category is a **reporting misclassification** (see `UAT-COUNT-RECONCILIATION.md`). No new test required for parent-level agent unless owner wants a dedicated screenshot labeled “parent-level map Id 6”.

### Category-level shape (`SubCategoryId` set, `ItemId` null)

No **active** agent or group mapping in that shape for 1094. Item-level maps exist (Punch 17, Storage 18). Testing “category-level (sub only)” would require **new mapping** → invent/config change → **NOT PERFORMABLE** safely now.

---

## 3. Agent precedence over group (same leaf)

### Current evidence

Active categories with maps:

| Category | HasAgentMap | HasGroupMap |
|---|---|---|
| Network | 1 | 0 |
| Server | 0 | 1 |
| Punch | 1 | 0 |
| Storage | 1 | 0 |
| Non-SAP Apps | 0 | 0 |
| Software | 0 | 0 |

**No leaf has both** agent and group mappings.

### Remaining requirement

Same Item/Category node with eligible agent **and** group → agent must win.

### Dependency

**Configuration** — owner must authorize a temporary dual mapping on an existing node (prefer a UAT-only category), or accept code/unit-level proof from `SupportGroupRules` tests if that exists.

### Proposed test (only after authorized dual map)

| Step | Action | Expected |
|---|---|---|
| 1 | Create IR/SR on dual-mapped leaf | Assignee = agent; SupportGroupId null |
| 2 | Rollback dual map | Restore prior single map |

### Blocks Phase E?

**Conditional.** Code implements global agent-before-group; live dual-leaf proof absent. Owner may accept unit/rules evidence **or** require UI dual-leaf. Treat as **open until owner chooses**.

---

## 4. Fail Create (no route)

### Current evidence

- Message constant: `SupportGroupRules.NoDestinationMessage`
- Software (Id 2) and Non-SAP Apps (Id 1): **active items**, **no** agent map, **no** group map, **no** company default
- Create UI already exposes these parent tiles

### Remaining requirement

Attempt create; assert ticket **not** persisted and UI shows NoDestinationMessage (or equivalent).

### Dependency

**Evidence only** — no config invent. Safe on existing catalog **while** `IsCompanyDefault` remains false.

### Proposed test steps

| Step | Actor | Action | Expected |
|---|---|---|---|
| 1 | Controlled requester | Create IR Software > Other Applications > Password Reset (complete required fields) | Create fails; message cites no eligible agent/group/company default |
| 2 | Read-only DB | No new ticket row for that attempt | Confirmed |
| 3 | Optional | Same for Non-SAP Apps > Printer > Paper Jam | Same fail |

### Risk

If owner later sets `IsCompanyDefault`, this path becomes a **HOD win** instead of Fail Create — retest both behaviors after that change.

### Blocks Phase E?

**Yes** for Fail Create acceptance until executed. **Ready to run** in next controlled UAT stage without config change.
