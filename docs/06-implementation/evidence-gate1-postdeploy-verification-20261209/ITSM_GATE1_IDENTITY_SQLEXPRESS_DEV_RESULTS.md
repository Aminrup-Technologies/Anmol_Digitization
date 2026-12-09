# Gate 1 identity Steps A–E — SQLEXPRESS Dev results pack

**Environment:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`  
**Not AppSuat.** These results do **not** clear AppSuat checklist §5 or matrix §6 in `ITSM_GATE1_IDENTITY_VERIFICATION_HANDOFF.md`.  
**No Gate 1 retest PASS** is declared from this pack.

**Attestation:** `sqlexpress-dev-identity-executor-attestation.md`

---

## Step A — Tickets

| Id | TicketNumber | CompanyId | AssigneeCode | RequesterCode | SupportGroupId | StatusId |
|---|---|---|---|---|---|---|
| 133 | SR26120025 | **1094** | AHO456 | AHO343 | NULL | 3 |
| 136 | IR26120029 | **1094** | AHS1767 | AHO364 | NULL | 4 |

Both tickets are group-less on this database (`SupportGroupId` NULL).

## Step B — Named candidates (`@TicketCompanyId = 1094`)

| ProposedRole | Code | Name | Agent | Admin | Gate1DecisionAClass |
|---|---|---|---|---|---|
| EligibleAgentCandidate | AHO489 | Anindita Dam | Y | N | **ELIGIBLE_AGENT_PATH** |
| GroupLeadAndAgentCandidate | AHO523 | Dinabandhu Adhikary | Y | N | **ELIGIBLE_AGENT_PATH** |
| IrMappedAgentCandidate | AHS1767 | Ajay Kumar | N | N | **ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT** |
| CurrentSrAssignee | AHO456 | Nabarun Basu | Y | N | **ELIGIBLE_AGENT_PATH** |
| IneligibleCandidate | AHO450 | Ram Kumar Sinha | Y | N | **ELIGIBLE_AGENT_PATH** (proposed negative **fails** on Dev) |
| OperatorHost | AHO445 | Kaushik Kumar Majhi | N | Y | **ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT** (Admin-alone) |
| SecondGroupLeadCandidate | AHO540 | Subrat Kumar Patra | Y | Y | **ELIGIBLE_AGENT_PATH** |
| IrRequesterCandidate | AHO364 | Ramesh Chandra Nayak | N | N | **ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT** |

## Step C — Active same-company `ITSM_Agent` inventory

Count = **11** (complete under MCP TOP 20). Codes: AHO085, AHO450, AHO456, AHO466, AHO489, AHO523, AHO539, AHO540, AHS1312, B0704, D002.  
**AHS1767 is not** in this inventory on Dev.

## Step D — AHO523 Group Lead

| SupportGroupId | Name | QualifiesAsGate1GroupLeadForTicketCompany |
|---|---|---|
| 1 | Local UAT Gap R6 Group | **Y** (Active group + Active TL membership + employee Active company 1094) |

## Step E — Requesters

| Ticket | RequesterCode | Name | Same company |
|---|---|---|---|
| SR26120025 | AHO343 | Jiten Das | Y |
| IR26120029 | AHO364 | Ramesh Chandra Nayak | Y |

---

## Dev-only interpretation (not AppSuat lock)

If this database were used for fixture planning (Dev only):

| Need | Dev observation |
|---|---|
| Eligible agent | AHO489 / AHO523 / AHO456 / AHO540 / AHO450 (and Step C list) |
| Ineligible (no `ITSM_Agent`) | **AHO445** (Admin-alone) or **AHO364**; AHO450 is **not** ineligible on Dev |
| IR mapped agent RoleKey | **AHS1767 lacks `ITSM_Agent`** on Dev — Decision A negative relative to mapping assumption |
| Group Lead | AHO523 qualifies on Local UAT Gap R6 Group |
| SR requester | AHO343 |

## Artefacts

- `sqlexpress-dev-identity-stepA-tickets.csv`
- `sqlexpress-dev-identity-stepB-candidates.csv`
- `sqlexpress-dev-identity-stepC-agent-inventory.csv`
- `sqlexpress-dev-identity-stepD-grouplead-aho523.csv`
- `sqlexpress-dev-identity-stepE-requesters.csv`
- `sqlexpress-dev-identity-executor-attestation.md`
