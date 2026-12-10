# IT-HOD Roster Verification (Read-Only)

CompanyId **1094** · AnmolDristiDev · inspection only · no mutations.  
Baseline pack: `evidence-phase-e-od04-od05-prep-20261204-173025/`  
Corrected owner decision supersedes prior AHO445-as-HOD interpretation.

## 1. Corrected owner intent

| Role | EmployeeCode |
| --- | --- |
| IT HOD | **AHO540** |
| Direct reports | AHO445, B0704, AHO004, AHO523 |
| Business owner | AHO540 |
| Intended membership | **AHO540, AHO445, B0704, AHO004, AHO523** |
| Excluded | **AHO539** (not part of this decision) |

Business rule unchanged: Company Default Group = IT-HOD Group.

## 2. Employee-master verification (`dbo.MST_UserMaster`, Co 1094)

| EmployeeCode | Name | Status | CompanyID | ReportingManagerCode | Role check |
| --- | --- | --- | --- | --- | --- |
| AHO540 | Subrat Kumar Patra | Active | 1094 | D006 | Designated IT HOD — **PASS** |
| AHO445 | Kaushik Kumar Majhi | Active | 1094 | **AHO540** | Direct report of AHO540 — **PASS** |
| B0704 | Sachin Srivastava | Active | 1094 | **AHO540** | Direct report of AHO540 — **PASS** |
| AHO004 | Navin Chadda | Active | 1094 | **AHO540** | Direct report of AHO540 — **PASS** |
| AHO523 | Dinabandhu Adhikary | Active | 1094 | **AHO540** | Direct report of AHO540 — **PASS** |

AHO539 observed only to confirm exclusion: Active / Co 1094 / `ReportingManagerCode=AHO445` — **not in membership**.

## 3. Hierarchy checks

| Check | Result |
| --- | --- |
| All five intended members Active / Co 1094 | **PASS** |
| AHO540 is designated IT HOD | **PASS** (owner + present in master) |
| AHO445 reports to AHO540 | **PASS** |
| B0704 reports to AHO540 | **PASS** |
| AHO004 reports to AHO540 | **PASS** |
| AHO523 reports to AHO540 | **PASS** |
| AHO539 excluded from membership | **PASS** |

**Verdict:** All five employees match the corrected hierarchy. **No discrepancy remains.** Group creation may proceed when explicitly authorized.

## 4. Additional active direct reports of AHO540

Query: `CompanyID=1094 AND ReportingManagerCode='AHO540' AND EmployeeStatus='Active'`.

| EmployeeCode | Name | In owner membership? |
| --- | --- | --- |
| AHO004 | Navin Chadda | Yes |
| AHO445 | Kaushik Kumar Majhi | Yes |
| AHO523 | Dinabandhu Adhikary | Yes |
| B0704 | Sachin Srivastava | Yes |

**No additional active direct reports** beyond the four owner-approved reports. Nothing to escalate for membership expansion.

## 5. Existing groups (unchanged snapshot)

| Id | Name | IsActive | IsCompanyDefault |
| --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | true | false |
| 2 | Pan India Infra Team | false | false |

Members: Group 1 → AHO523 (TL); Group 2 → AHO085. Neither is the IT-HOD Group. Do not reuse or modify.
