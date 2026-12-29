# ITSM dashboard UTA — 2026-12-29

| | |
| :--- | :--- |
| **When** | 29 December 2026, about 12:18–12:40 IST, with a later signed-in retest |
| **Status** | `execution-record` · localhost only |
| **Actor** | AHO445 / Kaushik Kumar Majhi |
| **Environment** | IIS Express `http://localhost:53713` on a developer PC. Not UAT. Not LIVE. |
| **Authority** | Chat requests: “Perform an UTA on the Dashboard at your level of understanding”, then “signed as AHO445, Perform UAT on the ITSM Dashboard”. This record is not owner acceptance, not a signed UAT, and does not authorize a commit, a SQL run, or a deployment. |

This file records a User Acceptance Test of the ITSM Dashboard from the tester’s understanding of `docs/itsm-dashboard-design-20261229.md` and the 2026-12-29 enrichment in §7 of that file. No existing dashboard UAT/UTA script was found under `docs/`. Certified TA/DA evidence is not rewritten.

An earlier draft of this file, written about 12:18–12:22 IST, recorded dashboard cases UTA-01 through UTA-12 as **NOT RUN** because the signed-in dashboard had not yet been opened. That draft is superseded by the signed-in observations below. The earlier INDEX notes that quote the NOT RUN draft stay as written.

A 12:40 IST signed-in draft of this file recorded UTA-09 as **FAIL** because a screenshot reading of the Region and Department grids was taken to disagree with the scorecard headers. That reading is kept in §5 as a *quoted earlier reading*. A later live dump of the same grids is recorded in §4 and §9. The later dump is the observation used for the UTA-09 result below.

---

## 1. Tester understanding

The dashboard is `AnmolDristi/ITSM/UI/ItsmDashboard.aspx`. Session gate is `WORKMAN` + `USERID` + `BRANCH`. Missing session redirects to login.

Expected surfaces, from the plan and enrichment:

- Sidebar **Dashboard** under ITSM; page title **ITSM | Dashboard**.
- Default period last 30 days; Scope **Self**.
- Company operations when `ITSM.Queue.View` is held: tiles, charts, aging, approvals.
- Scoped operations for assigned work in Self / Reportee / Region / Department.
- Filters: From, To, Scope, Request type, Priority, Home branch, Parent category, Support group.
- Agent scorecard with open, resolved, closed, reopens, SLA %, TAT, CSAT, SLA warn/breach, aging.
- Attention queue; ticket links follow existing ticket view rights.
- Department header should resolve a name from `MST_Department.Department_ID` when a description exists, rather than showing only `1164`.
- Region header is expected to show East or the actual region name.
- CSAT **No responses** is acceptable when no score is stored.

PASS is recorded only for what this run observed.

---

## 2. Script search

Searched `docs/` for an existing ITSM dashboard UAT/UTA script. Found the design note `docs/itsm-dashboard-design-20261229.md` and no dashboard UTA case list. This run therefore used the coverage list in the chat request.

---

## 3. What this run actually did

Times below are from observed browser snapshots, IIS Express logs, and screenshot files on this PC.

1. Listed Cursor browser tabs. One tab was present.
2. Found IIS Express on port 53713 not running. Port 1216 Flame-Ex IIS Express was still running and was left alone.
3. Started IIS Express for `AnmolDristi` on port 53713.
4. Opened `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx`. IIS log: dashboard **302**, then `login.aspx?app=itsm` **200**.
5. Did **not** type a password. Did **not** sign in as another user. Did **not** read `Web.config`. Did **not** run SQL.
6. Later, IIS log recorded `POST Login.aspx` **200** and then `GET home.aspx` **200**. That sign-in was not performed by this tester.
7. Home page showed **Employee Code : AHO445**, **Kaushik Kumar Majhi**, **Designation : Deputy Manager [ J2 ]**, **Zone & Sub-Zone : East , Corporate East .**. ITSM sidebar listed **Dashboard**.
8. IIS Express on 53713 stopped more than once during the run. After a later restart, the user signed in again. Dashboard pages then loaded as AHO445.
9. Exercised the signed-in dashboard: default Self load; filters; scopes Self, Reportee, Region, Department; attention queue; agent drill-down; ticket detail; Ticket Queue.
10. A later signed-in retest, still as AHO445, restored default filters, reapplied IR and combined filters, reopened Self / Reportee / Region / Department, dumped scorecard grids from the page, opened drill-down ticket **IR26120016**, and returned to the dashboard.
11. No dashboard code was changed during this UTA. No defect blocked page load.

### Default Self load observed, before ticket IR26120016 was opened

From **2026-11-29**, To **2026-12-29**, Scope **Self**, remaining filters **All**:

| Company tile | Observed |
| --- | --- |
| Open | 96 |
| Unassigned | 45 |
| Pending approval | 20 |
| In progress | 17 |
| On hold | 1 |
| Resolved awaiting close | 9 |
| Created in period | 123 |
| Resolved in period | 51 |
| Closed in period | 43 |
| SLA warning | 3 |
| SLA breached | 46 |
| Resolution SLA | 95.2% |

Company aging: **2** / **4** / **3** / **87**. Those four buckets sum to Open **96**.

Self scorecard header and grid for AHO445: Open **2**, Resolved **8**, Closed **6**, Reopens **0**, SLA **75.0**, Res TAT **0.93**, Cls TAT **0.52**, CSAT **No responses**, SLA warn **0**, SLA breach **0**, aging **0 / 0 / 0 / 2**.

Ticket Queue, same actor, later in the run and before IR26120016 was opened: **My Queue (2)**, **All Open (96)**, **Unassigned (15)**. My Queue listed **IR26120016** and **IR26120028**, both **Resolved**. Dashboard Open **96** matched Queue All Open **96**. Dashboard Unassigned **45** did not match Queue Unassigned **15**. Those two counts are recorded as different observed populations; this run did not prove they measure the same set.

Volume chart data read from the default Self page: request type IR **52** + SR **48** + CR **19** + MD **8** = **127**; priority P4 **67** + P2 **23** + P1 **20** + P3 **17** = **127**; parent category **127**; support group **127**; home branch **127**. Status table Closed **43** + New **26** + Pending Approval **14** + Rejected **13** + In Progress **11** + Cancelled **10** + Resolved **9** + On Hold **1** = **127**. Created-in-period tile **123** is a different observed figure from volume **127**.

Approvals: Pending **32**, Approved in period **66**, Rejected in period **32**. Pending by level: ItHead **16**, Manager **16**.

Attention queue: **101** rows, **101** ticket links. Reason tokens summed to Unassigned **45**, Pending approval **20**, SLA warning **3**, Aging 7+ **87**, Reopened **9**. First rows included **MD26120006** through **MD26120001**, each Status **Resolved**, Why **Unassigned**, aging **0-1d** or **1-3d**.

---

## 4. Cases

