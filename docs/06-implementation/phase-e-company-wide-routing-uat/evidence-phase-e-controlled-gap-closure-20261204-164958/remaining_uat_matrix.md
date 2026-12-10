# Remaining UAT Matrix — Phase E

Statuses: **PASS** | **FAIL** | **BLOCKED** | **NOT PERFORMED**

| Scenario | Expected | Existing evidence | Remaining action | Env | Status |
| --- | --- | --- | --- | --- | --- |
| DEF-001 initializer fix | SetInitializer(null); CreateTicket no model crash | `…134859/` remediation + this session EfInitializerTests | Appsuat live smoke after deploy | appsuat | Localhost **PASS**; appsuat **BLOCKED** |
| IR lifecycle | Create→route→process→close | `…153930/` IR26120013 | Re-run on appsuat after OD-02 | appsuat | Localhost **PASS**; appsuat **NOT PERFORMED** |
| SR reject path | Reject reason mandatory; Rejected terminal | `…153930/` SR26120009 | Optional appsuat re-run | appsuat | Localhost **PASS** |
| SR approve→fulfil→close | Manager approve→group claim→close | `…160908/` SR26120010 | Re-run on appsuat after OD-02 | appsuat | Localhost **PASS**; appsuat **NOT PERFORMED** |
| Fail Create | No ticket when no route | `…160908/` OD-07 | Re-confirm after any IsCompanyDefault change; appsuat re-run | both | Localhost **PASS** |
| Parent-category agent | Parent map wins | IR26120013 + map Id 6 | None required localhost | localhost | **PASS** |
| Same-company cross-branch reassign | Allowed | IR26120013 AHO523→S522 | Appsuat optional | localhost | **PASS** |
| Agent>group same leaf (live UI) | Agent assignee; group null | Unit tests only | OD-05 owner accept B **or** authorize A dual map | localhost | Live UI **NOT PERFORMED** |
| Agent>group precedence (rules) | Global agent before group; Item→Cat→Parent | Code + SupportGroupTests this session | Owner accept as OD-05 B | repo | Code+tests **PASS** |
| Company default / HOD win | Route to IT-HOD Group | Config: no IsCompanyDefault | OD-04 roster + reversible config + create test | localhost then appsuat | **BLOCKED** |
| Cross-company reassign (live UI) | Denied; no mutation | No other-co user | OD-06 A/B **or** accept C | — | Live UI **NOT PERFORMED** |
| Cross-company denial (code/tests) | Same CompanyId required | TicketUpdateService + SupportGroupTests | Owner accept as OD-06 C | repo | Code+tests **PASS** |
| Group 2 untouched | Inactive | Observation | Keep inactive | both | **PASS** |
| Orphan-unassigned = 32 | Unchanged | Gap-closure DB | Monitor; do not rewrite | AnmolDristiDev | **PASS** (last observed) |
| Appsuat formal E2E | Full IR/SR matrix on remediated DLL | Gate `…153412/` BLOCKED | OD-02 deploy + live SHA + smoke + E2E auth | appsuat | **BLOCKED** |
| F1.3 re-apply / EF Update-Database | Must not run | Prior apply record | Do nothing | — | Safeguard **PASS** (not rerun) |
