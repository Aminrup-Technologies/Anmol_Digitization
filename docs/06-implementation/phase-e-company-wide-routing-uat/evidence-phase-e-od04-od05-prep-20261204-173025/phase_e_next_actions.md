# Phase E — Next Actions (Post Prep)

## Immediate owner decisions / authorizations

| # | Action | Type | Blocks |
| --- | --- | --- | --- |
| 1 | Resolve OD-04 roster vs HR: confirm **explicit membership** `{AHO445,B0704,AHO004,AHO523}` **or** revise to HR direct reports of AHO445 (currently AHO539) | Decision | IT-HOD Group create |
| 2 | Authorize create dedicated **IT-HOD Group** via Support Group Config (`CreateGroup` → identity Id) | Authorization | OD-04 config |
| 3 | Authorize members + one TL (recommend AHO445) + activate + later `IsCompanyDefault` | Authorization | HOD fallback UAT |
| 4 | Authorize OD-05 Option A temp dual maps on Software ItemId 4 + one IR + rollback | Authorization | Optional confidence test |
| 5 | OD-02: authorize **deploy** of `5576B73C…` to appsuat + live hash | Authorization | Formal appsuat UAT |
| 6 | After deploy: appsuat smoke + E2E | Authorization | Phase E close |

## Already closed / accepted (no re-open)

| Item | Status |
| --- | --- |
| OD-05 Option B | Accepted |
| OD-06 Option C | Accepted |
| OD-07 Fail Create / OD-03–08 SR path | Prior PASS packs |
| OD-02 candidate SHA | `5576B73C…` preferred; deploy still open |

## Recommended sequence

1. Resolve roster discrepancy (#1).  
2. Optional: execute OD-05 Option A (#4) **before** company default.  
3. Create/configure IT-HOD Group (#2–3); HOD create test; rollback plan ready.  
4. OD-02 appsuat deploy (#5–6).  
5. Explicit Phase E closure statement.

## Stop line

**No database, IIS, source, or routing configuration was changed in this pack.**  
Any mutation requires the authorizations above.