| ID | Case | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| UTA-01 | Access from sidebar; title ITSM \| Dashboard; signed-in name visible | AHO445 can open Dashboard; name visible | Home showed **Employee Code : AHO445** and **Kaushik Kumar Majhi**. ITSM sidebar listed **Dashboard**. Signed-in dashboard title **ITSM \| Dashboard**. Header showed **Kaushik Kumar Majhi**. Unauthenticated dashboard GET redirected to login. | **PASS** |
| UTA-02 | Default load: dates, Scope Self, company ops, charts, Self scorecard | Page loads with default 30-day window and Self | From **29-11-2026**, To **29-12-2026**, Scope **Self**. Company tiles, charts, scoped ops, attention queue, and Self scorecard rendered. | **PASS** |
| UTA-03 | Filters: From/To, request type, priority, home branch, parent category, support group; Apply | Page reloads; numbers coherent | IR-only Apply: Open **40**, Unassigned **15**, Pending approval **0**, attention tickets all IR. Combined Apply From **2026-12-01**, IR, P3, Corporate East, Network, IT-HOD Group: tiles **0**, empty volume messages, no exception. Restore defaults returned Open **96**. A P3-only Apply earlier in the same calendar run showed Open **19**. Home branch list contained a blank option. | **PASS** |
| UTA-04 | Scopes Self, Reportee, Region, Department | Headers, agent grids, scoped ops | Self header **Agent performance — Self**. Reportee **Reportee tree (includes you)** with AHO539 and AHO445. Region **Region: East**, 16 agents. Department **Department: Information Technology and Application Support**, 8 agents. Company ops stayed **96** when scope changed, before IR26120016 was opened. Scoped ops followed the selected scope. | **PASS** |
| UTA-05 | Department label | Name, not only `1164`, if a description exists | Header showed **Department: Information Technology and Application Support**. `1164` was not shown. No SQL catalog read. | **PASS** |
| UTA-06 | Region label | East, or the actual region name | Header showed **Region: East**. Home page showed **Zone & Sub-Zone : East , Corporate East .**. | **PASS** |
| UTA-07 | Attention queue and ticket links | Queue visible; links follow access | Default Self attention queue showed **101** ticket links. Reasons included Unassigned, Pending approval, SLA warning, SLA breached, Reopened, Aging 7+ days. Opening **MD26120006** reached Ticket Detail, Status **Resolved**, Assignee **Unassigned**. Resolved tickets appeared with Unassigned and a numeric aging bucket. | **FAIL** |
| UTA-08 | Agent drill-down and one ticket detail | Assigned tickets with category/group/branch/SLA/aging; detail opens; return | Clean Self drill-down **Tickets assigned to Kaushik Kumar Majhi (AHO445)** showed 8 rows and columns Ticket, Title, Status, Priority, Parent category, Support group, Home branch, SLA, Aging, Created. Filters stayed **All** after that postback. Two Resolved rows showed aging **7d+**. Ticket Detail opened for **IR26120045** and later **IR26120016**. Return reached Ticket Queue, then the dashboard. | **PASS** |
| UTA-09 | Scorecard columns and totals vs header | Columns present; totals match header where both shown | Columns Open, Resolved, Closed, Reopens, SLA %, Res TAT, Cls TAT, CSAT, SLA warn, SLA breach, Age 0-1 / 1-3 / 3-7 / 7+ were present. Live grid sums matched headers: Self Open **2** / Resolved **8** / Closed **6**; Reportee **2 / 9 / 7**; Region **46 / 45 / 42**, Reopens **9**, SLA breach **27**, Age 7+ **45**; Department **46 / 39 / 35**, Reopens **7**, SLA breach **24**, Age 7+ **45**. Region scoped SLA breached tile **22** vs header **27**. Department scoped SLA breached tile **19** vs header **24**. | **PASS** for scorecard columns and header-versus-grid totals. Scoped SLA mismatch is defect D3. |
| UTA-10 | Management review data | Volume by type, priority, category, group, branch; aging; approvals by level | Default Self showed volume by request type, priority, parent category, support group, home branch, category, status, impact/service branch; aging; Approvals Pending **32**, Approved **66**, Rejected **32**; pending by level ItHead **16** and Manager **16**. | **PASS** |
| UTA-11 | Empty/error states | CSAT “No responses” allowed; no unhandled exception | CSAT **No responses** on Self, Reportee, Region, Department. Combined filter empty state showed **No category volume in this window** and similar empty messages. No unhandled exception banner was observed. | **PASS** |
| UTA-12 | Tenant isolation as shown on related ITSM pages | Company/tenant visible if the page shows it | Ticket Detail showed **TENANT: Anmol Industries Ltd** on MD26120006, IR26120045, and IR26120016. Ticket Queue did not show a company/tenant badge. A second-tenant ticket was not opened. | **PASS** |
| UTA-00a | Localhost host reachable | `http://localhost:53713` serves the app | After start, login GET returned 200; after sign-in, home and dashboard GET returned 200. | **PASS** |
| UTA-00b | Fail-closed without session | Dashboard does not render without session | Unauthenticated dashboard GET redirected to `login.aspx?app=itsm`. | **PASS** |
| UTA-00c | Signed-in home identity | AHO445 visible | Home showed AHO445 and Kaushik Kumar Majhi, including a later retest screenshot. | **PASS** |

No overall acceptance is claimed. UTA-07 failed because Resolved tickets were listed as attention/open items. Cross-tenant refusal is **NOT RUN**.

UTA-12 is **PASS** only for the tenant name shown on Ticket Detail. Cross-tenant refusal remains **NOT RUN**.

---

## 5. Defects

| ID | Observation | Why it is recorded |
| --- | --- | --- |
| D1 | Headings **Scoped operations —** and **Agent performance —**, and empty SLA cells, rendered as mojibake `â€”` in accessibility text and screenshots. | Display defect. Page still loaded. |
| D2 | Attention queue listed **Resolved** tickets, including unassigned MD tickets, with aging such as **0-1d** / **1-3d**. Self drill-down **IR26120028** and **IR26120016** were **Resolved** with aging **7d+**. Ticket Queue My Queue also listed those two tickets as Resolved, matching Self Open **2**. Ticket Detail for MD26120006 showed Status **Resolved**. | Resolved tickets were treated as open attention / aging items. |
| D3 | Region scoped SLA breached tile **22** vs scorecard header/grid **27**. Department scoped SLA breached tile **19** vs header/grid **24**. Open, Resolved, Closed, Reopens, and Aging 7+ matched. | Scoped SLA breached count disagreed with the scorecard. |
| D4 | Home branch dropdown contained a blank option between **All branches** and the named branches. The same blank option was visible on Ticket Queue. | Empty lookup label. |
| D5 | *Quoted earlier reading* from the 12:40 IST draft: Region screenshot header Reopens **9** vs visible grid sum **3**; Age 7+ **45** vs grid sum **50**; SLA breach **27** vs grid sum **28**. Department screenshot header Reopens **7** vs visible grid sum **1**. | Later live dump of the same grids summed to Region Reopens **9**, SLA breach **27**, Age 7+ **45**, and Department Reopens **7**, matching the headers. The earlier screenshot sums are not used as the UTA-09 result. |
| D6 | Company pending-approval tile **20**, status table **Pending Approval 14**, approvals Pending **32**, approval-level ItHead **16** + Manager **16**. | Recorded as different observed populations. Not marked FAIL by itself. |
| D7 | Before open, dashboard drill-down and Ticket Queue listed **IR26120016** as **Resolved**. Opening Ticket Detail showed **Closed**, Closed timestamp **27-Dec-2026 18:21**, and notice **This ticket was closed automatically because 72 hours have passed since it was resolved.** After return, Self Open **2** became **1**, Closed **6** became **7**, company Open **96** became **95**, Resolved awaiting close **9** became **8**, Closed in period **43** became **44**, attention rows **101** became **100**, and IR26120016 left the attention queue. The tester opened the ticket and did not press a Close action. | Opening the ticket changed observed dashboard numbers. Recorded as an observed lifecycle side effect of the required ticket-detail step. |

None of these defects blocked the UTA. Dashboard code was not changed.

---

## 6. Screenshots

Folder: `docs/itsm-dashboard-uta-20261229/screenshots/`

Required views from the later retest:

| File | What it shows |
| --- | --- |
| `UAT-00-home-signed-in-retest.png` | Home page signed in as AHO445 / Kaushik Kumar Majhi |
| `UAT-02-self-default-retest.png` | Default Self company operations |
| `UAT-03-filtered-IR.png` | IR-only filtered view, Open 40 |
| `UAT-03-filtered-combined-retest.png` | Combined empty filtered view |
| `UAT-04-reportee-retest.png` | Reportee scope, company ops unchanged |
| `UAT-04-reportee-scorecard-retest.png` | Reportee tree scorecard |
| `UAT-06-region-retest.png` | Region scope, company ops |
| `UAT-06-region-scorecard-retest.png` | Region: East scorecard |
| `UAT-05-department-retest.png` | Department scope, company ops |
| `UAT-05-department-scorecard-retest.png` | Department name and scorecard |
| `UAT-05-department-scoped-sla.png` | Department scoped SLA breached 19 |
| `UAT-07-attention-queue-retest.png` | Attention queue with Resolved unassigned MD rows |
| `UAT-09-self-scorecard-final.png` | Self scorecard and clean drill-down |
| `UAT-08-agent-drilldown-final.png` | Tickets assigned to Kaushik Kumar Majhi (AHO445) |
| `UAT-08-ticket-detail.png` | Ticket Detail MD26120006 with tenant |
| `UAT-08-ticket-detail-IR26120045.png` | Ticket Detail IR26120045 |
| `UAT-08-ticket-detail-IR26120016.png` | Ticket Detail IR26120016 after auto-close notice |
| `UAT-10-management-review.png` | Approvals by level, Self scoped ops, attention queue |
| `UAT-12-ticket-queue.png` | Ticket Queue My Queue for AHO445 |

Earlier captures retained in the same folder include login redirects, the first home signed-in view, ITSM menu expansion, and the first Self / filter / scope / attention / ticket-detail screenshots. `UTA-03-filtered-ir.png` captured a later default Self load in one earlier file set and is not cited as IR-filter evidence. The later `UAT-03-filtered-IR.png` is the IR-filter evidence.

