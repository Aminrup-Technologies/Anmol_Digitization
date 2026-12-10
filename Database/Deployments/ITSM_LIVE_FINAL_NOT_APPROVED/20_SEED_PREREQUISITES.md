# Business seed-data prerequisites — NOT APPROVED FOR EXECUTION

**Package:** `ITSM_LIVE_FINAL_NOT_APPROVED`  
**CompanyId:** 1094  
**Rule:** Structural schema (stages 02–09) is separate from owner-supplied operational seed data.  
**This package does not invent** ticket statuses, categories, SLA targets, calendars, approval chains, support groups, routing rows, or employee assignments.

Quoted LIVE reconciliation (`docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md`): all operational ITSM tables empty (0 rows). Stage `04` only seeds two global `MST_SlaMetricDefinition` codes (`Response`, `Resolution`).

## Minimum owner inputs for operational readiness

| Area | Template | Owner must supply |
|---|---|---|
| Eight ticket statuses | `21_SEED_TicketStatuses_TEMPLATE.sql` | Status codes, names, IsActive, order |
| Category / SubCategory / Item | `22_SEED_CatalogHierarchy_TEMPLATE.sql` | Hierarchy names for 1094 |
| Priority / Impact / Urgency / RequestType | `23_SEED_PriorityImpactUrgencyRequestType_TEMPLATE.sql` | Lookup values + matrix if used |
| SLA calendars + business hours | `24_SEED_SlaCalendarsBusinessHours_TEMPLATE.sql` | Time zone, days, open/close, holidays |
| SLA policies + targets | `25_SEED_SlaPoliciesTargets_TEMPLATE.sql` | Policy names, Response/Resolution minutes, applicability |
| Approval configuration | `26_SEED_ApprovalConfiguration_TEMPLATE.sql` | Approver chain for 1094 |
| Support groups + routing | `27_SEED_SupportGroupsRouting_TEMPLATE.sql` | Groups, members, company default, mappings |
| ITSM_Agent UserRole grants | `10_AgentAssignment_Inventory_FINAL.sql` | Named Active EmployeeCodes for CompanyId 1094 |

## Execution rule

1. Complete schema + RBAC stages and structural postflight first.  
2. Owner fills templates with approved values (replace every `REPLACE_*`).  
3. Separate CAB/owner approval for seed execution.  
4. Re-run `90_POSTFLIGHT.sql` — structural may PASS while operational remains BLOCKED until seeds/agents exist.

## Explicit non-seeds

- No default UserRole agent grants (`10_*` inventory only).  
- No attachment storage path values.  
- No silent mapping deactivation.  
- No ITSM_Manager blanket approval authority (WHO-1 Option A).
