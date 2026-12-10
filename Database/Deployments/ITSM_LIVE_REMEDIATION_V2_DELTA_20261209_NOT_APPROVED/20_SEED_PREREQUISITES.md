# Business seed-data prerequisites — NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED

**CompanyId:** 1094  
**Rule:** Technical schema (delta stages 02–09) is separate from owner-supplied operational seed data.  
**This package does not invent** ticket statuses, categories, SLA targets, calendars, approval chains, support groups, or routing rows.

Quoted LIVE before-state (`BEFORE_STATE.md`): all operational ITSM tables empty (0 rows). R7 only seeds two global `MST_SlaMetricDefinition` codes (`Response`, `Resolution`).

## Required owner decisions before seed scripts may be authorized

| Area | Template script | Must be supplied by owner |
|---|---|---|
| Eight ticket statuses | `21_SEED_TicketStatuses_TEMPLATE.sql` | Status codes, names, IsActive, order |
| Category / SubCategory / Item | `22_SEED_CatalogHierarchy_TEMPLATE.sql` | Hierarchy names for 1094 |
| Priority / Impact / Urgency / RequestType | `23_SEED_PriorityImpactUrgencyRequestType_TEMPLATE.sql` | Lookup values + matrix if used |
| SLA calendars + business hours | `24_SEED_SlaCalendarsBusinessHours_TEMPLATE.sql` | Time zone, days, open/close, holidays |
| SLA policies + targets | `25_SEED_SlaPoliciesTargets_TEMPLATE.sql` | Policy names, Response/Resolution minutes, applicability |
| Approval configuration | `26_SEED_ApprovalConfiguration_TEMPLATE.sql` | Approver chain for 1094 |
| Support groups + routing | `27_SEED_SupportGroupsRouting_TEMPLATE.sql` | Groups, members, company default, mappings |

## Execution rule

1. Complete schema + RBAC stages and schema-focused verification first.  
2. Owner fills templates with approved values (replace every `REPLACE_*`).  
3. Separate CAB/owner approval for seed execution.  
4. Re-run `90_POSTFLIGHT.sql` — it **fails** while status/catalog seeds remain absent.

## Explicit non-seeds

- No UserRole agent grants here (`10_*` only).  
- No attachment storage path values.  
- No silent mapping deactivation.