---

## 7. Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read, so the department description was not confirmed from `MST_Department`.
- Credentials were not entered by this tester. Sign-in was observed after the user authenticated.
- IIS Express on 53713 stopped more than once. Session was lost after restart until the user signed in again.
- Earlier in the same calendar run, filter values changed between some tester actions. A later clean agent-drill-down postback kept default filters. Who changed the earlier controls was not isolated.
- Opening **IR26120016** changed later dashboard numbers. Case results above use the pre-open baseline unless a row says otherwise.
- Negative access as a Self-only user without `ITSM.Queue.View` was **NOT RUN**; that would need another signed-in actor.
- Cross-tenant isolation beyond the displayed company name was **NOT RUN**.
- Department agent drill-down row count versus the AHO523 scorecard was **NOT RUN**.
- CSAT with stored scores was **NOT RUN**; every observed CSAT cell was **No responses**.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance.

---

## 8. NOT RUN

| Item | Reason |
| --- | --- |
| Self-only actor without Queue.View | Would require signing in as another user |
| Cross-tenant ticket refusal | No second-company ticket was opened |
| SQL confirmation of department / region masters | SQL was not authorized for this UTA |
| Department drill-down row count vs AHO523 scorecard | Drill-down opened earlier; count versus scorecard was not recorded |
| CSAT with actual scores | No CSAT score was present on observed rows |
| UAT / LIVE dashboard | Localhost only |

---

## 9. Later signed-in retest

Still signed in as AHO445 / Kaushik Kumar Majhi. Dashboard GET restored From **2026-11-29**, To **2026-12-29**, Scope **Self**, remaining filters **All**, Open **96**.

IR Apply produced Open **40**. Combined Apply produced all-zero empty states. Restore returned Open **96**.

Reportee header **Reportee tree (includes you)**; grid Ayushi AHO539 Open **0** Resolved **1** Closed **1**, Kaushik AHO445 Open **2** Resolved **8** Closed **6**; header Open **2** Resolved **9** Closed **7**.

Region header **Region: East**; 16 agents; live grid sums Open **46**, Resolved **45**, Closed **42**, Reopens **9**, SLA breach **27**, Age 7+ **45**, matching the header. Scoped SLA breached tile **22**.

Department header **Department: Information Technology and Application Support**; 8 agents; live grid sums Open **46**, Resolved **39**, Closed **35**, Reopens **7**, SLA breach **24**, Age 7+ **45**, matching the header. Scoped SLA breached tile **19**. `1164` was not shown.

Clean Self agent click kept Request type **All request types** and Priority **All priorities**. Drill-down listed 8 tickets for AHO445. Opening **IR26120016** produced the auto-close notice in D7. Return to the dashboard showed the reduced counts in D7. Home was opened again and still showed AHO445 / Kaushik Kumar Majhi.

---

## 10. After the tabular-view change

The signed-in cases in §3–§9 stay as the observation of the dashboard **before** tables of chart and tile counts were added. After that code change, a later browser open of `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`. `home.aspx` redirected to `Login.aspx`. No password was typed. No signed-in identity was observed on that later open. That login-required check stays as a *quoted earlier observation*.

A later signed-in open, still as **Kaushik Kumar Majhi**, loaded `ITSM | Dashboard` with the new tables. No password was typed. No ticket detail was opened in this later check.

### Self, default filters

Observed company tiles and `gvOpsTiles` both showed Open **95**, Unassigned **45**, Pending approval **20**, In progress **17**, On hold **1**, Resolved awaiting close **8**, Created in period **123**, Resolved in period **51**, Closed in period **44**, SLA warning **3**, SLA breached **46**, Resolution SLA **95.2%**.

Daily volume table ended with Total Created **123**, Resolved **51**, Closed **44**. Request-type table: IR **52** / **40.9%**, SR **48** / **37.8%**, CR **19** / **15.0%**, MD **8** / **6.3%**, Total **127** / **100.0%**. Priority, parent category, support group, home branch, category, status, impact, and service-branch tables each ended at Total **127** / **100.0%**. Aging table **2 / 4 / 3 / 86**, Total **95**. Approvals summary Pending **32**, average age **619.0**, Approved **66**, Rejected **32**. Pending by level ItHead **16**, Manager **16**.

Self scoped ops table Open **1**, Created **8**. Scoped category / group / branch tables Total **8** / **100.0%**. Scope totals Assigned open **1**, Resolved **8**, Closed **7**. Scorecard row AHO445 Open **1**, Resolved **8**, Closed **7**. Attention tickets **100**. Reason table Aging 7+ **86** / **86.0%**, SLA breached **46**, Unassigned **45**, Pending approval **20**, Reopened **9**, SLA warning **3**.

Screenshot: `docs/itsm-dashboard-uta-20261229/screenshots/UAT-tabular-self-company-ops.png`. That capture still showed Scope **Self** and the company metric table Open **95**.

### Region

Scope **Region**, header **Agent performance — Region: East**, 16 scorecard rows. Company ops table stayed Open **95** and request-type Total **127**. Scoped ops table Open **45**, Created **72**, SLA breached **22**. Scoped aging Total **45**. Scoped category / group / branch tables Total **76** / **100.0%**. Scope totals Assigned open **45**, Resolved **45**, Closed **43**, SLA breached **27**. Live scorecard sums Open **45**, Resolved **45**, Closed **43**, SLA breach **27**. Attention tickets **100**. Region scoped SLA breached **22** vs header/grid **27** remains the earlier D3 observation.

Screenshot: `docs/itsm-dashboard-uta-20261229/screenshots/UAT-tabular-region-scope.png`. Scope dropdown showed **Region**. Company metric table still showed Open **95**.

Region agent click **Kaushik Kumar Majhi** showed Assigned tickets **8** and status table Closed **7** / **87.5%**, Resolved **1** / **12.5%**, Total **8** / **100.0%**. Drill-down listed 8 tickets. Ticket detail was not opened.

| Item | Result |
| --- | --- |
| Signed-in table counts on Self | Observed. Company, chart, aging, approval, scoped, attention-reason, and scorecard tables showed counts. |
| Signed-in table counts on Region | Observed. Scoped tables followed Region; company tables stayed company-wide. |
| Agent drill-down status counts | Observed for AHO445 on Region: 8 tickets. |
| Remaining earlier NOT RUN items in §8 | **NOT RUN** — still require another actor, SQL, UAT, or LIVE |
| Earlier unauthenticated open after the tabular change | Redirected to login. *Quoted earlier observation*. |

This later check records observed table counts only. It is not owner acceptance. The earlier UTA-07 **FAIL** and defects D1–D7 stay as observed, except that this later run did not re-open Resolved attention tickets.

---

## 11. Defect recheck on the tabular page, then rebuild

The §10 table observations stay. A later live dump of the same signed-in page, still showing **Kaushik Kumar Majhi** and scorecard code **AHO445**, recorded the defect items below. No ticket detail was opened. No password was typed.

### D1 encoding

Accessibility text for headings included **Scoped operations â€” assigned work in the current scope** and **Agent performance â€” Self** / **Agent performance â€” Region: East**. Character codes on the scoped heading included 226, 8364, 8221. Drill-down SLA empty cells also showed **â€”**. C# aging cells on Closed drill-down rows showed **—**. The ASPX file bytes for the scoped heading contained UTF-8 `E2` after `operations`.

### D2 Resolved tickets on the attention queue

Attention tickets **100**. First rows included **MD26120006**, **MD26120005**, **MD26120004**, **MD26120002**, and **MD26120001**, each Status **Resolved**, Why **Unassigned**, aging **0-1d** or **1-3d**. **IR26120028** was Status **Resolved**, Why **Aging 7+ days**, aging **7d+**. Seven attention rows in that dump had Status **Resolved**. `Database/Deployments/ITSM_LIVE_StatusPriority_20261215.sql` records Resolved `IsTerminal = 0`. That SQL file was read only. No live catalog SQL was run. This observation was not treated as a dashboard-only coding error against that recorded status flag, and dashboard code was not changed for D2.

### D3 scoped SLA versus scorecard

On Region, scoped ops table SLA breached **22**. Scope-totals table and live scorecard sum SLA breached **27**. Open / Resolved / Closed / Age 7+ matched at **45 / 45 / 43 / 44**. Self scoped SLA breached **0** matched Self scorecard **0**.

### Code change after those observations

