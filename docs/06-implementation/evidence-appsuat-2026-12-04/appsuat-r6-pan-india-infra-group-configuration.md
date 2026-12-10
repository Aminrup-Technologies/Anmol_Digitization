# appsuat — Pan India Infra Team Support Group Configuration

**Date / time:** 04 December 2026 ~08:40–08:45 IST  
**Environment:** https://appsuat.anmolindustries.com  
**Administrator:** AHO445 (Kaushik Kumar Majhi) — Corporate East  
**Mode:** Controlled UAT configuration via `SupportGroupConfig.aspx` UI only  
**Tickets:** Not created (stop after configuration attempt)

## Verdict

**NOT READY FOR R6 TICKET UAT.**

The application UI binds each Support Group to the administrator session **CompanyId + Branch** (here: Anmol Industries Ltd / **Corporate East**). There is **no** company-wide / all-branch / PAN India scope control. Membership requires the employee’s branch to match the group branch. Required Team Leader **B0704** and members **B0718**, **S522** fail that rule. Infrastructure category mappings were **not** applied (would not satisfy PAN India routing and would risk disturbing Corp East Server routing already owned by Local UAT Gap R6 Group).

## 1. Existing configuration inspection

| Check | Result |
|---|---|
| Search `Pan India Infra Team` (before create) | **Not present** |
| Existing groups (Corp East scope) | `Local UAT Gap R6 Group` — Active; TL Dinabandhu Adhikary (AHO523); members=1 |
| Duplicate create avoided after first create | Reloaded; single `Pan India Infra Team` row |
| Category catalog “Infrastructure” parent | **No parent named Infrastructure** |
| Active CreateTicket parents observed | Non-SAP Apps, Network, Software, Server, Punch, Storage (SAP / HR Application inactive) |
| Likely infra parents for future mapping | Network, Server, Punch, Storage (owner must confirm which set = “Infrastructure”) |

Evidence: `appsuat-r6-panindia-sgconfig-before-create.png`

## 2. Employee eligibility (Switch User home identity)

| Code | Name | Status (Switch User) | Designation | Zone / Sub-Zone | Same branch as AHO445 Corp East group? | In member dropdown? | Membership action |
|---|---|---|---|---|---|---|---|
| B0704 | Sachin Srivastava | Active | Manager [J3] | North, **Corporate North** | **No** | **No** | **Stopped** — not eligible for Corporate East group |
| AHO085 | Swarup Ghosh | Active | Assistant Manager [J1] | East, **Corporate East** | **Yes** | **Yes** | Saved as Active Member (not TL) |
| B0718 | Harsh Kumar Tripathi | Active | Senior Executive [O3] | North, **Greater Noida Plant** | **No** | **No** | **Stopped** |
| S522 | Tinku Kumar Roy | Active | Senior Executive [O3] | East, **Dankuni Staff Plant** | **No** | **No** | **Stopped** |

Notes:
- Search `S522` also returns **BS522** Chandan Raj (Hajipur Plant). Correct identity used: **S522 Tinku Kumar Roy**.
- App rule (UI-enforced): member dropdown lists only Active employees in the **group branch**; UpsertMember rejects cross-branch employees (“Employee is not in this group's branch.”).
- Forced client-side insert of B0704 into the dropdown was **not** a valid path; ASP.NET Event Validation rejected the postback (`Invalid postback or callback argument`). Evidence: `appsuat-r6-panindia-b0704-forced-postback-blocked.png`.

## 3. Group create / verify

| Field | Saved / observed |
|---|---|
| Group name | **Pan India Infra Team** |
| Branch scope (UI) | **Corporate East only** (from AHO445 session) — **not** PAN India |
| Company | Admin company (Anmol Industries Ltd) via tenant resolution |
| Active | **No** (inactive) |
| Team Leader | **None** (required B0704 cannot be added) |
| Active members | **AHO085** Swarup Ghosh only |
| Taxonomy mappings | **None** |

Create message: `Group created (inactive until a Team Leader is set and activated).`

Activate attempt without TL: `An active support group requires one active Team Leader.`

Reload after navigate confirmed persistence: group still present; AHO085 still listed; Active=No; TL blank.

Evidence:
- `appsuat-r6-panindia-group-list-inactive.png`
- `appsuat-r6-panindia-members-aho085-only.png`

## 4. Infrastructure routing

**Not configured.**

Reasons:
1. PAN India multi-branch routing cannot be expressed in this UI (single BranchId per group + mapping).
2. Required group structure incomplete (no B0704 TL; missing B0718/S522).
3. Mapping Corp East Network/Server/Punch/Storage now would not meet the stated PAN India objective and could conflict with existing `Local UAT Gap R6 Group` Server mapping.

No unrelated category mappings were changed.

## 5. Blockers (owner decisions needed)

1. **UI limitation — PAN India scope:** Support groups and taxonomy mappings are branch-scoped to the admin’s session branch. No supported all-branch / company-wide option was found. Do not invent null/arbitrary branch IDs.
2. **Cross-branch membership:** B0704, B0718, S522 are Active but on other branches; cannot join a Corporate East group without employee-master / product-capability change (prohibited in this activity).
3. **Team Leader:** Required TL B0704 is Corporate North → group cannot be activated under Corporate East.
4. **“Infrastructure” taxonomy:** No catalog parent named Infrastructure; owner must name the exact parent/category set to map once a viable group model exists.
5. **DEF-P1B-002 linkage:** Sales East / multi-branch support-group fixture gap remains open; this attempt does **not** close it.

## 6. READY FOR R6 TICKET UAT?

| Gate | Status |
|---|---|
| Group exists with required name | Partial (Corporate East shell only) |
| Active | Fail |
| TL B0704 | Fail |
| Members AHO085 / B0718 / S522 | Partial (AHO085 only) |
| PAN India branch coverage | Fail — UI cannot represent |
| Infrastructure mappings | Not done |
| Auto individual assignment | N/A (no routing configured) |

**READY FOR R6 TICKET UAT: NO**

Do not run R6-INFRA-01…12 until owner resolves branch/PAN India model and eligible membership.

## 7. Evidence index

| File | What |
|---|---|
| `appsuat-r6-panindia-sgconfig-before-create.png` | Pre-create Corp East groups |
| `appsuat-r6-panindia-group-list-inactive.png` | Created group inactive, 1 member |
| `appsuat-r6-panindia-members-aho085-only.png` | Members reload: AHO085 only |
| `appsuat-r6-panindia-b0704-forced-postback-blocked.png` | Illegal cross-branch postback blocked |
| This file | Configuration report |