Scorecard and scope-total SLA warning/breach were changed to count unstopped Resolution clocks only on non-terminal assigned tickets, matching scoped ops. Dashboard ASPX em dashes were changed to ASCII `-`, and `ResponseEncoding="utf-8"` was added to the page directive. MSBuild of `AnmolDristi.sln` succeeded. `ITSM.DashboardTests` printed `All ITSM dashboard tests passed.`

### After rebuild

A later open of `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`. No password was typed. Post-fix retest of D1 headings, D3 Region SLA counts, and the tables is **NOT RUN**. Department D3 was **NOT RUN** on this tabular-page pass.

| Item | Result |
| --- | --- |
| D1 before the encoding edit | Observed mojibake `â€”` on headings and some empty SLA cells |
| D2 Resolved attention rows | Still observed. Not changed in this pass |
| D3 Region before the SLA edit | Observed scoped **22** vs scorecard **27** |
| Post-fix signed-in retest | **NOT RUN** — login required after rebuild |

---

## 12. Completion pass after the user signed in again as AHO445

The §1–§11 observations stay, including the earlier UTA-07 **FAIL**, defects D1–D7, the §10 Region D3 reading **22** vs **27**, and the §11 statement that the post-fix signed-in retest was **NOT RUN**. This section records a later localhost pass after the user signed in again. No password was typed. No ticket detail was opened. `Web.config` was not read. No SQL was run. No commit was made. Dashboard code was not changed in this pass. The D1 and D3 edits recorded in §11 were already present on the rebuilt page.

Home later in this pass showed **Employee Code : AHO445**, **AHO445 : Kaushik Kumar Majhi**, **Designation : Deputy Manager [ J2 ]**, and **Zone & Sub-Zone : East , Corporate East .**. The dashboard header showed **Kaushik Kumar Majhi**. Title **ITSM | Dashboard**. From **2026-11-29**, To **2026-12-29**.

### 12.1 Tabular views and charts

Self, default filters, company Open **95**:

| Surface | Observed |
| --- | --- |
| Company ops table `gvOpsTiles` | Open **95**, Unassigned **45**, Pending approval **20**, In progress **17**, On hold **1**, Resolved awaiting close **8**, Created **123**, Resolved **51**, Closed **44**, SLA warning **3**, SLA breached **46**, Resolution SLA **95.2%**. Same figures as the tiles. |
| Daily volume table | Total Created **123**, Resolved **51**, Closed **44**. Zero-count days were present, including **2026-11-29** Created **0**. |
| Request type | IR **52** / **40.9%**, SR **48** / **37.8%**, CR **19** / **15.0%**, MD **8** / **6.3%**, Total **127** / **100.0%**. |
| Priority / parent category / support group / home branch / category / status / impact / service branch | Each table ended Total **127** / **100.0%**. Status Closed **44**, New **26**, Pending Approval **14**, Rejected **13**, In Progress **11**, Cancelled **10**, Resolved **8**, On Hold **1**. Priority screenshot rows P4 **67** / **52.8%**, P2 **23** / **18.1%**, P1 **20** / **15.7%**. |
| Aging | **2 / 4 / 3 / 86**, Total **95**. |
| Approvals | Pending **32**, average age **619.2**, Approved **66**, Rejected **32**. Levels ItHead **16**, Manager **16**. |
| Self scoped ops | Open **1**, Created **8**, SLA breached **0**. Scoped aging Total **1**. Scoped category Non-SAP Apps **5** / **62.5%**, Network **3** / **37.5%**, Total **8** / **100.0%**. Scoped group and branch tables Total **8** / **100.0%**. |
| Attention reasons | Aging 7+ **86** / **86.0%**, SLA breached **46** / **46.0%**, Unassigned **45** / **45.0%**, Pending approval **20** / **20.0%**, Reopened **9** / **9.0%**, SLA warning **3** / **3.0%**. Attention tickets **100**. |
| Scope totals / Self scorecard | Assigned open **1**, Resolved **8**, Closed **7**, SLA breached **0**, Age 7+ **1**, CSAT **No responses**. Scorecard row AHO445 matched those figures. |
| Self drill-down | **Tickets assigned to Kaushik Kumar Majhi (AHO445)**. Assigned tickets **8**. Status Closed **7** / **87.5%**, Resolved **1** / **12.5%**, Total **8** / **100.0%**. **IR26120028** Status **Resolved**, aging **7d+**, SLA **-**. Filters stayed **All request types** and **All priorities**. |
| Charts | Chart.js present. Canvases had non-zero size, including `chartVolumeByDay` **392×176**. Screenshots showed line, doughnut, and bar charts still drawn above the new tables. |

Department, wider scope:

| Surface | Observed |
| --- | --- |
| Header | **Agent performance - Department: Information Technology and Application Support**. `1164` was not shown. 8 scorecard rows. |
| Company tables | Open **95**. Request-type Total **127** / **100.0%**. |
| Scoped ops | Open **45**, Created **63**, SLA breached **19**, Resolution SLA **92.3%**. |
| Scoped aging / volume | Aging Total **45**. Category / group / branch Total **65** / **100.0%**. |
| Scope totals and grid sums | Open **45**, Resolved **39**, Closed **36**, Reopens **7**, SLA breached **19**, Age 7+ **44**. Header SLA breached **19**. |
| AHO523 drill-down | **Tickets assigned to Dinabandhu Adhikary (AHO523)**. Assigned tickets **40**. Status Closed **18** / **45.0%**, New **7**, Cancelled **5**, In Progress **5**, Pending Approval **2**, Resolved **2**, On Hold **1**, Total **40** / **100.0%**. Scorecard AHO523 Open **17**, Resolved **21**, Closed **18**. Closed **18** matched the drill-down Closed count. Open **17** matched the drill-down rows that were not Closed or Cancelled. Scorecard Resolved **21** is the period figure and did not equal current-status Resolved **2**. |

Region, second wider-scope check after the D3 edit:

| Surface | Observed |
| --- | --- |
| Header | **Agent performance - Region: East**. 16 scorecard rows. Company Open **95**. Request-type Total **127**. |
| Scoped ops | Open **45**, Created **72**, SLA breached **22**, Resolution SLA **93.3%**. Scoped aging Total **45**. Category / group / branch Total **76** / **100.0%**. |
| Scope totals and grid sums | Open **45**, Resolved **45**, Closed **43**, Reopens **9**, SLA breached **22**, Age 7+ **44**. Header SLA breached **22**. CSAT **No responses**. |

### 12.2 Case results on this completion pass

Earlier §4 results stay as the first signed-in observations. This table is the later completion-pass observation only. Filter Apply cases UTA-03 were not re-run in this pass; the earlier **PASS** in §4 remains the recorded filter result.

| ID | Observed on this pass | Result |
| --- | --- | --- |
| UTA-01 | Dashboard title **ITSM \| Dashboard**. Header **Kaushik Kumar Majhi**. Home **Employee Code : AHO445**. | **PASS** |
| UTA-02 | Default dates, Scope **Self**, company tiles, charts, tables, scoped ops, attention queue, and Self scorecard rendered. | **PASS** |
| UTA-03 | Not re-applied on this pass. Home branch list still contained a blank option. | Earlier §4 **PASS** stays. Blank option is D4. |
| UTA-04 | Self, Region, and Department loaded. Company Open stayed **95**. Scoped ops followed the selected scope. | **PASS** for the scopes opened on this pass. Reportee was not reopened on this pass. |
| UTA-05 | Department header showed **Information Technology and Application Support**. | **PASS** |
| UTA-06 | Region header showed **Region: East**. | **PASS** |
| UTA-07 | Attention tickets **100**. Seven rows had Status **Resolved**, including **MD26120006**–**MD26120001** Why **Unassigned** and **IR26120028** / **SR26120019** Why **Aging 7+ days**. Self drill-down **IR26120028** was **Resolved** with aging **7d+**. Ticket Queue My Queue listed **IR26120028** Status **Resolved**. Ticket detail was not opened. | **FAIL** |
| UTA-08 | Self drill-down listed 8 assigned tickets with category, group, branch, SLA, and aging. AHO523 drill-down listed 40 tickets. Ticket detail was not opened on this pass, so the earlier auto-close side effect was not re-triggered. | **PASS** for drill-down listing. Ticket-detail open on this pass was **NOT RUN**. |
| UTA-09 | Scorecard columns were present. Self, Region, and Department header figures matched live grid sums. Region scoped SLA breached **22** matched header and grid **22**. Department scoped SLA breached **19** matched header and grid **19**. | **PASS** |
| UTA-10 | Volume, aging, approvals, pending-by-level, and the new count tables were present on Self and on Department / Region. | **PASS** |
| UTA-11 | CSAT **No responses** on Self, Region, and Department. No unhandled exception banner was observed. | **PASS** |
| UTA-12 | Ticket detail was not reopened. The earlier tenant name on Ticket Detail stays as the §4 observation. | Earlier **PASS** stays. Cross-tenant refusal **NOT RUN**. |
| UTA-00c | Home showed AHO445 / Kaushik Kumar Majhi. | **PASS** |

Ticket Queue, same actor: **My Queue (1)**, **Unassigned (15)**, **All Open (95)**. Dashboard Open **95** matched Queue All Open **95**. Dashboard Unassigned **45** still did not match Queue Unassigned **15**.

No overall acceptance is claimed.

### 12.3 Defect recheck

| ID | This pass | Earlier observation kept |
| --- | --- | --- |
| D1 | Headings rendered **Scoped operations - assigned work in the current scope** and **Agent performance - Self** / **Department: …** / **Region: East**. Body text did not contain `â€”`. Drill-down empty SLA cells showed ASCII **-**. Closed drill-down aging cells still showed C# **—**. | §5 and §11 mojibake `â€”` readings stay. Heading mojibake was not observed after the ASCII / `ResponseEncoding` rebuild. |
| D2 | Still observed. Seven Resolved attention rows. Dashboard code was not changed for D2. `Database/Deployments/ITSM_LIVE_StatusPriority_20261215.sql` still records Resolved `IsTerminal = 0`; that file was not re-run against a live catalog. Dashboard open counts still follow `!IsTerminal`, the same flag used by Ticket Queue All Open. Changing that lifecycle meaning was not done without owner sign-off. | §4 UTA-07 **FAIL** and §5 D2 stay. |
| D3 | Region scoped / header / grid SLA breached **22 / 22 / 22**. Department **19 / 19 / 19**. Self scoped and scorecard SLA breached **0 / 0**. | §5 D3 **22** vs **27** and **19** vs **24**, and §10 Region **22** vs **27**, stay as earlier observations. |
| D4 | Dashboard Home branch and Ticket Queue Branch lists still had a blank option after **All branches** / **All Branches**, value **19**. | §5 D4 stays. Not changed in this pass. |
| D6 | Company pending-approval tile **20**, status table Pending Approval **14**, approvals Pending **32**, levels ItHead **16** + Manager **16**. | §5 D6 stays. Still recorded as different observed populations. |
| D7 | Company Open **95**, Closed in period **44**, attention **100**. Ticket detail was not opened, so a new auto-close was not induced. | §5 D7 stays as the earlier observed side effect of opening **IR26120016**. |

### 12.4 Remaining FAIL and NOT RUN

| Item | Result |
| --- | --- |
| UTA-07 / D2 Resolved tickets on the attention queue | **FAIL** |
| D4 blank branch option | Still present. Not marked as a dashboard UTA case FAIL by itself. |
| D6 pending-approval populations | Still different observed figures. Not marked FAIL by itself. |
| Self-only actor without Queue.View | **NOT RUN** — another signed-in actor was not used |
| Cross-tenant ticket refusal | **NOT RUN** |
| SQL confirmation of department / region masters | **NOT RUN** — SQL was not authorized |
| CSAT with actual scores | **NOT RUN** — every observed CSAT cell was **No responses** |
| UAT / LIVE dashboard | **NOT RUN** — localhost only |
| UTA-03 filter re-Apply on this pass | **NOT RUN** on this pass; earlier §4 result stays |
| Reportee scope on this pass | **NOT RUN** on this pass; earlier §4 / §9 result stays |
| Ticket-detail open on this pass | **NOT RUN** — avoided to prevent another auto-close side effect |

Department drill-down row count versus the AHO523 scorecard, previously **NOT RUN** in §8, was executed on this pass and is recorded in §12.1.

### 12.5 Screenshots from this completion pass

Folder: `docs/itsm-dashboard-uta-20261229/screenshots/`

| File | What it shows |
| --- | --- |
| `UAT-complete-home-aho445.png` | Home page **Employee Code : AHO445** / **Kaushik Kumar Majhi** |
| `UAT-complete-self-top.png` | Self default load, company tiles and metric table Open **95** |
| `UAT-complete-self-charts-tables.png` | Self scoped category / group / branch tables and attention reason counts |
| `UAT-complete-charts.png` | Charts still rendered above daily / request-type / priority tables |
| `UAT-complete-self-drilldown.png` | AHO445 drill-down status Closed **7**, Resolved **1**, Total **8** |
| `UAT-complete-attention-d2.png` | Attention queue Resolved unassigned MD rows |
| `UAT-complete-region-sla-match.png` | Region scoped SLA breached **22** |
| `UAT-complete-department-sla-match.png` | Department scoped SLA breached **19** |
| `UAT-complete-aho523-drilldown.png` | AHO523 drill-down status Total **40**, Closed **18** |
| `UAT-complete-ticket-queue.png` | Ticket Queue My Queue **IR26120028** Status **Resolved** |

### 12.6 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester. Sign-in was already present as AHO445.
- This pass did not reopen ticket detail, so tenant name and the auto-close notice were not re-observed.
- Filter Apply and Reportee were not re-run on this pass.
- AHO523 period Resolved **21** was not expected to equal current-status Resolved **2**; that difference was recorded, not treated as a count mismatch against Closed **18**.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance.

---

## 13. Remaining AHO445-executable cases

The §1–§12 observations stay, including the §12 statements that UTA-03 filter re-Apply, Reportee, and ticket-detail open were **NOT RUN** on that pass. This section records a later localhost pass, still signed in as **Kaushik Kumar Majhi**. No password was typed. `Web.config` was not read. No SQL was run. No commit was made. Dashboard open/unassigned definitions and Resolved `IsTerminal` were not changed.

Start of this pass: Scope **Self**, From **2026-11-29**, To **2026-12-29**, remaining filters **All**. Company Open **95**. Attention tickets **100**. Header **Kaushik Kumar Majhi**. Title **ITSM | Dashboard**.

### 13.1 UTA-03 filter re-Apply

Each filter below was applied on its own from the default window unless the row says otherwise. After the combined empty view, defaults were restored and Open returned to **95**.

| Apply | Observed |
| --- | --- |
| Request type **IR - Incident Request** | Open **39**, Unassigned **15**, Pending approval **0**, Created **49**. Request-type table IR **52** / **100.0%**, Total **52**. Attention tickets **42**, all ticket numbers started with **IR**. **IR26120028** remained in that IR attention list. Screenshot: `UAT-remain-ir-filter.png`. |
| Priority **P3 - Medium** | Open **19**, Unassigned **9**, Pending approval **0**, Created **15**. Daily Total Created **15** / Resolved **8** / Closed **4**. Priority table P3 **17** / **100.0%**. Attention tickets **19**, all **P3 - Medium**. Screenshot: `UAT-remain-p3-filter.png`. Created **15**, volume Total **17**, and Open **19** are different observed figures. |
| Parent category **Network** | Open **31**, Unassigned **11**, Pending approval **3**, Created **32**. Category table Network **34** / **100.0%**. Attention tickets **32**, all **Network**. Screenshot: `UAT-remain-network-filter.png`. |
| Support group **IT-HOD Group** | Open **21**, Unassigned **15**, Pending approval **6**, Created **44**. Support-group table IT-HOD Group **44** / **100.0%**. Attention tickets **20**, all **IT-HOD Group**. Screenshot: `UAT-remain-ithod-filter.png`. |
| Home branch **Corporate East** | Open **66**, Unassigned **22**, Pending approval **16**, Created **85**. Home-branch table Corporate East **89** / **100.0%**. Attention tickets **71**, all **Corporate East**. The blank branch option, value **19**, was still present. Screenshot: `UAT-remain-corporate-east-filter.png`. |
| Combined From **2026-12-01**, IR, P3, Corporate East, Network, IT-HOD Group | All company tiles **0**. Attention tickets **0**. Request-type table Total **0**, share **-**. Message **No tickets currently need review in this window.** No unhandled exception text was observed. Screenshot: `UAT-remain-combined-filter.png`. |
| Restore defaults | From **2026-11-29**, To **2026-12-29**, Scope **Self**, remaining filters **All**. Open **95**. Attention tickets **100**. |

UTA-03 on this pass: **PASS**. The blank branch option remains D4. Named branch **Corporate East** exists and filtered.

### 13.2 UTA-04 Reportee

Scope **Reportee**. Header **Agent performance - Reportee tree (includes you)**. Company Open stayed **95**. Request-type Total **127** / **100.0%**. Charts still had non-zero canvas size.

Scorecard rows: Ayushi Jaiswal AHO539 Open **0**, Resolved **1**, Closed **1**; Kaushik Kumar Majhi AHO445 Open **1**, Resolved **8**, Closed **7**. Live grid sums Open **1**, Resolved **9**, Closed **8**, SLA breach **0**, Age 7+ **1**. Header Assigned open **1**, Resolved **9**, Closed **8**, Resolution SLA **77.8%**, CSAT **No responses**, SLA breached **0**.

Scoped ops table Open **1**, Created **9**, Resolved **9**, Closed **8**, SLA breached **0**. Scoped aging Total **1**. Scoped category Non-SAP Apps **5** / **55.6%**, Network **3** / **33.3%**, Punch **1** / **11.1%**, Total **9** / **100.0%**. Scoped group and branch tables Total **9** / **100.0%**. Scope totals matched the header.

UTA-04 Reportee on this pass: **PASS**. A later screenshot of this Reportee view could not be captured because the Grok Build window was hidden. The dump above is the observation.

### 13.3 UTA-08 / UTA-12 ticket detail

Attention ticket **CR26120016** was opened. A Resolved ticket was not opened, so this pass did not invite the 72-hour auto-close that `TicketDetail.aspx.cs` applies when a Resolved ticket is past its window. No action, cancel, restart, or re-route control was used.

Observed on Ticket Detail: ticket **CR26120016**, Status **Pending Approval**, Assignee **Unassigned**, Requester **Kaushik Kumar Majhi**, **TENANT: Anmol Industries Ltd**. No auto-close notice was observed.

Return reached `ITSM | Dashboard`, Scope **Self**, Open **95**, Closed in period **44**, Resolved awaiting close **8**, attention tickets **100**. **CR26120016** remained Status **Pending Approval**, Assignee **Unassigned**.

UTA-08 ticket-detail open and return on this pass: **PASS**. UTA-12 tenant name on this ticket: **PASS**. Cross-tenant refusal remains **NOT RUN**. A Ticket Detail screenshot could not be captured after the window hid.

### 13.4 UTA-07 / D2 recheck

After restore, on Reportee, and again after return from Ticket Detail, attention tickets **100**. Seven rows still had Status **Resolved**:

- **MD26120006**, **MD26120005**, Why **Unassigned**, aging **0-1d**
- **MD26120004**, **MD26120002**, **MD26120001**, Why **Unassigned**, aging **1-3d**
- **IR26120028**, **SR26120019**, Why **Aging 7+ days**, aging **7d+**

UTA-07 remains **FAIL**. D2 remains observed.

Code read only, not changed: `TicketDashboardService` counts open tickets with `!t.IsTerminal` and unassigned open tickets with `!DashboardMetricRules.HasAgentCredit`. `TicketListService` All Open uses `!t.Status.IsTerminal`. Whether Resolved should be terminal remains an owner decision.

### 13.5 Remaining FAIL and NOT RUN after this pass

| Item | Result |
| --- | --- |
| UTA-07 / D2 Resolved tickets on the attention queue | **FAIL** |
| D4 blank branch option | Still present. Named branch filter still worked. |
| D6 pending-approval populations | Not re-measured on this pass. Earlier §12 figures stay. |
| Self-only actor without Queue.View | **NOT RUN** |
| Cross-tenant ticket refusal | **NOT RUN** |
| SQL confirmation of department / region masters | **NOT RUN** |
| CSAT with actual scores | **NOT RUN** |
| UAT / LIVE dashboard | **NOT RUN** |
| Screenshots of Reportee, Ticket Detail, and the return dashboard | **NOT RUN** — Grok Build window was hidden after the filter screenshots |

### 13.6 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester.
- Ticket Detail was opened for a Pending Approval ticket, not a Resolved ticket.
- Later screenshots after the filter set could not be painted.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance.

---

## 14. After the open-defect and presentation change

The §1–§13 observations stay, including UTA-07 **FAIL**, defects D1–D7, dashboard Open **95** matching Queue All Open **95**, dashboard Unassigned **45** versus Queue Unassigned **15**, the blank branch option value **19**, pending-approval figures **20** / **14** / **32**, and residual closed aging cells showing C# `—`. This section records the later code change and the post-rebuild browser check. No password was typed. `Web.config` was not read. No SQL was run. No commit was made. `MST_TicketStatus.IsTerminal` was not changed. Ticket Queue filters were not changed.

### 14.1 Code change

Dashboard Open, Unassigned, aging, scorecard Assigned open, and the attention queue now use dashboard open work: not terminal, and not Resolved / Closed / Cancelled / Rejected. Blank branch lookup labels are omitted. Unavailable and non-open aging placeholders are ASCII `-`. Pending-approval and Unassigned labels distinguish the observed populations. The page presentation was restyled. Design record: `docs/itsm-dashboard-design-20261229.md` §7.9.

MSBuild of `AnmolDristi.sln` succeeded. `ITSM.DashboardTests` printed `All ITSM dashboard tests passed.`, including K5 Resolved is not dashboard open work and K12 a Resolved unassigned ticket is not an attention-queue item.

### 14.2 Post-rebuild browser check

A later open of `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`. `home.aspx` redirected to `Login.aspx`. No signed-in identity was observed. No password was typed.

| Item | Result |
| --- | --- |
| Signed-in Self load after the change | **NOT RUN** — login required |
| Wider scope after the change | **NOT RUN** — login required |
| Attention queue Resolved tickets gone | **NOT RUN** — login required. Earlier §4 / §12 / §13 FAIL stays. |
| Home branch dropdown without a blank option | **NOT RUN** — login required. Earlier D4 stays. |
| Pending-approval labels | **NOT RUN** — login required. Earlier D6 stays. |
| Unassigned figure versus Ticket Queue | **NOT RUN** — login required. Earlier mismatch stays. |
| Tables with no vertical lines | **NOT RUN** — login required |
| Earlier UTA-07 / D2 | Still the last signed-in observation. This pass did not re-observe the signed-in page. |

This later check is not owner acceptance. The earlier FAIL observations stay as written.

---

## 15. Signed-in retest after the user signed in as AHO445

The §1–§14 observations stay, including UTA-07 **FAIL**, defects D1–D7, dashboard Open **95** matching Queue All Open **95**, dashboard Unassigned **45** versus Queue Unassigned **15**, the blank dashboard branch option, pending-approval figures **20** / **14** / **32**, residual closed aging cells showing C# `—`, and the §14.2 statement that the post-rebuild signed-in retest was **NOT RUN**. This section records a later localhost pass after the user signed in as **AHO445**. No password was typed. `Web.config` was not read. No SQL was run. No commit was made. Dashboard code was not changed in this pass. `MST_TicketStatus.IsTerminal` was not changed. No ticket detail was opened.

Home showed **Employee Code : AHO445**, **Kaushik Kumar Majhi**, **Designation : Deputy Manager [ J2 ]**, **Zone & Sub-Zone : East , Corporate East .**. Dashboard title **ITSM | Dashboard**. Header **Kaushik Kumar Majhi**. Default dates From **2026-11-29**, To **2026-12-29**.

### 15.1 Self, default filters

| Company tile | Observed |
| --- | --- |
| Open (active work) | 87 |
| Unassigned (company, no assignee) | 40 |
| Tickets in Pending Approval | 20 |
| In progress | 17 |
| On hold | 1 |
| Resolved awaiting close | 8 |
| Created in period | 123 |
| Resolved in period | 51 |
| Closed in period | 44 |
| SLA warning | 3 |
| SLA breached | 46 |
| Resolution SLA | 95.2% |

Company aging **0** / **0** / **3** / **84**, Total **87**, matched Open. Status table **Pending Approval 14**, period Total **127**. Request type IR **52** / **40.9**, SR **48** / **37.8**, CR **19** / **15.0**, MD **8** / **6.3**, Total **127** / **100.0**. Approvals: Pending approval rows **32**, average pending age **619.7** hours, Approved in period **66**, Rejected in period **32**. Pending by level ItHead **16** / **636.6**, Manager **16** / **602.8**.

Self scoped Open **0**, Resolved awaiting close **1**, Created **8**, Resolved **8**, Closed **7**, Resolution SLA **75.0%**. Self scoped aging Total **0**. Header **Agent performance - Self**: Assigned open **0**, Resolved **8**, Closed **7**, Reopens **0**, Resolution SLA **75.0%**, CSAT **No responses**, SLA breached **0**, Aging 7+ **0**.

Attention tickets **87**. First rows **CR26120016**, **CR26120015**, **SR26120043**. Named tickets **MD26120006**, **MD26120005**, **MD26120004**, **MD26120002**, **MD26120001**, **IR26120028**, and **SR26120019** were not in the attention ticket list. Attention statuses were New **49**, In Progress **17**, Pending Approval **20**, On Hold **1**.

Self drill-down listed 8 assigned tickets: Closed **7**, Resolved **1**. **IR26120028** remained Status **Resolved**, SLA **-**, aging **-**. Closed rows also showed SLA and aging **-**. Ticket detail was not opened.

### 15.2 Ticket Queue comparison

Ticket Queue, still signed in as Kaushik Kumar Majhi:

| Queue view | Observed |
| --- | --- |
| My Queue | **1**. **IR26120028**, Status **Resolved**. |
| All Open | **95**. Stage chips All **95**, Pending Approval **20**, New **49**, In Progress **17**, On Hold **1**, Resolved **8**. |
| Unassigned | **15**. Stage chips All **15**, Pending Approval **4**, New **6**, Resolved **5**. First rows included **CR26120016**, **CR26120015**, **MD26120006**, **MD26120005**. |

All Open · Resolved listed eight tickets: **SR26120044**, **MD26120006**, **MD26120005**, **MD26120004**, **MD26120002**, **MD26120001**, **IR26120028**, **SR26120019**. Dashboard Open **87** is lower than Queue All Open **95**. **95** minus the **8** Queue All Open Resolved tickets equals dashboard Open **87**. Dashboard Unassigned **40** and Queue Unassigned **15** remain different populations, as the dashboard note states. Queue branch list still contained a blank option after **All Branches**. The dashboard branch list did not.

### 15.3 Department, wider scope

Scope **Department** was applied. Header **Agent performance - Department: Information Technology and Application Support**. Company Open stayed **87**. Unassigned stayed **40**. Attention tickets stayed **87**. Named Resolved tickets stayed absent.

Department scoped Open **42**, Tickets in Pending Approval **12**, In progress **10**, On hold **1**, Resolved awaiting close **3**, Created **63**, Resolved **39**, Closed **36**, SLA warning **0**, SLA breached **19**, Resolution SLA **92.3%**. Scoped aging Total **42**. Header Assigned open **42**, Resolved **39**, Closed **36**, Reopens **7**, Resolution SLA **92.3%**, CSAT **No responses**, SLA breached **19**, Aging 7+ **42**. Scorecard rows: AHO539 Open **0**, AHO523 **15**, AHO445 **0**, AHO004 **1**, B0704 **5**, AHO540 **0**, AHO085 **20**, S522 **1**. AHO004 SLA % and TAT cells showed ASCII **-**.

After Ticket Queue, the dashboard was opened again. Scope returned to **Self**. Company Open **87**, attention **87**, Self assigned open **0**.

### 15.4 Presentation checks

Home branch listed **31** named options. First option **All branches**. No blank option. Value **19** was absent. Native dropdown painting was not captured; the option list was observed from the control and from a list expanded in the page for the screenshot.

Pending-approval labels distinguished **Tickets in Pending Approval** **20**, status-table **Pending Approval 14**, and **Pending approval rows** **32**. Unassigned label read **Unassigned (company, no assignee)**.

Computed table styles: left and right cell borders **0px none**; bottom border about **1.25px solid**; `.dash-count` right-aligned. Count and **Share %** headers were present. Some narrow chart-card tables clipped the Share column until the card was scrolled horizontally. Parent-category, support-group, home-branch, and attention-reason tables showed Share % values such as **26.8**, **52.0**, **70.1**, and **96.6**.

Filter card, section cards, tiles, and charts rendered. Canvas ids included `chartVolumeByDay`, `chartVolumeByType`, `chartVolumeByPriority`, `chartVolumeByCategory`, `chartVolumeByGroup`, and `chartVolumeByBranch`. Headings used ASCII hyphens, for example **Scoped operations - assigned work in the current scope** and **Agent performance - Department: Information Technology and Application Support**. Body text did not contain `â€`. Empty SLA and aging cells used ASCII **-**. The stored ticket title **UAT Phase 2 — Eligible Claim Fixture** still contains an em dash; that is ticket title text, not a heading replacement.

### 15.5 Retest results on this pass

Earlier §4 / §12 / §13 FAIL observations stay. This table is the later signed-in retest only.

| Item | Observed | Result |
| --- | --- | --- |
| Identity | Home **AHO445** / **Kaushik Kumar Majhi**. Dashboard header **Kaushik Kumar Majhi**. | **PASS** |
| 1. Attention queue | Attention **87**. Named Resolved tickets **MD26120006** / **05** / **04** / **02** / **01**, **IR26120028**, **SR26120019** were absent. | **PASS** |
| 2. Open / Unassigned / aging | Dashboard Open **87**, Unassigned **40**, aging Total **87**. Queue All Open **95**, Unassigned **15**. Dashboard Open is lower than Queue All Open. | **PASS** |
| 3. Home branch dropdown | **All branches** present. No blank option. | **PASS** |
| 4. Pending-approval labels | Tile **Tickets in Pending Approval 20**, status **Pending Approval 14**, approvals **Pending approval rows 32**. | **PASS** |
| 5. Unassigned label | **Unassigned (company, no assignee)**. | **PASS** |
| 6. Tables | No vertical grid lines. Horizontal separators. Numeric counts right-aligned. Counts and Share % present. | **PASS** |
| 7. Modern layout | Filter card, section cards, tiles, and charts rendered. | **PASS** |
| 8. Self and wider scope | Self assigned open **0**. Department header named, scoped Open **42**, company Open **87**. | **PASS** |
| 9. Encoding | Headings and empty SLA / aging cells used ASCII hyphen. No `â€` mojibake on those surfaces. | **PASS** |

No remaining signed-in dashboard defect from this nine-item list required a code change, rebuild, or second retest on this pass.

### 15.6 Earlier FAIL, remaining NOT RUN

| Item | Result |
| --- | --- |
| Earlier §4 / §12 / §13 UTA-07 / D2 | Earlier **FAIL** stays. This pass did not re-list those Resolved tickets on the attention queue. |
| Earlier D4 dashboard blank branch | Earlier observation stays. This pass did not see a blank dashboard branch option. |
| Earlier D6 pending-approval populations | Figures **20** / **14** / **32** remain different. Labels now name the three populations. |
| Ticket Queue blank branch option | Still present. Not a dashboard Home-branch retest FAIL. |
| Ticket-detail open on this pass | **NOT RUN** |
| Region / Reportee on this pass | **NOT RUN** |
| Self-only actor without Queue.View | **NOT RUN** |
| Cross-tenant ticket refusal | **NOT RUN** |
| SQL confirmation of masters | **NOT RUN** |
| UAT / LIVE dashboard | **NOT RUN** |
| Native painted Home-branch popup | **NOT RUN** — option list observed from the control and from an expanded list |

### 15.7 Screenshots from this retest

Folder: `docs/itsm-dashboard-uta-20261229/screenshots/`

| File | What it shows |
| --- | --- |
| `UAT-postfix-home-aho445.png` | Home **Employee Code : AHO445** / **Kaushik Kumar Majhi** |
| `UAT-postfix-self-top.png` | Self company tiles Open **87**, Unassigned **40** |
| `UAT-postfix-self-charts.png` | Self charts and volume tables with Share % |
| `UAT-postfix-attention.png` | Self attention first rows, Status Pending Approval / New |
| `UAT-postfix-self-drilldown.png` | AHO445 drill-down Closed **7**, Resolved **1**, SLA / aging **-** |
| `UAT-postfix-department-top.png` | Department scope, company Open **87** |
| `UAT-postfix-department-charts.png` | Department charts and tables, no vertical grid lines |
| `UAT-postfix-approvals-section.png` | Pending approval rows **32** and Department scoped Open **42** |
| `UAT-postfix-department-attention.png` | Attention tickets **87**, Share %, first rows Pending Approval / New |
| `UAT-postfix-department-scorecard.png` | Department name, Assigned open **42**, AHO004 SLA **-** |
| `UAT-postfix-branch-options.png` | Expanded Home branch list starting **All branches**, no blank row |
| `UAT-postfix-queue-all-open.png` | Ticket Queue All Open **95**, Resolved **8** |
| `UAT-postfix-queue-unassigned.png` | Ticket Queue Unassigned **15**, including Resolved MD rows |
| `UAT-postfix-queue-all-open-resolved.png` | All Open · Resolved **8**, including **MD26120006** |
| `UAT-postfix-ticket-queue.png` | My Queue **IR26120028** Status **Resolved** |
| `UAT-postfix-return-self.png` | Dashboard after Ticket Queue, Self, Open **87** |

### 15.8 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester.
- Ticket detail was not opened.
- Region and Reportee were not reopened on this pass.
- Native Home-branch popup painting was not captured.
- Some narrow table cards require horizontal scroll before the Share column is fully in view.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance. Earlier FAIL observations stay as written.

---

## 16. Request-type and priority table layout

The §1–§15 observations stay, including the §15.8 limitation that some narrow table cards required horizontal scroll before Share % was fully in view, and the earlier UTA-07 **FAIL**. This section records a later layout change. No password was typed. `Web.config` was not read. No SQL was run. No commit was made. Dashboard open-work rules were not changed.

### 16.1 Defect observed on the §15 screenshot

*Quoted earlier reading* from `UAT-postfix-self-charts.png` and the §15 dump: Volume by request type and Volume by priority sat in `col-md-3` cards beside the daily chart. Those cards clipped **Tickets** / **Share %**. IR Tickets **52** was visible and Share appeared as a truncated fragment. P4 Share appeared as **52** with the remainder cut off. The live dump still held IR **52** / **40.9** and P4 **67** / **52.8**. That clipping is a layout defect. §15 item 6 **PASS** stays as the earlier dump-and-style observation; this later reading records the clipped screenshot.

### 16.2 Layout change

`ItsmDashboard.aspx` now places **Created vs resolved vs closed** on its own full-width row. **Volume by request type** and **Volume by priority** share the next row as two `col-md-6` cards. Those two tables use `dash-chart-table-fit` so the short lists are not clipped by the chart-table max-height. Count columns keep `.dash-count` right alignment, nowrap, and a minimum width. Vertical grid lines stay off. Horizontal separators stay.

MSBuild of `AnmolDristi.sln` succeeded. `ITSM.DashboardTests` printed `All ITSM dashboard tests passed.`

### 16.3 Signed-in browser check after rebuild

A later open of `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`. `home.aspx` redirected to `Login.aspx`. No signed-in identity was observed. No password was typed.

| Item | Result |
| --- | --- |
| Signed-in request-type table shows Tickets and Share % fully | **NOT RUN** — login required |
| Signed-in priority table shows Tickets and Share % fully | **NOT RUN** — login required |
| Post-fix screenshot of those tables | **NOT RUN** — login required |
| Pre-fix clipped screenshot `UAT-postfix-self-charts.png` | Earlier §15 observation stays |

No post-fix table values were observed on this pass. The earlier dump IR **52** / **40.9**, SR **48** / **37.8**, CR **19** / **15.0**, MD **8** / **6.3**, P4 **67** / **52.8**, P2 **23** / **18.1**, P1 **20** / **15.7**, P3 **17** / **13.4**, Total **127** / **100.0** stays as the §15 reading.

### 16.4 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester.
- The rebuilt page was not viewed while signed in, so Share % visibility after the layout change was not observed.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance. Earlier FAIL observations stay as written.

---

## 17. Signed-in layout check after the user signed in as AHO445

The §1–§16 observations stay, including the §15 clipped screenshot, the §16 statement that the signed-in post-rebuild layout check was **NOT RUN**, and the earlier UTA-07 **FAIL**. This section records a later localhost pass after the user signed in again. No password was typed. `Web.config` was not read. No SQL was run. No commit was made. Dashboard code was not changed in this pass.

Home showed **Employee Code : AHO445** and **AHO445 : Kaushik Kumar Majhi**. Dashboard title **ITSM | Dashboard**. Header **Kaushik Kumar Majhi**. Scope **Self**. From **2026-11-29**, To **2026-12-29**.

### 17.1 Layout and tables

**Created vs resolved vs closed** was in `col-md-12`. The daily chart card width was **1659** against page width **1758**. **Volume by request type** and **Volume by priority** were each `col-md-6`, on the row below the daily chart.

Request-type table, fully visible, no clipped cell:

| Request type | Tickets | Share % |
| --- | --- | --- |
| IR - Incident Request | 52 | 40.9 |
| SR - Service Request | 48 | 37.8 |
| CR - Change Request | 19 | 15.0 |
| MD - Master Data Request | 8 | 6.3 |
| Total | 127 | 100.0 |

Priority table, fully visible, no clipped cell:

| Priority | Tickets | Share % |
| --- | --- | --- |
| P4 - Low | 67 | 52.8 |
| P2 - High | 23 | 18.1 |
| P1 - Critical | 20 | 15.7 |
| P3 - Medium | 17 | 13.4 |
| Total | 127 | 100.0 |

Computed cell styles on those two tables: left and right borders **0px none**; bottom border about **1.25px solid**; Tickets and Share % right-aligned. Wrap overflow-x was **visible**. Table width equalled wrap client width. No count cell had `scrollWidth` greater than `clientWidth`.

### 17.2 Open and attention

Company Open **87**. Unassigned **40**. Attention tickets **87**. Named tickets **MD26120006**, **MD26120005**, **MD26120004**, **MD26120002**, **MD26120001**, **IR26120028**, and **SR26120019** were not in the attention ticket links. Those counts matched the §15 reading.

### 17.3 Results on this pass

| Item | Observed | Result |
| --- | --- | --- |
| Identity | Home **AHO445** / **Kaushik Kumar Majhi**. Dashboard header **Kaushik Kumar Majhi**. | **PASS** |
| 1. Daily chart full width | `col-md-12`; daily card **1659** of page **1758**. | **PASS** |
| 2. Request type and priority Tickets / Share % fully visible | Rows and totals above. No clipped digits. | **PASS** |
| 3. No vertical grid lines | Left/right borders **0px none**; horizontal separators present. | **PASS** |
| 4. Open **87** / attention excludes named Resolved tickets | Open **87**, attention **87**, named Resolved tickets absent. | **PASS** |

No remaining Share % clip required a further code change, rebuild, or second retest on this pass.

### 17.4 Screenshots

Folder: `docs/itsm-dashboard-uta-20261229/screenshots/`

| File | What it shows |
| --- | --- |
| `UAT-layout-home-aho445.png` | Home **Employee Code : AHO445** / **Kaushik Kumar Majhi** |
| `UAT-layout-daily-fullwidth.png` | Daily chart full width, with request type and priority tables below showing Tickets and Share % |
| `UAT-layout-type-priority-tables.png` | Request type and priority tables with Tickets and Share % fully visible |

### 17.5 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester.
- Ticket detail was not opened.
- Department / Region / Reportee were not reopened on this pass.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance. Earlier FAIL observations stay as written.

## 18. First-screen pass after rebuild

The §1–§17 observations stay. A later chat request asked to continue the UX pass because signed-in screenshots of the restyle still felt clumsy. Dashboard presentation was changed as recorded in `docs/itsm-dashboard-design-20261229.md` §7.11. Metric definitions, fail-closed access, Ticket Queue, and `IsTerminal` were not changed. MSBuild of `AnmolDristi.sln` succeeded. `ITSM.DashboardTests` printed `All ITSM dashboard tests passed.`

Before the rebuild, the open tab was `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx#dash-trend` with header **Kaushik Kumar Majhi** and Scope **Department**. After rebuild, `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`, and `home.aspx` redirected to `Login.aspx`. No password was typed. `Web.config` was not read. No SQL was run. No commit was made.

Signed-in first screen, attention, scorecard, Department Apply, and Open **87** coherence on the §7.11 layout are **NOT RUN**.

### 18.1 Screenshots

Folder: `docs/itsm-dashboard-uta-20261229/screenshots/`

| File | What it shows |
| --- | --- |
| `UAT-ux-pass2-home-login.png` | `home.aspx` redirected to **Anmol Portal** login |
| `UAT-ux-pass2-itsm-login.png` | Dashboard redirected to **ITSM Portal** login |

### 18.2 Limitations

- Localhost only. No UAT or LIVE check. No SQL catalog read.
- Credentials were not entered by this tester.
- The §7.11 first screen, attention list, and scorecard were not observed signed in.
- This record does not certify UAT or LIVE behaviour and is not owner acceptance. Earlier FAIL observations stay as written.
